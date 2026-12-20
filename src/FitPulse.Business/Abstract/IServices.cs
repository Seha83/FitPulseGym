using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.DTOs;
using FitPulse.Entities.Enums;

namespace FitPulse.Business.Abstract
{
    public interface IAuthService
    {
        IslemSonucu<Personel> GirisYap(string kullaniciAdi, string parola);
        List<Personel> TumPersonelleriGetir();
        IslemSonucu<Personel> PersonelEkle(Personel personel, string duzParola);
        IslemSonucu<bool> PersonelSil(int personelId);
    }

    public interface IUyeService
    {
        List<Uye> TumUyeleriGetir(bool sadeceAktifler = false);
        Uye DetayliGetir(int uyeId);
        IslemSonucu<Uye> Ekle(Uye uye);
        IslemSonucu<Uye> Guncelle(Uye uye);
        IslemSonucu<bool> Sil(int uyeId);
    }

    public interface IAntrenorService
    {
        List<Antrenor> TumunuGetir();
        IslemSonucu<Antrenor> Ekle(Antrenor antrenor);
        IslemSonucu<Antrenor> Guncelle(Antrenor antrenor);
        IslemSonucu<bool> Sil(int antrenorId);
    }

    public interface IPaketService
    {
        List<UyelikPaketi> TumPaketleriGetir();
        IslemSonucu<UyelikPaketi> Ekle(UyelikPaketi paket);
        IslemSonucu<UyelikPaketi> Guncelle(UyelikPaketi paket);
        IslemSonucu<bool> Sil(int paketId);
    }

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

    public interface IOdemeService
    {
        List<Odeme> TumOdemeleriGetir(DateTime? baslangic = null, DateTime? bitis = null, OdemeYontemi? yontem = null);
        Odeme IdIleDetayliGetir(int odemeId);
        IslemSonucu<Odeme> OdemeEkle(Odeme odeme);
        IslemSonucu<bool> OdemeSil(int odemeId);
    }

    public interface IGirisCikisService
    {
        List<GirisCikisKaydi> SonKayitlariGetir(int gun = 30);
        List<GirisCikisKaydi> SuAnSalondakileriGetir();
        IslemSonucu<GirisCikisKaydi> GirisYap(int uyeId, string not = "");
        IslemSonucu<GirisCikisKaydi> CikisYap(int uyeId);
    }

    public interface IDersService
    {
        List<GrupDersi> TumDersleriGetir();
        IslemSonucu<GrupDersi> DersEkle(GrupDersi ders);
        IslemSonucu<bool> DersSil(int dersId);
        IslemSonucu<DersKaydi> UyeyiDerseKaydet(int dersId, int uyeId);
        IslemSonucu<bool> DersKaydiSil(int dersKaydiId);
    }

    public interface IOlcumService
    {
        List<VucutOlcumu> TumOlcumleriGetir(int? uyeId = null);
        IslemSonucu<VucutOlcumu> OlcumEkle(VucutOlcumu olcum);
        IslemSonucu<bool> OlcumSil(int olcumId);
    }

    public interface IDashboardService
    {
        DashboardOzetDto OzetGetir();
    }

    public interface IChurnPredictionService
    {
        ChurnModelMetrikDto ModeliEgitVeKaydet();
        ChurnModelMetrikDto SonMetrikleriGetir();
        List<UyeChurnTahminDto> TumUyelerIcinTahminYap();
    }

    public interface IAiProvider
    {
        string SaglayiciAdi { get; }
        Task<string> YanitUretAsync(string sistemTalimati, string kullaniciIstegi);
    }

    public interface IAiCoachService
    {
        Task<AiYanitDto> KisiselProgramUretAsync(int uyeId, AiProgramTipi programTipi, string ekNotlar = "");
        Task<AiYanitDto> YoneticiSorusuSorAsync(string soru);
        Task<IslemSonucu<string>> BaglantiTestiAsync(AiAyarlariDto ayarlar);
        List<AiProgramKaydi> GecmisProgramlariGetir(int? uyeId = null);
    }
}
