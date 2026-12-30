using System;
using System.Collections.Generic;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.DTOs
{
    // İş katmanındaki işlemlerin başarılı/hatalı durumunu, mesajını ve verisini tek kalıpta döndürdüğümüz sonuç sınıfı.
    public class IslemSonucu<T>
    {
        public bool BasariliMi { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public T Veri { get; set; }
        public List<string> Hatalar { get; set; } = new List<string>();

        // İşlem sorunsuz bittiğinde veriyle birlikte başarılı sonuç ürettiğimiz metot.
        public static IslemSonucu<T> Basarili(T veri, string mesaj = "İşlem başarıyla tamamlandı.")
        {
            return new IslemSonucu<T> { BasariliMi = true, Veri = veri, Mesaj = mesaj };
        }

        // İşlemde hata oluştuğunda hata mesajlarını tek pakette döndürdüğümüz metot.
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

    // Ana dashboard ekranındaki tüm kartları, grafikleri ve listeleri tek seferde taşıyan özet veri sınıfı.
    public class DashboardOzetDto
    {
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

        public List<AylikGelirDto> AylikGelirler { get; set; } = new List<AylikGelirDto>();
        public List<PaketDagilimDto> PaketDagilimi { get; set; } = new List<PaketDagilimDto>();
        public List<GunlukYogunlukDto> Son7GunGirisler { get; set; } = new List<GunlukYogunlukDto>();
        public List<YaklasanUyelikDto> YaklasanUyelikler { get; set; } = new List<YaklasanUyelikDto>();
    }

    // Dashboard'daki aylık gelir grafiği için ay ve tutar bilgisini taşıyan veri sınıfı.
    public class AylikGelirDto
    {
        public string AyEtiketi { get; set; }
        public decimal Tutar { get; set; }
    }

    // Hangi pakette kaç üye olduğunu pasta grafiğinde göstermek için kullandığımız veri sınıfı.
    public class PaketDagilimDto
    {
        public string PaketAdi { get; set; }
        public int UyeSayisi { get; set; }
    }

    // Son 7 günün turnike giriş yoğunluğu grafiği için günlük giriş sayısını taşıyan veri sınıfı.
    public class GunlukYogunlukDto
    {
        public string GunEtiketi { get; set; }
        public int GirisSayisi { get; set; }
    }

    // Bitiş tarihi yaklaşan üyelikleri uyarı listesinde göstermek için kullandığımız veri sınıfı.
    public class YaklasanUyelikDto
    {
        public int UyelikId { get; set; }
        public int UyeId { get; set; }
        public string UyeKodu { get; set; }
        public string UyeAdSoyad { get; set; }
        public string Telefon { get; set; }
        public string PaketAdi { get; set; }
        public DateTime BitisTarihi { get; set; }
        public int KalanGun { get; set; }
    }

    // Yapay Zeka (ML.NET): Üyenin salonu bırakma riskini ve önerilen aksiyonu ekrana taşıyan tahmin sınıfı.
    public class UyeChurnTahminDto
    {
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

    // Yapay Zeka (ML.NET): Eğitilen tahmin modelinin doğruluk ve performans metriklerini tutan sınıf.
    public class ChurnModelMetrikDto
    {
        public double Dogruluk { get; set; }
        public double Auc { get; set; }
        public double F1Skoru { get; set; }
        public int EgitimOrnekSayisi { get; set; }
        public DateTime SonEgitimZamani { get; set; }
        public string AlgoritmaAdi { get; set; }
    }

    // Yapay zeka sağlayıcısı, API anahtarları ve uygulama tema ayarlarını sakladığımız ayar sınıfı.
    public class AiAyarlariDto
    {
        public AiSaglayiciTipi AktifSaglayici { get; set; } = AiSaglayiciTipi.YerelAkilliMotor;
        public string GeminiApiKey { get; set; } = string.Empty;
        public string GeminiModel { get; set; } = "gemini-2.0-flash";
        public string OpenAiApiKey { get; set; } = string.Empty;
        public string OpenAiModel { get; set; } = "gpt-4o-mini";
        public string TemaAdi { get; set; } = "WXI";
        public string PaletAdi { get; set; } = "Default";
    }

    // Yapay zeka asistanından dönen cevabı ve hangi motorun kullanıldığını ekrana taşıyan yanıt sınıfı.
    public class AiYanitDto
    {
        public bool BasariliMi { get; set; }
        public string SaglayiciAdi { get; set; }
        public bool YedekMotorKullanildiMi { get; set; }
        public string Icerik { get; set; }
        public string BilgiNotu { get; set; }
    }
}
