using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FitPulse.Business.Abstract;
using FitPulse.Business.Utilities;
using FitPulse.DataAccess.Context;
using FitPulse.Entities.DTOs;
using FitPulse.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Data;
using Newtonsoft.Json;

namespace FitPulse.Business.AI
{
    // ML.NET kayıp tahmin modeline giriş olarak verilen üye özelliklerini temsil eden sınıftır.
    internal class ChurnModelInput
    {
        // Üyenin kalan günü, salon katılımı, dondurma, ödeme, yaş, paket ve ölçüm özelliklerini tutar.
        public float KalanGun { get; set; }
        public float Son30GunGiris { get; set; }
        public float SonGiristenGecenGun { get; set; }
        public float DondurmaSayisi { get; set; }
        public float ToplamOdemeSayisi { get; set; }
        public float Yas { get; set; }
        public float PaketKategorisiKodu { get; set; }
        public float OlcumKaydiVarMi { get; set; }
        // Üyenin kayıp (churn) olup olmadığını belirten hedef etiket özelliğidir.
        [ColumnName("Label")]
        public bool KayipOlduMu { get; set; }
    }

    // ML.NET tahmin motorunun ürettiği kayıp sonucu ve olasılık skorlarını tutan sınıftır.
    internal class ChurnModelOutput
    {
        // Modelin üye için tahmin ettiği kayıp durumunu, olasılığını ve ham skorunu tutar.
        [ColumnName("PredictedLabel")]
        public bool TahminEdilenKayip { get; set; }
        public float Probability { get; set; }
        public float Score { get; set; }
    }

    // Çevrimdışı çalışan ML.NET FastTree algoritmasıyla üye kayıp riskini tahmin eden servistir.
    public class MlNetChurnService : IChurnPredictionService
    {
        // Makine öğrenmesi bağlamını, kayıtlı model ve metrik dosya yollarını ve eğitilmiş modeli tutar.
        private readonly MLContext _mlContext;
        private readonly string _modelPath;
        private readonly string _metricsPath;
        private ITransformer _model;

        // Sabit tohum değerli ML.NET bağlamını başlatır ve model dosya yollarını ayarlar.
        public MlNetChurnService()
        {
            _mlContext = new MLContext(seed: 2026);
            _modelPath = Path.Combine(AppPaths.ModelsDirectory, "fitpulse_churn_model.zip");
            _metricsPath = Path.Combine(AppPaths.ModelsDirectory, "fitpulse_churn_metrics.json");
        }

        // Eğitim veri setini oluşturup FastTree modelini eğitir, değerlendirir ve diske kaydeder.
        public ChurnModelMetrikDto ModeliEgitVeKaydet()
        {
            // Eğitim örneklerini hazırlar ve veriyi yüzde 75 eğitim, yüzde 25 test olarak böler.
            var egitimVerisi = EgitimVeriSetiOlustur();
            IDataView dataView = _mlContext.Data.LoadFromEnumerable(egitimVerisi);

            var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: 0.25, seed: 2026);

            // Tüm sayısal özellikleri tek vektörde birleştirip FastTree sınıflandırma hattını kurar.
            var pipeline = _mlContext.Transforms.Concatenate(
                    "Features",
                    nameof(ChurnModelInput.KalanGun),
                    nameof(ChurnModelInput.Son30GunGiris),
                    nameof(ChurnModelInput.SonGiristenGecenGun),
                    nameof(ChurnModelInput.DondurmaSayisi),
                    nameof(ChurnModelInput.ToplamOdemeSayisi),
                    nameof(ChurnModelInput.Yas),
                    nameof(ChurnModelInput.PaketKategorisiKodu),
                    nameof(ChurnModelInput.OlcumKaydiVarMi))
                .Append(_mlContext.BinaryClassification.Trainers.FastTree(
                    labelColumnName: "Label",
                    featureColumnName: "Features",
                    numberOfLeaves: 12,
                    numberOfTrees: 45,
                    minimumExampleCountPerLeaf: 3));

            // Modeli eğitim kümesinde eğitip test kümesi üzerinde doğruluk metriklerini ölçer.
            _model = pipeline.Fit(split.TrainSet);
            var predictions = _model.Transform(split.TestSet);
            var eval = _mlContext.BinaryClassification.Evaluate(predictions, labelColumnName: "Label");

