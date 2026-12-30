using System;
using System.Collections.Generic;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.DTOs
{
    // İş katmanı metotlarının başarı durumunu, mesajını ve verisini standart biçimde döndüren genel sınıftır.
    public class IslemSonucu<T>
    {
        // İşlemin başarılı olup olmadığını, bilgilendirme mesajını, dönen veriyi ve hata listesini tutar.
        public bool BasariliMi { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public T Veri { get; set; }
        public List<string> Hatalar { get; set; } = new List<string>();

        // Başarılı tamamlanan bir işlem için veri ve mesaj içeren sonuç nesnesi oluşturur.
        public static IslemSonucu<T> Basarili(T veri, string mesaj = "İşlem başarıyla tamamlandı.")
        {
            return new IslemSonucu<T> { BasariliMi = true, Veri = veri, Mesaj = mesaj };
        }

        // Başarısız olan bir işlem için hata mesajı ve hata listesi içeren sonuç nesnesi oluşturur.
        public static IslemSonucu<T> Hatali(string mesaj, List<string> hatalar = null)
        {
            return new IslemSonucu<T>
            {
                BasariliMi = false,
                Mesaj = mesaj,
                Hatalar = hatalar ?? new List<string>()
            };
        }
    }

    // Ana gösterge panelinde gösterilecek özet sayıları ve grafik listelerini taşıyan veri aktarım sınıfıdır.
    public class DashboardOzetDto
    {
        // Üye sayıları, günlük girişler, gelir toplamları, riskli üye sayısı ve salon doluluk oranını tutar.
        public int ToplamUyeSayisi { get; set; }
        public int AktifUyelikSayisi { get; set; }
        public int DondurulmusUyelikSayisi { get; set; }
        public int YaklasanBitimSayisi { get; set; }
        public int BugunkuGirisSayisi { get; set; }
        public int SuAnSalondaSayisi { get; set; }
        public decimal BuAykiGelir { get; set; }
        public decimal ToplamGelir { get; set; }
        public int YuksekChurnRiskliUyeSayisi { get; set; }
        public double SalonDolulukOrani { get; set; }

        // Aylık gelir, paket dağılımı, haftalık giriş yoğunluğu ve bitişi yaklaşan üyelik listelerini tutar.
        public List<AylikGelirDto> AylikGelirler { get; set; } = new List<AylikGelirDto>();
        public List<PaketDagilimDto> PaketDagilimi { get; set; } = new List<PaketDagilimDto>();
        public List<GunlukYogunlukDto> Son7GunGirisler { get; set; } = new List<GunlukYogunlukDto>();
        public List<YaklasanUyelikDto> YaklasanUyelikler { get; set; } = new List<YaklasanUyelikDto>();
    }

    // Grafiklerde kullanılmak üzere bir aya ait toplam gelir bilgisini taşıyan sınıftır.
    public class AylikGelirDto
    {
        // Ayın etiket metnini ve o ayda elde edilen toplam tutarı tutar.
        public string AyEtiketi { get; set; }
        public decimal Tutar { get; set; }
    }

    // Üyelik paketlerine göre üye dağılımını grafiklere aktaran sınıftır.
    public class PaketDagilimDto
    {
        // Paket adını ve bu pakete sahip üye sayısını tutar.
        public string PaketAdi { get; set; }
        public int UyeSayisi { get; set; }
    }

    // Son günlerdeki salon giriş sayılarını günlük bazda taşıyan sınıftır.
    public class GunlukYogunlukDto
    {
        // Günün etiket bilgisini ve o günkü toplam giriş sayısını tutar.
        public string GunEtiketi { get; set; }
        public int GirisSayisi { get; set; }
    }

    // Süresi yakında dolacak üyeliklerin özet tablo bilgilerini taşıyan sınıftır.
    public class YaklasanUyelikDto
    {
        // Bitişi yaklaşan üyeliğin üye bilgilerini, paket adını, bitiş tarihini ve kalan gününü tutar.
        public int UyelikId { get; set; }
        public int UyeId { get; set; }
        public string UyeKodu { get; set; }
        public string UyeAdSoyad { get; set; }
        public string Telefon { get; set; }
        public string PaketAdi { get; set; }
        public DateTime BitisTarihi { get; set; }
        public int KalanGun { get; set; }
    }

    // Yapay zeka destekli üye kayıp riski tahmin sonuçlarını taşıyan sınıftır.
    public class UyeChurnTahminDto
    {
        // Üyenin devam istatistiklerini, hesaplanan ayrılma riski yüzdesini, seviyesini ve önerilen aksiyonu tutar.
        public int UyeId { get; set; }
        public string UyeKodu { get; set; }
        public string AdSoyad { get; set; }
        public string PaketAdi { get; set; }
        public int KalanGun { get; set; }
        public int Son30GunGiris { get; set; }
        public int SonGiristenGecenGun { get; set; }
        public double RiskYuzdesi { get; set; }
        public ChurnRiskSeviyesi RiskSeviyesi { get; set; }
        public string RiskSeviyesiMetin { get; set; }
        public string OnerilenAksiyon { get; set; }
    }

    // Makine öğrenmesi kayıp tahmin modelinin başarı metriklerini taşıyan sınıftır.
    public class ChurnModelMetrikDto
    {
        // Modelin doğruluk, AUC, F1 skoru, eğitim verisi sayısı, son eğitim tarihi ve algoritma adını tutar.
        public double Dogruluk { get; set; }
        public double Auc { get; set; }
        public double F1Skoru { get; set; }
        public int EgitimOrnekSayisi { get; set; }
        public DateTime SonEgitimZamani { get; set; }
        public string AlgoritmaAdi { get; set; }
    }

    // Yapay zeka sağlayıcı tercihlerini, API anahtarlarını ve arayüz tema ayarlarını taşıyan sınıftır.
    public class AiAyarlariDto
    {
        // Aktif yapay zeka sağlayıcısını, API anahtarlarını, model adlarını ve seçili tema ayarlarını saklar.
        public AiSaglayiciTipi AktifSaglayici { get; set; } = AiSaglayiciTipi.YerelAkilliMotor;
        public string GeminiApiKey { get; set; } = string.Empty;
        public string GeminiModel { get; set; } = "gemini-2.0-flash";
        public string OpenAiApiKey { get; set; } = string.Empty;
        public string OpenAiModel { get; set; } = "gpt-4o-mini";
        public string TemaAdi { get; set; } = "WXI";
        public string PaletAdi { get; set; } = "Default";
    }

    // Yapay zeka servisinden dönen yanıtı ve kullanılan motor bilgisini taşıyan sınıftır.
    public class AiYanitDto
    {
        // İsteğin başarı durumunu, sağlayıcı adını, yedek motor bilgisini, üretilen içeriği ve bilgi notunu tutar.
        public bool BasariliMi { get; set; }
        public string SaglayiciAdi { get; set; }
        public bool YedekMotorKullanildiMi { get; set; }
        public string Icerik { get; set; }
        public string BilgiNotu { get; set; }
    }
}
