namespace FitPulse.Entities.Enums
{
    // Sisteme giriş yapan personellerin sahip olabileceği yetki rollerini tanımlar.
    public enum KullaniciRolu
    {
        Yonetici = 1,
        Resepsiyon = 2,
        Antrenor = 3
    }

    // Kişilerin cinsiyet seçeneklerini temsil eden sabit değerlerdir.
    public enum Cinsiyet
    {
        Belirtilmemis = 0,
        Erkek = 1,
        Kadin = 2
    }

    // Üyelik paketlerinin fiyatlandırma ve indirim kategorilerini tanımlar.
    public enum PaketKategorisi
    {
        Standart = 1,
        Vip = 2,
        Ogrenci = 3,
        Kurumsal = 4
    }

    // Bir üyelik kaydının bulunabileceği aktiflik ve geçerlilik durumlarını tanımlar.
    public enum UyelikDurumu
    {
        Aktif = 1,
        Dondurulmus = 2,
        SuresiDolmus = 3,
        IptalEdildi = 4
    }

    // Üyelerden tahsilat yapılırken kullanılabilecek ödeme türlerini tanımlar.
    public enum OdemeYontemi
    {
        Nakit = 1,
        KrediKarti = 2,
        HavaleEft = 3,
        TaksitliKart = 4
    }

    // Üyelerin spor salonuna kayıt olurken seçebileceği egzersiz hedeflerini tanımlar.
    public enum FitnessHedefi
    {
        KiloVerme = 1,
        KasKazanimi = 2,
        FormKoruma = 3,
        KondisyonArtirma = 4,
        Rehabilitasyon = 5
    }

    // Üyelerin salonu bırakma ihtimaline göre belirlenen risk derecelerini tanımlar.
    public enum ChurnRiskSeviyesi
    {
        Dusuk = 1,
        Orta = 2,
        Yuksek = 3,
        Kritik = 4
    }

    // Yapay zeka özellikleri için seçilebilecek servis sağlayıcı türlerini tanımlar.
    public enum AiSaglayiciTipi
    {
        YerelAkilliMotor = 0,
        GoogleGemini = 1,
        OpenAi = 2
    }

    // Yapay zekanın üretebileceği program ve rapor türlerini tanımlar.
    public enum AiProgramTipi
    {
        AntrenmanProgrami = 1,
        BeslenmePlani = 2,
        KombineProgram = 3,
        YoneticiAnalizi = 4
    }
}