            // Nihai modeli tüm veri kümesiyle yeniden eğitir ve zip dosyası olarak diske kaydeder.
            _model = pipeline.Fit(dataView);
            _mlContext.Model.Save(_model, dataView.Schema, _modelPath);

            // Hesaplanan doğruluk, AUC ve F1 metriklerini özet DTO nesnesinde toplar.
            var metrik = new ChurnModelMetrikDto
            {
                Dogruluk = Math.Round(eval.Accuracy * 100.0, 2),
                Auc = Math.Round(eval.AreaUnderRocCurve * 100.0, 2),
                F1Skoru = Math.Round(eval.F1Score * 100.0, 2),
                EgitimOrnekSayisi = egitimVerisi.Count,
                SonEgitimZamani = DateTime.Now,
                AlgoritmaAdi = "ML.NET FastTree Binary Classification"
            };

            // Model metriklerini JSON dosyasına yazar ve eğitim sonucunu loglar.
            File.WriteAllText(_metricsPath, JsonConvert.SerializeObject(metrik, Formatting.Indented));
            LogYoneticisi.BilgiYaz(nameof(MlNetChurnService), $"ML.NET modeli eğitildi. Doğruluk: %{metrik.Dogruluk}, AUC: %{metrik.Auc}");
            return metrik;
        }

        // Diskte kayıtlı son model metriklerini okur veya dosya yoksa modeli yeniden eğitir.
        public ChurnModelMetrikDto SonMetrikleriGetir()
        {
            // Metrik dosyası mevcutsa JSON içeriğini okuyup döndürmeyi dener.
            if (File.Exists(_metricsPath))
            {
                // Bozuk dosya durumunda uygulamanın durmaması için okuma işlemini güvenli blokta yapar.
                try
                {
                    return JsonConvert.DeserializeObject<ChurnModelMetrikDto>(File.ReadAllText(_metricsPath));
                }
                // Dosya okunamazsa hatayı yoksayarak yeniden eğitim adımına geçer.
                catch { }
            }
            return ModeliEgitVeKaydet();
        }

