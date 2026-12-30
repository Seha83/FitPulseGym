namespace FitPulse.Entities.Enums
{
    // Uygulamaya giriş yapan personellerin yetki seviyelerini tanımladığımız seçenekler.
    public enum KullaniciRolu
    {
        Yonetici = 1,
        Resepsiyon = 2,
        Antrenor = 3
    }

    // Kişi kayıtlarında ve BMR hesabında kullandığımız cinsiyet seçenekleri.
    public enum Cinsiyet
    {
        Belirtilmemis = 0,
        Erkek = 1,
        Kadin = 2
    }

    // OOP - Çok Biçimlilik: Farklı indirim ve hak kurallarını belirleyen üyelik paket kategorileri.
    public enum PaketKategorisi
    {
        Standart = 1,
        Vip = 2,
        Ogrenci = 3,
        Kurumsal = 4
    }

    // Bir üyeliğin aktif, dondurulmuş, süresi dolmuş veya iptal durumlarını gösteren seçenekler.
    public enum UyelikDurumu
    {
        Aktif = 1,
        Dondurulmus = 2,
        SuresiDolmus = 3,
        IptalEdildi = 4
    }

    // Tahsilat ekranında seçilebilen ödeme yöntemleri.
    public enum OdemeYontemi
    {
        Nakit = 1,
        KrediKarti = 2,
        HavaleEft = 3,
        TaksitliKart = 4
    }

    // Üyelerin spor hedeflerini ve yapay zeka önerilerini şekillendiren hedef seçenekleri.
    public enum FitnessHedefi
    {
        KiloVerme = 1,
        KasKazanimi = 2,
        FormKoruma = 3,
        KondisyonArtirma = 4,
        Rehabilitasyon = 5
    }

    // Yapay Zeka (ML.NET): Üyelerin salonu bırakma riskini sınıflandırdığımız risk seviyeleri.
    public enum ChurnRiskSeviyesi
    {
        Dusuk = 1,
        Orta = 2,
        Yuksek = 3,
        Kritik = 4
    }

    // Yapay zeka asistanında seçilebilen yerel motor veya bulut API sağlayıcıları.
    public enum AiSaglayiciTipi
    {
        YerelAkilliMotor = 0,
        GoogleGemini = 1,
        OpenAi = 2
    }

    // Yapay zekadan üretilebilen antrenman, beslenme ve yönetici analizi program türleri.
    public enum AiProgramTipi
    {
        AntrenmanProgrami = 1,
        BeslenmePlani = 2,
        KombineProgram = 3,
        YoneticiAnalizi = 4
    }
}
