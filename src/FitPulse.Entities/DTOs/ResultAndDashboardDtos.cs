using System;
using System.Collections.Generic;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.DTOs
{
    /// <summary>
    /// İş katmanı operasyonlarının standart generic sonuç sarmalayıcısı.
    /// </summary>
    public class IslemSonucu<T>
    {
        public bool BasariliMi { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public T Veri { get; set; }
        public List<string> Hatalar { get; set; } = new List<string>();

        public static IslemSonucu<T> Basarili(T veri, string mesaj = "İşlem başarıyla tamamlandı.")
        {
            return new IslemSonucu<T> { BasariliMi = true, Veri = veri, Mesaj = mesaj };
        }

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

    public class AylikGelirDto
    {
        public string AyEtiketi { get; set; }
        public decimal Tutar { get; set; }
    }

    public class PaketDagilimDto
    {
        public string PaketAdi { get; set; }
        public int UyeSayisi { get; set; }
    }

    public class GunlukYogunlukDto
    {
        public string GunEtiketi { get; set; }
        public int GirisSayisi { get; set; }
    }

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

    public class ChurnModelMetrikDto
    {
        public double Dogruluk { get; set; }
        public double Auc { get; set; }
        public double F1Skoru { get; set; }
        public int EgitimOrnekSayisi { get; set; }
        public DateTime SonEgitimZamani { get; set; }
        public string AlgoritmaAdi { get; set; }
    }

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

    public class AiYanitDto
    {
        public bool BasariliMi { get; set; }
        public string SaglayiciAdi { get; set; }
        public bool YedekMotorKullanildiMi { get; set; }
        public string Icerik { get; set; }
        public string BilgiNotu { get; set; }
    }
}