        // Aktif tüm üyelerin verilerini inceleyip kayıp olasılığı ve aksiyon önerisi listesi üretir.
        public List<UyeChurnTahminDto> TumUyelerIcinTahminYap()
        {
            // Eğitilmiş modeli yükleyip tahmin motorunu ve tarih sınırlarını hazırlar.
            ModeliYukleVeyaEgit();
            var engine = _mlContext.Model.CreatePredictionEngine<ChurnModelInput, ChurnModelOutput>(_model);
            var sonuclar = new List<UyeChurnTahminDto>();
            var bugun = DateTime.Today;
            var otuzGunOnce = bugun.AddDays(-30);

            // Aktif üyeleri ilişkili üyelik, giriş, ödeme ve ölçüm kayıtlarıyla veritabanından çeker.
            using (var db = new GymDbContext())
            {
                var uyeler = db.Uyeler
                    .Include(u => u.Uyelikler).ThenInclude(uy => uy.Paket)
                    .Include(u => u.Uyelikler).ThenInclude(uy => uy.Dondurmalar)
                    .Include(u => u.GirisCikisKayitlari)
                    .Include(u => u.Odemeler)
                    .Include(u => u.VucutOlcumleri)
                    .Where(u => u.AktifMi)
                    .ToList();

                // Her aktif üye için model girdilerini oluşturup kayıp riskini tahmin eder.
                foreach (var uye in uyeler)
                {
                    // Üyenin en son bitiş tarihli üyeliğini bulur ve üyeliği yoksa bu üyeyi atlar.
                    var sonUyelik = uye.Uyelikler.OrderByDescending(u => u.BitisTarihi).FirstOrDefault();
                    if (sonUyelik == null) continue;

                    // Üyenin kalan gün, aylık giriş, son girişten geçen gün, dondurma ve ödeme sayılarını hesaplar.
                    int kalanGun = Math.Max(0, (sonUyelik.BitisTarihi.Date - bugun).Days);
                    int son30Giris = uye.GirisCikisKayitlari.Count(g => g.GirisZamani >= otuzGunOnce);
                    var sonGiris = uye.GirisCikisKayitlari.OrderByDescending(g => g.GirisZamani).FirstOrDefault();
                    int sonGiristenGecenGun = sonGiris == null ? 60 : Math.Max(0, (bugun - sonGiris.GirisZamani.Date).Days);
                    int dondurmaSayisi = uye.Uyelikler.Sum(u => u.Dondurmalar.Count);
                    int odemeSayisi = uye.Odemeler.Count;

                    // Hesaplanan özelliklerden ML.NET tahmin motorunun beklediği girdi nesnesini kurar.
                    var girdi = new ChurnModelInput
                    {
                        KalanGun = kalanGun,
                        Son30GunGiris = son30Giris,
                        SonGiristenGecenGun = sonGiristenGecenGun,
                        DondurmaSayisi = dondurmaSayisi,
                        ToplamOdemeSayisi = odemeSayisi,
                        Yas = uye.Yas,
                        PaketKategorisiKodu = (float)(sonUyelik.Paket?.Kategori ?? PaketKategorisi.Standart),
                        OlcumKaydiVarMi = uye.VucutOlcumleri.Any() ? 1f : 0f
                    };

                    // Modelden tahmin alır ve olasılık değerini yüzde biçimine çevirir.
                    var tahmin = engine.Predict(girdi);
                    double olasilik = Math.Round(tahmin.Probability * 100.0, 1);

                    // Üyeliğin süresi zaten dolmuşsa risk yüzdesini en az 88 olacak şekilde yükseltir.
                    if (sonUyelik.Durum == UyelikDurumu.SuresiDolmus)
                        olasilik = Math.Max(olasilik, 88.0);

                    // Risk seviyesini belirler ve üye tahmin sonucunu listeye ekler.
                    var seviye = RiskSeviyesiBelirle(olasilik);

                    sonuclar.Add(new UyeChurnTahminDto
                    {
                        UyeId = uye.Id,
                        UyeKodu = uye.UyeKodu,
                        AdSoyad = uye.AdSoyad,
                        PaketAdi = sonUyelik.Paket?.PaketAdi ?? "-",
                        KalanGun = kalanGun,
                        Son30GunGiris = son30Giris,
                        SonGiristenGecenGun = sonGiristenGecenGun,
                        RiskYuzdesi = olasilik,
                        RiskSeviyesi = seviye,
                        RiskSeviyesiMetin = RiskMetniGetir(seviye),
                        OnerilenAksiyon = AksiyonOner(seviye, kalanGun, son30Giris, sonGiristenGecenGun)
                    });
                }
            }

            // Tahmin listesini en yüksek kayıp riskinden en düşüğe doğru sıralayarak döndürür.
            return sonuclar.OrderByDescending(x => x.RiskYuzdesi).ToList();
        }

        // Model bellekte yoksa diskten yükler, diskte de yoksa sıfırdan eğitip kaydeder.
        private void ModeliYukleVeyaEgit()
        {
            // Model zaten bellekte yüklüyse tekrar işlem yapmadan çıkar.
            if (_model != null) return;

            // Kayıtlı model dosyası varsa diskten yüklemeyi dener.
            if (File.Exists(_modelPath))
            {
                // Model dosyasını güvenli biçimde okuyup belleğe alır.
                try
                {
                    _model = _mlContext.Model.Load(_modelPath, out _);
                    return;
                }
                // Model dosyası bozuk veya uyumsuzsa hatayı geçerek yeniden eğitilmesini sağlar.
                catch { }
            }

            ModeliEgitVeKaydet();
        }

