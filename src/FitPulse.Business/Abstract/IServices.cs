using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.DTOs;
using FitPulse.Entities.Enums;

namespace FitPulse.Business.Abstract
{
    // Personel giriş ve kullanıcı yönetimi işlemlerini tanımlayan servis arayüzüdür.
    public interface IAuthService
    {
        // Kullanıcı adı ve parola ile sisteme giriş yapılmasını sağlar.
        IslemSonucu<Personel> GirisYap(string kullaniciAdi, string parola);
        // Sistemdeki tüm personel kayıtlarını listeler.
        List<Personel> TumPersonelleriGetir();
        // Yeni bir personel hesabını şifrelenmiş parolasıyla sisteme ekler.
        IslemSonucu<Personel> PersonelEkle(Personel personel, string duzParola);
        // Belirtilen numaraya sahip personel kaydını sistemden siler.
        IslemSonucu<bool> PersonelSil(int personelId);
    }

    // Spor salonu üyeleriyle ilgili temel veri işlemlerini tanımlayan arayüzdür.
    public interface IUyeService
    {
        // Tüm üyeleri veya isteğe bağlı olarak yalnızca aktif üyeleri getirir.
        List<Uye> TumUyeleriGetir(bool sadeceAktifler = false);
        // Bir üyenin tüm ilişkili kayıtlarıyla birlikte ayrıntılı bilgilerini getirir.
        Uye DetayliGetir(int uyeId);
        // Sisteme yeni bir spor salonu üyesi kaydeder.
        IslemSonucu<Uye> Ekle(Uye uye);
        // Mevcut bir üyenin bilgilerini günceller.
        IslemSonucu<Uye> Guncelle(Uye uye);
        // Belirtilen üyeyi veritabanından siler.
        IslemSonucu<bool> Sil(int uyeId);
    }

    // Antrenör kayıtlarının yönetimini tanımlayan servis arayüzüdür.
    public interface IAntrenorService
    {
        // Sistemdeki tüm antrenörleri dersleriyle birlikte listeler.
        List<Antrenor> TumunuGetir();
        // Yeni bir antrenör kaydı oluşturur.
        IslemSonucu<Antrenor> Ekle(Antrenor antrenor);
        // Mevcut bir antrenörün bilgilerini günceller.
        IslemSonucu<Antrenor> Guncelle(Antrenor antrenor);
        // Belirtilen antrenörü sistemden siler.
        IslemSonucu<bool> Sil(int antrenorId);
    }

    // Üyelik paketlerinin yönetim işlemlerini tanımlayan servis arayüzüdür.
    public interface IPaketService
    {
        // Tanımlı tüm üyelik paketlerini listeler.
        List<UyelikPaketi> TumPaketleriGetir();
        // Sisteme yeni bir üyelik paketi ekler.
        IslemSonucu<UyelikPaketi> Ekle(UyelikPaketi paket);
        // Mevcut bir üyelik paketinin özelliklerini günceller.
        IslemSonucu<UyelikPaketi> Guncelle(UyelikPaketi paket);
        // Belirtilen üyelik paketini sistemden siler.
        IslemSonucu<bool> Sil(int paketId);
    }

    // Üyelik başlatma, dondurma, yenileme ve iptal işlemlerini tanımlayan arayüzdür.
    public interface IUyelikService
    {
        // Sistemdeki tüm üyelik kayıtlarını getirir.
        List<Uyelik> TumUyelikleriGetir();
        // Belirli bir üyeye ait geçmiş ve güncel tüm üyelikleri listeler.
        List<Uyelik> UyeUyelikleriniGetir(int uyeId);
        // Bir üyenin aktif veya dondurulmuş son üyeliğini getirir.
        Uyelik AktifUyelikGetir(int uyeId);
        // Bir üye için seçilen paketle yeni üyelik başlatır ve ilk ödemesini alır.
        IslemSonucu<Uyelik> UyelikBaslat(int uyeId, int paketId, DateTime baslangicTarihi, OdemeYontemi odemeYontemi, int? personelId, string notlar = "");
        // Aktif bir üyeliği belirtilen gün sayısı kadar dondurur.
        IslemSonucu<Uyelik> UyelikDondur(int uyelikId, int gunSayisi, string neden);
        // Dondurulmuş bir üyeliği yeniden aktif duruma getirir.
        IslemSonucu<Uyelik> UyelikAktiflestir(int uyelikId);
        // Mevcut bir üyeliğin süresini uzatır ve ek ücret varsa ödeme kaydı oluşturur.
        IslemSonucu<Uyelik> UyelikYenile(int uyelikId, int ekGun, decimal ekTutar, OdemeYontemi odemeYontemi, int? personelId);
        // Belirtilen üyeliği gerekçesiyle birlikte iptal eder.
        IslemSonucu<bool> UyelikIptalEt(int uyelikId, string neden);
        // Bitiş tarihi geçmiş aktif üyeliklerin durumunu süresi dolmuş olarak günceller.
        void SuresiDolanlariGuncelle();
    }

