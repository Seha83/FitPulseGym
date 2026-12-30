using System;
using FitPulse.Entities.Enums;

namespace FitPulse.Business.Strategies
{
    // Üyelik paket kategorisine göre fiyat, indirim ve hakları hesaplayan strateji arayüzüdür.
    public interface IUyelikFiyatStratejisi
    {
        // Uygulanan fiyatlandırma politikasının adını döndürür.
        string StratejiAdi { get; }
        // Paket taban fiyatına uygulanacak indirim oranını döndürür.
        decimal IndirimOraniGetir();
        // Kişisel antrenör seanslarında uygulanacak indirim oranını döndürür.
        decimal PtIndirimOraniGetir();
        // Bu stratejiye ait varsayılan en fazla dondurma gün sayısını döndürür.
        int VarsayilanMaxDondurmaGunuGetir();
        // Taban fiyattan indirim düşülerek ödenecek net tutarı hesaplar.
        decimal NetTutarHesapla(decimal tabanFiyat);
        // Stratejinin üyeye sunduğu hakların kısa özetini döndürür.
        string HaklarOzetiGetir();
    }

    // Tüm üyelik fiyat stratejilerinin ortak temel davranışlarını barındıran soyut sınıftır.
    public abstract class UyelikStratejiBase : IUyelikFiyatStratejisi
    {
        // Alt sınıfların kendi politika adlarını tanımlamasını zorunlu kılar.
        public abstract string StratejiAdi { get; }
        // Alt sınıfların kendi paket indirim oranlarını belirlemesini zorunlu kılar.
        public abstract decimal IndirimOraniGetir();
        // Özel bir oran verilmezse kişisel antrenör indirimini varsayılan olarak sıfır döndürür.
        public virtual decimal PtIndirimOraniGetir() => 0m;
        // Alt sınıfların kendi varsayılan dondurma hakkını belirlemesini zorunlu kılar.
        public abstract int VarsayilanMaxDondurmaGunuGetir();
        // Alt sınıfların kendi haklar özetini yazmasını zorunlu kılar.
        public abstract string HaklarOzetiGetir();

        // Taban fiyat üzerinden indirim oranını düşerek net tutarı iki ondalıkla hesaplar.
        public virtual decimal NetTutarHesapla(decimal tabanFiyat)
        {
            // Negatif bir taban fiyat gelirse geçersiz değer hatası fırlatır.
            if (tabanFiyat < 0)
                throw new ArgumentOutOfRangeException(nameof(tabanFiyat));

            // Stratejinin indirim oranını uygular ve sonucu iki basamağa yuvarlar.
            var indirim = IndirimOraniGetir();
            return Math.Round(tabanFiyat * (1m - indirim), 2);
        }
    }

    // İndirimsiz standart üyelik paketlerinin fiyat ve hak politikasını uygulayan sınıftır.
    public class StandartUyelikStratejisi : UyelikStratejiBase
    {
        // Standart üyelik politikasının görünen adını döndürür.
        public override string StratejiAdi => "Standart Üyelik Politikası";
        // Standart paketlerde indirim uygulanmadığı için sıfır oranı döndürür.
        public override decimal IndirimOraniGetir() => 0.00m;
        // Standart üyeler için varsayılan 15 gün dondurma hakkı tanımlar.
        public override int VarsayilanMaxDondurmaGunuGetir() => 15;
        // Standart üyeliğin sunduğu hakların açıklamasını döndürür.
        public override string HaklarOzetiGetir() => "Fitness & kardiyo erişimi, standart 15 gün dondurma hakkı.";
    }

    // VIP üyelik paketlerine özel indirim ve ayrıcalıkları tanımlayan strateji sınıfıdır.
    public class VipUyelikStratejisi : UyelikStratejiBase
    {
        // VIP üyelik politikasının görünen adını döndürür.
        public override string StratejiAdi => "VIP Platinum Politikası";
        // VIP paketler için yüzde 10 oranında indirim döndürür.
        public override decimal IndirimOraniGetir() => 0.10m;
        // VIP üyeler için kişisel antrenör seanslarında yüzde 25 indirim tanımlar.
        public override decimal PtIndirimOraniGetir() => 0.25m;
        // VIP üyeler için varsayılan 60 gün dondurma hakkı tanımlar.
        public override int VarsayilanMaxDondurmaGunuGetir() => 60;
        // VIP üyeliğin sağladığı ek ayrıcalıkların özetini döndürür.
        public override string HaklarOzetiGetir() => "%10 paket avantajı, %25 PT indirimi, sauna, tüm grup dersleri ve 60 gün dondurma.";
    }

    // Üniversite öğrencilerine yönelik indirim ve dondurma haklarını tanımlayan strateji sınıfıdır.
    public class OgrenciUyelikStratejisi : UyelikStratejiBase
    {
        // Öğrenci üyelik politikasının görünen adını döndürür.
        public override string StratejiAdi => "Öğrenci Destek Politikası";
        // Öğrenci paketleri için yüzde 20 oranında indirim döndürür.
        public override decimal IndirimOraniGetir() => 0.20m;
        // Öğrenci üyeler için kişisel antrenör seanslarında yüzde 10 indirim tanımlar.
        public override decimal PtIndirimOraniGetir() => 0.10m;
        // Öğrenciler için tatil dönemlerini kapsayan 30 gün dondurma hakkı tanımlar.
        public override int VarsayilanMaxDondurmaGunuGetir() => 30;
        // Öğrenci üyeliğinin sunduğu avantajların özetini döndürür.
        public override string HaklarOzetiGetir() => "Üniversite öğrencilerine özel %20 indirim ve tatil dönemleri için 30 gün dondurma.";
    }

    // Anlaşmalı şirket çalışanlarına özel üyelik politikasını uygulayan strateji sınıfıdır.
    public class KurumsalUyelikStratejisi : UyelikStratejiBase
    {
        // Kurumsal üyelik politikasının görünen adını döndürür.
        public override string StratejiAdi => "Kurumsal Anlaşma Politikası";
        // Kurumsal paketler için yüzde 15 oranında indirim döndürür.
        public override decimal IndirimOraniGetir() => 0.15m;
        // Kurumsal üyeler için kişisel antrenör seanslarında yüzde 15 indirim tanımlar.
        public override decimal PtIndirimOraniGetir() => 0.15m;
        // Kurumsal üyeler için varsayılan 40 gün dondurma hakkı tanımlar.
        public override int VarsayilanMaxDondurmaGunuGetir() => 40;
        // Kurumsal anlaşma kapsamındaki hakların özetini döndürür.
        public override string HaklarOzetiGetir() => "Anlaşmalı şirket personeline %15 indirim, %15 PT avantajı ve 40 gün dondurma.";
    }

    // Paket kategorisine göre uygun fiyat stratejisi nesnesini üreten fabrika sınıfıdır.
    public static class UyelikStratejiFabrikasi
    {
        // Verilen paket kategorisine karşılık gelen strateji sınıfını oluşturup döndürür.
        public static IUyelikFiyatStratejisi Olustur(PaketKategorisi kategori)
        {
            // Kategori değerine göre ilgili strateji nesnesini seçer.
            switch (kategori)
            {
                case PaketKategorisi.Vip: return new VipUyelikStratejisi();
                case PaketKategorisi.Ogrenci: return new OgrenciUyelikStratejisi();
                case PaketKategorisi.Kurumsal: return new KurumsalUyelikStratejisi();
                default: return new StandartUyelikStratejisi();
            }
        }
    }
}
