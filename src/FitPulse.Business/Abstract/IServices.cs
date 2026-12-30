using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.DTOs;
using FitPulse.Entities.Enums;

namespace FitPulse.Business.Abstract
{
    // OOP - Soyutlama: Personel girişi ve kullanıcı yönetimi için servis sözleşmesi.
    public interface IAuthService
    {
        IslemSonucu<Personel> GirisYap(string kullaniciAdi, string parola);
        List<Personel> TumPersonelleriGetir();
        IslemSonucu<Personel> PersonelEkle(Personel personel, string duzParola);
        IslemSonucu<bool> PersonelSil(int personelId);
    }

    // Üye listeleme, ekleme, güncelleme ve silme işlemlerinin servis sözleşmesi.
    public interface IUyeService
    {
        List<Uye> TumUyeleriGetir(bool sadeceAktifler = false);
        Uye DetayliGetir(int uyeId);
        IslemSonucu<Uye> Ekle(Uye uye);
        IslemSonucu<Uye> Guncelle(Uye uye);
        IslemSonucu<bool> Sil(int uyeId);
    }

    // Antrenör kayıtlarını yönettiğimiz servis sözleşmesi.
    public interface IAntrenorService
    {
        List<Antrenor> TumunuGetir();
        IslemSonucu<Antrenor> Ekle(Antrenor antrenor);
        IslemSonucu<Antrenor> Guncelle(Antrenor antrenor);
        IslemSonucu<bool> Sil(int antrenorId);
    }

    // Üyelik paketlerini tanımlayıp yönettiğimiz servis sözleşmesi.
    public interface IPaketService
    {
        List<UyelikPaketi> TumPaketleriGetir();
        IslemSonucu<UyelikPaketi> Ekle(UyelikPaketi paket);
        IslemSonucu<UyelikPaketi> Guncelle(UyelikPaketi paket);
        IslemSonucu<bool> Sil(int paketId);
    }

    // Üyelik başlatma, dondurma, yenileme ve iptal işlemlerinin servis sözleşmesi.
    public interface IUyelikService
    {
        List<Uyelik> TumUyelikleriGetir();
        List<Uyelik> UyeUyelikleriniGetir(int uyeId);
        Uyelik AktifUyelikGetir(int uyeId);
        IslemSonucu<Uyelik> UyelikBaslat(int uyeId, int paketId, DateTime baslangicTarihi, OdemeYontemi odemeYontemi, int? personelId, string notlar = "");
        IslemSonucu<Uyelik> UyelikDondur(int uyelikId, int gunSayisi, string neden);
        IslemSonucu<Uyelik> UyelikAktiflestir(int uyelikId);
        IslemSonucu<Uyelik> UyelikYenile(int uyelikId, int ekGun, decimal ekTutar, OdemeYontemi odemeYontemi, int? personelId);
        IslemSonucu<bool> UyelikIptalEt(int uyelikId, string neden);
        void SuresiDolanlariGuncelle();
    }

    // Tahsilat ve ödeme geçmişi işlemlerinin servis sözleşmesi.
    public interface IOdemeService
    {
        List<Odeme> TumOdemeleriGetir(DateTime? baslangic = null, DateTime? bitis = null, OdemeYontemi? yontem = null);
        Odeme IdIleDetayliGetir(int odemeId);
        IslemSonucu<Odeme> OdemeEkle(Odeme odeme);
        IslemSonucu<bool> OdemeSil(int odemeId);
    }

    // Turnike giriş-çıkış ve anlık salondaki üye takibinin servis sözleşmesi.
    public interface IGirisCikisService
    {
        List<GirisCikisKaydi> SonKayitlariGetir(int gun = 30);
        List<GirisCikisKaydi> SuAnSalondakileriGetir();
        IslemSonucu<GirisCikisKaydi> GirisYap(int uyeId, string not = "");
        IslemSonucu<GirisCikisKaydi> CikisYap(int uyeId);
    }

    // Grup dersleri ve derse üye kaydı işlemlerinin servis sözleşmesi.
    public interface IDersService
    {
        List<GrupDersi> TumDersleriGetir();
        IslemSonucu<GrupDersi> DersEkle(GrupDersi ders);
        IslemSonucu<bool> DersSil(int dersId);
        IslemSonucu<DersKaydi> UyeyiDerseKaydet(int dersId, int uyeId);
        IslemSonucu<bool> DersKaydiSil(int dersKaydiId);
    }

    // Üyelerin vücut ölçümü (BKİ/BMR) kayıtlarını yöneten servis sözleşmesi.
    public interface IOlcumService
    {
        List<VucutOlcumu> TumOlcumleriGetir(int? uyeId = null);
        IslemSonucu<VucutOlcumu> OlcumEkle(VucutOlcumu olcum);
        IslemSonucu<bool> OlcumSil(int olcumId);
    }

    // Ana ekran özet kartları ve grafik verilerini sağlayan servis sözleşmesi.
    public interface IDashboardService
    {
        DashboardOzetDto OzetGetir();
    }

    // Yapay Zeka (ML.NET): Üye kayıp riski model eğitimi ve tahmin servis sözleşmesi.
    public interface IChurnPredictionService
    {
        ChurnModelMetrikDto ModeliEgitVeKaydet();
        ChurnModelMetrikDto SonMetrikleriGetir();
        List<UyeChurnTahminDto> TumUyelerIcinTahminYap();
    }

    // OOP - Çok Biçimlilik: Gemini, OpenAI ve yerel yapay zeka motorlarının ortak arayüzü.
    public interface IAiProvider
    {
        string SaglayiciAdi { get; }
        Task<string> YanitUretAsync(string sistemTalimati, string kullaniciIstegi);
    }

    // Yapay Zeka Koçluk: Kişisel spor programı ve yönetici asistanı servis sözleşmesi.
    public interface IAiCoachService
    {
        Task<AiYanitDto> KisiselProgramUretAsync(int uyeId, AiProgramTipi programTipi, string ekNotlar = "");
        Task<AiYanitDto> YoneticiSorusuSorAsync(string soru);
        Task<IslemSonucu<string>> BaglantiTestiAsync(AiAyarlariDto ayarlar);
        List<AiProgramKaydi> GecmisProgramlariGetir(int? uyeId = null);
    }
}