        // Gerçek veritabanı kayıtları ile sentetik kalibrasyon örneklerini birleştirerek eğitim verisi üretir.
        private List<ChurnModelInput> EgitimVeriSetiOlustur()
        {
            // Eğitim örnek listesini, sabit rastgele sayı üretecini ve tarih değişkenlerini hazırlar.
            var veri = new List<ChurnModelInput>();
            var rnd = new Random(202604);

            var bugun = DateTime.Today;
            var otuzGunOnce = bugun.AddDays(-30);
            // Veritabanındaki mevcut tüm üyelerin gerçek davranışlarını eğitim setine ekler.
            using (var db = new GymDbContext())
            {
                var uyeler = db.Uyeler
                    .Include(u => u.Uyelikler).ThenInclude(uy => uy.Paket)
                    .Include(u => u.Uyelikler).ThenInclude(uy => uy.Dondurmalar)
                    .Include(u => u.GirisCikisKayitlari)
                    .Include(u => u.Odemeler)
                    .Include(u => u.VucutOlcumleri)
                    .ToList();

                // Her gerçek üye kaydını özellik vektörü ve kayıp etiketine dönüştürerek listeye ekler.
                foreach (var u in uyeler)
                {
                    // Üyenin son üyelik kaydını alır ve üyeliği yoksa döngüyü bir sonraki üyeye geçirir.
                    var son = u.Uyelikler.OrderByDescending(x => x.BitisTarihi).FirstOrDefault();
                    if (son == null) continue;

                    // Giriş sıklığı ve üyelik durumuna göre gerçek üyenin kayıp etiketini belirler.
                    int son30 = u.GirisCikisKayitlari.Count(g => g.GirisZamani >= otuzGunOnce);
                    var sonG = u.GirisCikisKayitlari.OrderByDescending(g => g.GirisZamani).FirstOrDefault();
                    int gecenGun = sonG == null ? 60 : Math.Max(0, (bugun - sonG.GirisZamani.Date).Days);
                    bool kayip = son.Durum == UyelikDurumu.SuresiDolmus
                              || son.Durum == UyelikDurumu.IptalEdildi
                              || (son30 <= 2 && gecenGun >= 15);

                    veri.Add(new ChurnModelInput
                    {
                        KalanGun = Math.Max(0, (son.BitisTarihi.Date - bugun).Days),
                        Son30GunGiris = son30,
                        SonGiristenGecenGun = gecenGun,
                        DondurmaSayisi = u.Uyelikler.Sum(x => x.Dondurmalar.Count),
                        ToplamOdemeSayisi = u.Odemeler.Count,
                        Yas = u.Yas,
                        PaketKategorisiKodu = (float)(son.Paket?.Kategori ?? PaketKategorisi.Standart),
                        OlcumKaydiVarMi = u.VucutOlcumleri.Any() ? 1f : 0f,
                        KayipOlduMu = kayip
                    });
                }
            }

            // Modelin dengeli öğrenmesi için 220 adet gerçekçi spor salonu davranış örneği üretir.
            for (int i = 0; i < 220; i++)
            {
                // Her beş örnekten birini orta riskli sınır davranış senaryosu olarak ekler.
                bool ortaSinir = i % 5 == 0;
                if (ortaSinir)
                {
                    int giris = rnd.Next(3, 8);
                    int gecen = rnd.Next(6, 17);
                    int kalan = rnd.Next(8, 35);
                    bool kayip = (giris <= 5 && gecen >= 11) || (rnd.NextDouble() < 0.35);
                    veri.Add(new ChurnModelInput
                    {
                        KalanGun = kalan,
                        Son30GunGiris = giris,
                        SonGiristenGecenGun = gecen,
                        DondurmaSayisi = rnd.Next(0, 2),
                        ToplamOdemeSayisi = rnd.Next(1, 5),
                        Yas = rnd.Next(19, 52),
                        PaketKategorisiKodu = rnd.Next(1, 5),
                        OlcumKaydiVarMi = rnd.NextDouble() < 0.5 ? 1f : 0f,
                        KayipOlduMu = kayip
                    });
                    continue;
                }

                // Kalan örnekleri yüksek riskli kayıp ve sadık üye senaryoları arasında dengeli dağıtır.
                bool kayipSenaryosu = i % 2 == 0;
                bool gurultu = rnd.NextDouble() < 0.06;
                // Düşük katılım ve uzun süre gelmeme özellikleriyle kayıp örneği oluşturur.
                if (kayipSenaryosu)
                {
                    veri.Add(new ChurnModelInput
                    {
                        KalanGun = rnd.Next(0, 22),
                        Son30GunGiris = rnd.Next(0, 5),
                        SonGiristenGecenGun = rnd.Next(10, 48),
                        DondurmaSayisi = rnd.Next(0, 3),
                        ToplamOdemeSayisi = rnd.Next(1, 4),
                        Yas = rnd.Next(18, 55),
                        PaketKategorisiKodu = rnd.Next(1, 5),
                        OlcumKaydiVarMi = rnd.NextDouble() < 0.3 ? 1f : 0f,
                        KayipOlduMu = !gurultu
                    });
                }
                // Düzenli katılım ve yüksek kalan gün özellikleriyle sadık üye örneği oluşturur.
                else
                {
                    veri.Add(new ChurnModelInput
                    {
                        KalanGun = rnd.Next(18, 300),
                        Son30GunGiris = rnd.Next(6, 22),
                        SonGiristenGecenGun = rnd.Next(0, 9),
                        DondurmaSayisi = rnd.Next(0, 2),
                        ToplamOdemeSayisi = rnd.Next(2, 8),
                        Yas = rnd.Next(18, 55),
                        PaketKategorisiKodu = rnd.Next(1, 5),
                        OlcumKaydiVarMi = rnd.NextDouble() < 0.78 ? 1f : 0f,
                        KayipOlduMu = gurultu
                    });
                }
            }

            return veri;
        }

