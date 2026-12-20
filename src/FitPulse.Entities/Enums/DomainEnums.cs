namespace FitPulse.Entities.Enums
{
    /// <summary>
    /// Sistem kullanıcılarının yetkilendirme rolleri.
    /// </summary>
    public enum KullaniciRolu
    {
        Yonetici = 1,
        Resepsiyon = 2,
        Antrenor = 3
    }

    public enum Cinsiyet
    {
        Belirtilmemis = 0,
        Erkek = 1,
        Kadin = 2
    }

    /// <summary>
    /// Çok biçimli fiyatlandırma ve hak hesaplamasında kullanılan üyelik paket kategorileri.
    /// </summary>
    public enum PaketKategorisi
    {
        Standart = 1,
        Vip = 2,
        Ogrenci = 3,
        Kurumsal = 4
    }

    public enum UyelikDurumu
    {
        Aktif = 1,
        Dondurulmus = 2,
        SuresiDolmus = 3,
        IptalEdildi = 4
    }

    public enum OdemeYontemi
    {
        Nakit = 1,
        KrediKarti = 2,
        HavaleEft = 3,
        TaksitliKart = 4
    }

    public enum FitnessHedefi
    {
        KiloVerme = 1,
        KasKazanimi = 2,
        FormKoruma = 3,
        KondisyonArtirma = 4,
        Rehabilitasyon = 5
    }

    public enum ChurnRiskSeviyesi
    {
        Dusuk = 1,
        Orta = 2,
        Yuksek = 3,
        Kritik = 4
    }

    public enum AiSaglayiciTipi
    {
        YerelAkilliMotor = 0,
        GoogleGemini = 1,
        OpenAi = 2
    }

    public enum AiProgramTipi
    {
        AntrenmanProgrami = 1,
        BeslenmePlani = 2,
        KombineProgram = 3,
        YoneticiAnalizi = 4
    }
}
