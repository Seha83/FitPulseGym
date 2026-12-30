using System;
using FitPulse.Entities.Enums;

namespace FitPulse.Business.Strategies
{
    // OOP - Çok Biçimlilik (Strategy Deseni): Paket tipine göre fiyat ve indirim hesaplayan ortak arayüz.
    public interface IUyelikFiyatStratejisi
    {
        string StratejiAdi { get; }
        decimal IndirimOraniGetir();
        decimal PtIndirimOraniGetir();
        int VarsayilanMaxDondurmaGunuGetir();
        decimal NetTutarHesapla(decimal tabanFiyat);
        string HaklarOzetiGetir();
    }

    // OOP - Soyutlama ve Kalıtım: Tüm paket stratejilerinin ortak net tutar hesabını paylaşan temel sınıf.
    public abstract class UyelikStratejiBase : IUyelikFiyatStratejisi
    {
        public abstract string StratejiAdi { get; }
        public abstract decimal IndirimOraniGetir();
        public virtual decimal PtIndirimOraniGetir() => 0m;
        public abstract int VarsayilanMaxDondurmaGunuGetir();
        public abstract string HaklarOzetiGetir();

        // Taban fiyata seçili stratejinin indirim oranını uygulayıp net tutarı hesapladığımız metot.
        public virtual decimal NetTutarHesapla(decimal tabanFiyat)
        {
            if (tabanFiyat < 0)
                throw new ArgumentOutOfRangeException(nameof(tabanFiyat));

            var indirim = IndirimOraniGetir();
            return Math.Round(tabanFiyat * (1m - indirim), 2);
        }
    }

    // İndirimsiz standart paket fiyat ve 15 gün dondurma politikasını tanımlayan sınıf.
    public class StandartUyelikStratejisi : UyelikStratejiBase
    {
        public override string StratejiAdi => "Standart Üyelik Politikası";
        public override decimal IndirimOraniGetir() => 0.00m;
        public override int VarsayilanMaxDondurmaGunuGetir() => 15;
        public override string HaklarOzetiGetir() => "Fitness & kardiyo erişimi, standart 15 gün dondurma hakkı.";
    }

    // OOP - Çok Biçimlilik: VIP üyeler için %10 paket, %25 PT indirimi ve 60 gün dondurma hesaplayan sınıf.
    public class VipUyelikStratejisi : UyelikStratejiBase
    {
        public override string StratejiAdi => "VIP Platinum Politikası";
        public override decimal IndirimOraniGetir() => 0.10m;
        public override decimal PtIndirimOraniGetir() => 0.25m;
        public override int VarsayilanMaxDondurmaGunuGetir() => 60;
        public override string HaklarOzetiGetir() => "%10 paket avantajı, %25 PT indirimi, sauna, tüm grup dersleri ve 60 gün dondurma.";
    }

    // OOP - Çok Biçimlilik: Öğrencilere %20 paket indirimi ve 30 gün dondurma hakkı tanımlayan sınıf.
    public class OgrenciUyelikStratejisi : UyelikStratejiBase
    {
        public override string StratejiAdi => "Öğrenci Destek Politikası";
        public override decimal IndirimOraniGetir() => 0.20m;
        public override decimal PtIndirimOraniGetir() => 0.10m;
        public override int VarsayilanMaxDondurmaGunuGetir() => 30;
        public override string HaklarOzetiGetir() => "Üniversite öğrencilerine özel %20 indirim ve tatil dönemleri için 30 gün dondurma.";
    }

    // OOP - Çok Biçimlilik: Anlaşmalı şirket personeline %15 indirim ve 40 gün dondurma tanımlayan sınıf.
    public class KurumsalUyelikStratejisi : UyelikStratejiBase
    {
        public override string StratejiAdi => "Kurumsal Anlaşma Politikası";
        public override decimal IndirimOraniGetir() => 0.15m;
        public override decimal PtIndirimOraniGetir() => 0.15m;
        public override int VarsayilanMaxDondurmaGunuGetir() => 40;
        public override string HaklarOzetiGetir() => "Anlaşmalı şirket personeline %15 indirim, %15 PT avantajı ve 40 gün dondurma.";
    }

    // Factory Deseni: Seçilen paket kategorisine göre uygun fiyat stratejisini üreten fabrika sınıfı.
    public static class UyelikStratejiFabrikasi
    {
        // Paket kategorisine bakıp ilgili indirim stratejisi nesnesini döndürdüğümüz metot.
        public static IUyelikFiyatStratejisi Olustur(PaketKategorisi kategori)
        {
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
