using System;
using FitPulse.Entities.Enums;

namespace FitPulse.Business.Strategies
{
    /// <summary>
    /// Üyelik paket kategorisine göre fiyat, indirim ve hak hesaplayan çok biçimli (polymorphic) strateji arayüzü.
    /// </summary>
    public interface IUyelikFiyatStratejisi
    {
        string StratejiAdi { get; }
        decimal IndirimOraniGetir();
        decimal PtIndirimOraniGetir();
        int VarsayilanMaxDondurmaGunuGetir();
        decimal NetTutarHesapla(decimal tabanFiyat);
        string HaklarOzetiGetir();
    }

    public abstract class UyelikStratejiBase : IUyelikFiyatStratejisi
    {
        public abstract string StratejiAdi { get; }
        public abstract decimal IndirimOraniGetir();
        public virtual decimal PtIndirimOraniGetir() => 0m;
        public abstract int VarsayilanMaxDondurmaGunuGetir();
        public abstract string HaklarOzetiGetir();

        public virtual decimal NetTutarHesapla(decimal tabanFiyat)
        {
            if (tabanFiyat < 0)
                throw new ArgumentOutOfRangeException(nameof(tabanFiyat));

            var indirim = IndirimOraniGetir();
            return Math.Round(tabanFiyat * (1m - indirim), 2);
        }
    }

    public class StandartUyelikStratejisi : UyelikStratejiBase
    {
        public override string StratejiAdi => "Standart Üyelik Politikası";
        public override decimal IndirimOraniGetir() => 0.00m;
        public override int VarsayilanMaxDondurmaGunuGetir() => 15;
        public override string HaklarOzetiGetir() => "Fitness & kardiyo erişimi, standart 15 gün dondurma hakkı.";
    }

    public class VipUyelikStratejisi : UyelikStratejiBase
    {
        public override string StratejiAdi => "VIP Platinum Politikası";
        public override decimal IndirimOraniGetir() => 0.10m;
        public override decimal PtIndirimOraniGetir() => 0.25m;
        public override int VarsayilanMaxDondurmaGunuGetir() => 60;
        public override string HaklarOzetiGetir() => "%10 paket avantajı, %25 PT indirimi, sauna, tüm grup dersleri ve 60 gün dondurma.";
    }

    public class OgrenciUyelikStratejisi : UyelikStratejiBase
    {
        public override string StratejiAdi => "Öğrenci Destek Politikası";
        public override decimal IndirimOraniGetir() => 0.20m;
        public override decimal PtIndirimOraniGetir() => 0.10m;
        public override int VarsayilanMaxDondurmaGunuGetir() => 30;
        public override string HaklarOzetiGetir() => "Üniversite öğrencilerine özel %20 indirim ve tatil dönemleri için 30 gün dondurma.";
    }

    public class KurumsalUyelikStratejisi : UyelikStratejiBase
    {
        public override string StratejiAdi => "Kurumsal Anlaşma Politikası";
        public override decimal IndirimOraniGetir() => 0.15m;
        public override decimal PtIndirimOraniGetir() => 0.15m;
        public override int VarsayilanMaxDondurmaGunuGetir() => 40;
        public override string HaklarOzetiGetir() => "Anlaşmalı şirket personeline %15 indirim, %15 PT avantajı ve 40 gün dondurma.";
    }

    /// <summary>
    /// Factory tasarım deseni ile PaketKategorisi'ne uygun polimorfik strateji nesnesini üretir.
    /// </summary>
    public static class UyelikStratejiFabrikasi
    {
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