    // Ödeme ve tahsilat kayıtlarının yönetimini tanımlayan servis arayüzüdür.
    public interface IOdemeService
    {
        // Ödemeleri isteğe bağlı tarih aralığı ve ödeme yöntemine göre filtreleyerek listeler.
        List<Odeme> TumOdemeleriGetir(DateTime? baslangic = null, DateTime? bitis = null, OdemeYontemi? yontem = null);
        // Bir ödeme kaydını üye, paket ve personel bilgileriyle birlikte detaylı getirir.
        Odeme IdIleDetayliGetir(int odemeId);
        // Sisteme yeni bir tahsilat kaydı ekler.
        IslemSonucu<Odeme> OdemeEkle(Odeme odeme);
        // Belirtilen ödeme kaydını sistemden siler.
        IslemSonucu<bool> OdemeSil(int odemeId);
    }

    // Üyelerin salon turnike giriş ve çıkış işlemlerini tanımlayan arayüzdür.
    public interface IGirisCikisService
    {
        // Belirtilen son gün sayısı içindeki salon giriş-çıkış kayıtlarını getirir.
        List<GirisCikisKaydi> SonKayitlariGetir(int gun = 30);
        // Çıkış yapmamış yani şu an salonda bulunan üyelerin kayıtlarını listeler.
        List<GirisCikisKaydi> SuAnSalondakileriGetir();
        // Üyenin üyelik durumunu kontrol ederek salona giriş kaydı oluşturur.
        IslemSonucu<GirisCikisKaydi> GirisYap(int uyeId, string not = "");
        // Salondaki üyenin çıkış saatini kaydederek giriş kaydını kapatır.
        IslemSonucu<GirisCikisKaydi> CikisYap(int uyeId);
    }

    // Grup dersleri ve ders kayıt işlemlerini tanımlayan servis arayüzüdür.
    public interface IDersService
    {
        // Tüm grup derslerini antrenör ve katılımcı bilgileriyle listeler.
        List<GrupDersi> TumDersleriGetir();
        // Takvime yeni bir grup dersi ekler.
        IslemSonucu<GrupDersi> DersEkle(GrupDersi ders);
        // Belirtilen grup dersini sistemden siler.
        IslemSonucu<bool> DersSil(int dersId);
        // Kontenjan uygunsa üyeyi seçilen grup dersine kaydeder.
        IslemSonucu<DersKaydi> UyeyiDerseKaydet(int dersId, int uyeId);
        // Bir üyenin grup dersi kaydını iptal eder.
        IslemSonucu<bool> DersKaydiSil(int dersKaydiId);
    }

    // Üyelerin vücut ölçüm kayıtlarını yöneten servis arayüzüdür.
    public interface IOlcumService
    {
        // Tüm ölçümleri veya belirli bir üyenin vücut ölçümlerini listeler.
        List<VucutOlcumu> TumOlcumleriGetir(int? uyeId = null);
        // Yeni bir vücut ölçümü ekler ve sağlık metriklerini hesaplatır.
        IslemSonucu<VucutOlcumu> OlcumEkle(VucutOlcumu olcum);
        // Belirtilen vücut ölçüm kaydını siler.
        IslemSonucu<bool> OlcumSil(int olcumId);
    }

    // Ana ekran özet istatistiklerini ve grafik verilerini sağlayan arayüzdür.
    public interface IDashboardService
    {
        // Salonun güncel özet sayılarını, gelirlerini ve grafik listelerini hesaplar.
        DashboardOzetDto OzetGetir();
    }

    // Makine öğrenmesi ile üye kayıp riski tahminini tanımlayan servis arayüzüdür.
    public interface IChurnPredictionService
    {
        // Üye kayıp tahmin modelini yeniden eğitir ve diske kaydeder.
        ChurnModelMetrikDto ModeliEgitVeKaydet();
        // En son eğitilen modelin doğruluk ve performans metriklerini getirir.
        ChurnModelMetrikDto SonMetrikleriGetir();
        // Tüm aktif üyeler için kayıp riski tahmini ve aksiyon önerisi üretir.
        List<UyeChurnTahminDto> TumUyelerIcinTahminYap();
    }

    // Farklı yapay zeka sağlayıcılarının ortak sözleşmesini tanımlayan arayüzdür.
    public interface IAiProvider
    {
        // Kullanılan yapay zeka sağlayıcısının görünen adını döndürür.
        string SaglayiciAdi { get; }
        // Verilen sistem talimatı ve kullanıcı isteğine göre asenkron metin yanıtı üretir.
        Task<string> YanitUretAsync(string sistemTalimati, string kullaniciIstegi);
    }

    // Yapay zeka antrenör ve yönetici asistanı işlemlerini tanımlayan arayüzdür.
    public interface IAiCoachService
    {
        // Üyenin verilerine göre kişiselleştirilmiş antrenman veya beslenme programı üretir.
        Task<AiYanitDto> KisiselProgramUretAsync(int uyeId, AiProgramTipi programTipi, string ekNotlar = "");
        // Yöneticinin salon verilerine dair sorduğu doğal dil sorusunu yanıtlar.
        Task<AiYanitDto> YoneticiSorusuSorAsync(string soru);
        // Girilen yapay zeka ayarlarıyla sağlayıcı bağlantısının çalışıp çalışmadığını test eder.
        Task<IslemSonucu<string>> BaglantiTestiAsync(AiAyarlariDto ayarlar);
        // Daha önce yapay zeka tarafından üretilmiş program kayıtlarını listeler.
        List<AiProgramKaydi> GecmisProgramlariGetir(int? uyeId = null);
    }
}
