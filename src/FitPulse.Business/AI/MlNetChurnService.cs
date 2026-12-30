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
    // Yapay Zeka (ML.NET): Modele girdi olarak verdiğimiz üye davranış verileri.
    internal class ChurnModelInput
    {
        public float KalanGun { get; set; }
        public float Son30GunGiris { get; set; }
        public float SonGiristenGecenGun { get; set; }
        public float DondurmaSayisi { get; set; }
        public float ToplamOdemeSayisi { get; set; }
        public float Yas { get; set; }
        public float PaketKategorisiKodu { get; set; }
        public float OlcumKaydiVarMi { get; set; }
        [ColumnName("Label")]
        public bool KayipOlduMu { get; set; }
    }

    // Yapay Zeka (ML.NET): Modelin ürettiği kayıp tahmini ve olasılık sonucu.
    internal class ChurnModelOutput
    {
        [ColumnName("PredictedLabel")]
        public bool TahminEdilenKayip { get; set; }
        public float Probability { get; set; }
        public float Score { get; set; }
    }

    // Yapay Zeka (ML.NET): Çevrimdışı FastTree algoritmasıyla üyelerin salonu bırakma riskini tahmin eden servis.
    public class MlNetChurnService : IChurnPredictionService
    {
        private readonly MLContext _mlContext;
        private readonly string _modelPath;
        private readonly string _metricsPath;
        private ITransformer _model;

        public MlNetChurnService()
        {
            _mlContext = new MLContext(seed: 2026);
            _modelPath = Path.Combine(AppPaths.ModelsDirectory, "fitpulse_churn_model.zip");
            _metricsPath = Path.Combine(AppPaths.ModelsDirectory, "fitpulse_churn_metrics.json");
        }

        // ML.NET modelini eğitip doğruluk metriklerini hesapladığımız ve diske kaydettiğimiz metot.
        public ChurnModelMetrikDto ModeliEgitVeKaydet()
        {
            var egitimVerisi = EgitimVeriSetiOlustur();
            IDataView dataView = _mlContext.Data.LoadFromEnumerable(egitimVerisi);

            var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: 0.25, seed: 2026);

            // Özellik sütunlarını birleştirip FastTree sınıflandırma hattını kurduğumuz blok.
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

            _model = pipeline.Fit(split.TrainSet);
            var predictions = _model.Transform(split.TestSet);
            var eval = _mlContext.BinaryClassification.Evaluate(predictions, labelColumnName: "Label");

            // Test ölçümü sonrası modeli tüm veriyle yeniden eğitip zip dosyasına kaydettiğimiz kısım.
            _model = pipeline.Fit(dataView);
            _mlContext.Model.Save(_model, dataView.Schema, _modelPath);

            // Doğruluk, AUC ve F1 performans metriklerini JSON olarak sakladığımız blok.
            var metrik = new ChurnModelMetrikDto
            {
                Dogruluk = Math.Round(eval.Accuracy * 100.0, 2),
                Auc = Math.Round(eval.AreaUnderRocCurve * 100.0, 2),
                F1Skoru = Math.Round(eval.F1Score * 100.0, 2),
                EgitimOrnekSayisi = egitimVerisi.Count,
                SonEgitimZamani = DateTime.Now,
                AlgoritmaAdi = "ML.NET FastTree Binary Classification"
            };

            File.WriteAllText(_metricsPath, JsonConvert.SerializeObject(metrik, Formatting.Indented));
            LogYoneticisi.BilgiYaz(nameof(MlNetChurnService), $"ML.NET modeli eğitildi. Doğruluk: %{metrik.Dogruluk}, AUC: %{metrik.Auc}");
            return metrik;
        }

        // Kayıtlı model metriklerini okuduğumuz, yoksa modeli ilk kez eğittiğimiz metot.
        public ChurnModelMetrikDto SonMetrikleriGetir()
        {
            if (File.Exists(_metricsPath))
            {
                try
                {
                    return JsonConvert.DeserializeObject<ChurnModelMetrikDto>(File.ReadAllText(_metricsPath));
                }
                catch { }
            }
            return ModeliEgitVeKaydet();
        }

        // Aktif tüm üyeler için salonu bırakma (churn) riski hesapladığımız metot.
        public List<UyeChurnTahminDto> TumUyelerIcinTahminYap()
        {
            ModeliYukleVeyaEgit();
            var engine = _mlContext.Model.CreatePredictionEngine<ChurnModelInput, ChurnModelOutput>(_model);
            var sonuclar = new List<UyeChurnTahminDto>();
            var bugun = DateTime.Today;
            var otuzGunOnce = bugun.AddDays(-30);

            // Her üyenin son 30 gün giriş, kalan gün ve ödeme verilerini okuyup tahmin yaptığımız blok.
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

                foreach (var uye in uyeler)
                {
                    var sonUyelik = uye.Uyelikler.OrderByDescending(u => u.BitisTarihi).FirstOrDefault();
                    if (sonUyelik == null) continue;

                    int kalanGun = Math.Max(0, (sonUyelik.BitisTarihi.Date - bugun).Days);
                    int son30Giris = uye.GirisCikisKayitlari.Count(g => g.GirisZamani >= otuzGunOnce);
                    var sonGiris = uye.GirisCikisKayitlari.OrderByDescending(g => g.GirisZamani).FirstOrDefault();
                    int sonGiristenGecenGun = sonGiris == null ? 60 : Math.Max(0, (bugun - sonGiris.GirisZamani.Date).Days);
                    int dondurmaSayisi = uye.Uyelikler.Sum(u => u.Dondurmalar.Count);
                    int odemeSayisi = uye.Odemeler.Count;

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

                    var tahmin = engine.Predict(girdi);
                    double olasilik = Math.Round(tahmin.Probability * 100.0, 1);

                    if (sonUyelik.Durum == UyelikDurumu.SuresiDolmus)
                        olasilik = Math.Max(olasilik, 88.0);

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

            return sonuclar.OrderByDescending(x => x.RiskYuzdesi).ToList();
        }

        // Diske kaydedilmiş hazır modeli yüklediğimiz, yoksa yeniden eğittiğimiz metot.
        private void ModeliYukleVeyaEgit()
        {
            if (_model != null) return;

            if (File.Exists(_modelPath))
            {
                try
                {
                    _model = _mlContext.Model.Load(_modelPath, out _);
                    return;
                }
                catch { }
            }

            ModeliEgitVeKaydet();
        }

        // Gerçek üye kayıtları ve örnek senaryolarla ML.NET eğitim veri setini hazırladığımız metot.
        private List<ChurnModelInput> EgitimVeriSetiOlustur()
        {
            var veri = new List<ChurnModelInput>();
            var rnd = new Random(202604);

            // Veritabanındaki mevcut üyelerin davranışlarını eğitim verisine eklediğimiz kısım.
            var bugun = DateTime.Today;
            var otuzGunOnce = bugun.AddDays(-30);
            using (var db = new GymDbContext())
            {
                var uyeler = db.Uyeler
                    .Include(u => u.Uyelikler).ThenInclude(uy => uy.Paket)
                    .Include(u => u.Uyelikler).ThenInclude(uy => uy.Dondurmalar)
                    .Include(u => u.GirisCikisKayitlari)
                    .Include(u => u.Odemeler)
                    .Include(u => u.VucutOlcumleri)
                    .ToList();

                foreach (var u in uyeler)
                {
                    var son = u.Uyelikler.OrderByDescending(x => x.BitisTarihi).FirstOrDefault();
                    if (son == null) continue;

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

            // Modelin dengeli öğrenmesi için geçmiş davranış kalıplarından sentetik örnekler ürettiğimiz blok.
            for (int i = 0; i < 220; i++)
            {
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

                bool kayipSenaryosu = i % 2 == 0;
                bool gurultu = rnd.NextDouble() < 0.06;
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

        // Hesaplanan risk yüzdesini Kritik, Yüksek, Orta veya Düşük seviyesine ayırdığımız metot.
        private static ChurnRiskSeviyesi RiskSeviyesiBelirle(double yuzde)
        {
            if (yuzde >= 78.0) return ChurnRiskSeviyesi.Kritik;
            if (yuzde >= 55.0) return ChurnRiskSeviyesi.Yuksek;
            if (yuzde >= 30.0) return ChurnRiskSeviyesi.Orta;
            return ChurnRiskSeviyesi.Dusuk;
        }

        private static string RiskMetniGetir(ChurnRiskSeviyesi seviye)
        {
            switch (seviye)
            {
                case ChurnRiskSeviyesi.Kritik: return "Kritik Risk";
                case ChurnRiskSeviyesi.Yuksek: return "Yüksek Risk";
                case ChurnRiskSeviyesi.Orta: return "Orta Risk";
                default: return "Düşük Risk";
            }
        }

        // Üyenin risk seviyesine göre yöneticinin alacağı aksiyon önerisini belirlediğimiz metot.
        private static string AksiyonOner(ChurnRiskSeviyesi seviye, int kalanGun, int son30Giris, int sonGirisGun)
        {
            if (seviye == ChurnRiskSeviyesi.Kritik)
                return kalanGun == 0
                    ? "Üyelik bitmiş! %15 geri dönüş indirimi + ücretsiz PT değerlendirmesi ile ara."
                    : $"Acil elde tutma: Son {sonGirisGun} gündür giriş yok, %15 erken yenileme teklifi sun.";

            if (seviye == ChurnRiskSeviyesi.Yuksek)
                return "Ücretsiz 1 PT motivasyon seansı veya grup dersi daveti gönder.";

            if (seviye == ChurnRiskSeviyesi.Orta)
                return son30Giris < 6
                    ? "Katılım azalmış: yeni antrenman programı ve vücut ölçümü planla."
                    : "Yenileme dönemi yaklaşmadan avantajlı 6 aylık paket öner.";

            return "Sadık üye: mevcut memnuniyeti koru, arkadaşını getir kampanyasına davet et.";
        }
    }
}