        // Hesaplanan kayıp yüzdesini eşik değerlere göre risk seviyesi numaralandırmasına çevirir.
        private static ChurnRiskSeviyesi RiskSeviyesiBelirle(double yuzde)
        {
            // Yüzde değerini sırasıyla kritik, yüksek, orta ve düşük eşikleriyle karşılaştırır.
            if (yuzde >= 78.0) return ChurnRiskSeviyesi.Kritik;
            if (yuzde >= 55.0) return ChurnRiskSeviyesi.Yuksek;
            if (yuzde >= 30.0) return ChurnRiskSeviyesi.Orta;
            return ChurnRiskSeviyesi.Dusuk;
        }

        // Risk seviyesi enum değerini ekranda gösterilecek Türkçe metne dönüştürür.
        private static string RiskMetniGetir(ChurnRiskSeviyesi seviye)
        {
            // Risk seviyesine karşılık gelen kullanıcı dostu etiketi seçer.
            switch (seviye)
            {
                case ChurnRiskSeviyesi.Kritik: return "Kritik Risk";
                case ChurnRiskSeviyesi.Yuksek: return "Yüksek Risk";
                case ChurnRiskSeviyesi.Orta: return "Orta Risk";
                default: return "Düşük Risk";
            }
        }

        // Üyenin risk seviyesi ve katılım bilgilerine göre yöneticiye uygun elde tutma aksiyonu önerir.
        private static string AksiyonOner(ChurnRiskSeviyesi seviye, int kalanGun, int son30Giris, int sonGirisGun)
        {
            // Risk kritik düzeydeyse bitmiş üyelik veya acil geri dönüş kampanyası önerir.
            if (seviye == ChurnRiskSeviyesi.Kritik)
                return kalanGun == 0
                    ? "Üyelik bitmiş! %15 geri dönüş indirimi + ücretsiz PT değerlendirmesi ile ara."
                    : $"Acil elde tutma: Son {sonGirisGun} gündür giriş yok, %15 erken yenileme teklifi sun.";

            // Risk yüksek düzeydeyse motivasyon artırıcı ücretsiz seans veya grup dersi önerir.
            if (seviye == ChurnRiskSeviyesi.Yuksek)
                return "Ücretsiz 1 PT motivasyon seansı veya grup dersi daveti gönder.";

            // Risk orta düzeydeyse katılım sayısına göre program yenileme veya uzun paket teklifi önerir.
            if (seviye == ChurnRiskSeviyesi.Orta)
                return son30Giris < 6
                    ? "Katılım azalmış: yeni antrenman programı ve vücut ölçümü planla."
                    : "Yenileme dönemi yaklaşmadan avantajlı 6 aylık paket öner.";

            // Risk düşükse sadık üye için memnuniyet ve tavsiye kampanyası önerir.
            return "Sadık üye: mevcut memnuniyeti koru, arkadaşını getir kampanyasına davet et.";
        }
    }
}
