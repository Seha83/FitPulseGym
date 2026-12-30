using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    // Üyelerin vücut ölçümlerini, BKİ ve bazal metabolizma değerlerini saklayan sınıftır.
    public class VucutOlcumu : BaseEntity
    {
        // Boy ve kilo değerlerini kapsüllemek için kullanılan gizli alanlardır.
        private double _boyCm = 170;
        private double _kiloKg = 70;

        // Ölçümün yapıldığı üyeyi, ölçümü yapan antrenörü ve ölçüm tarihini tutar.
        public int UyeId { get; set; }
        public int? AntrenorId { get; set; }
        public DateTime OlcumTarihi { get; set; } = DateTime.Today;

        // Üyenin santimetre cinsinden boyunu saklar ve 100 ile 250 cm dışında değer girilmesini engeller.
        public double BoyCm
        {
            get => _boyCm;
            set
            {
                // Boy değeri geçerli aralığın dışındaysa hata fırlatır.
                if (value < 100 || value > 250)
                    throw new ArgumentOutOfRangeException(nameof(BoyCm), "Boy 100 - 250 cm aralığında olmalıdır.");
                _boyCm = value;
            }
        }

        // Üyenin kilogram cinsinden kilosunu saklar ve 25 ile 300 kg dışında değer girilmesini engeller.
        public double KiloKg
        {
            get => _kiloKg;
            set
            {
                // Kilo değeri geçerli aralığın dışındaysa hata fırlatır.
                if (value < 25 || value > 300)
                    throw new ArgumentOutOfRangeException(nameof(KiloKg), "Kilo 25 - 300 kg aralığında olmalıdır.");
                _kiloKg = value;
            }
        }

        // Yağ oranı, kas kütlesi, çevre ölçümleri, BKİ, BMR ve ölçüm notlarını tutar.
        public double YagOrani { get; set; }
        public double KasKutlesiKg { get; set; }
        public double BelCm { get; set; }
        public double GogusCm { get; set; }
        public double KolCm { get; set; }
        public double Bki { get; set; }
        public double Bmr { get; set; }
        public string Notlar { get; set; } = string.Empty;

        // Ölçümün bağlı olduğu üye ve ölçümü alan antrenör nesnelerine erişim sağlar.
        public virtual Uye Uye { get; set; }
        public virtual Antrenor Antrenor { get; set; }

        // Hesaplanan BKİ değerine göre üyenin kilo kategorisini metin olarak döndürür.
        [NotMapped]
        public string BkiKategori
        {
            get
            {
                // BKİ eşik değerlerine göre Zayıf, Normal, Fazla Kilolu veya Obez sonucunu belirler.
                if (Bki < 18.5) return "Zayıf";
                if (Bki < 25.0) return "Normal";
                if (Bki < 30.0) return "Fazla Kilolu";
                return "Obez";
            }
        }

        // Boy, kilo, yaş ve cinsiyete göre BKİ ve bazal metabolizma hızını hesaplayıp kayda işler.
        public void MetrikleriHesapla(int yas, Cinsiyet cinsiyet)
        {
            // Boyu metreye çevirip beden kitle indeksini iki ondalık basamakla hesaplar.
            double boyMetre = BoyCm / 100.0;
            Bki = Math.Round(KiloKg / (boyMetre * boyMetre), 2);

            // Mifflin-St Jeor formülüne göre cinsiyete özel günlük bazal metabolizma kalorisini hesaplar.
            double temel = (10 * KiloKg) + (6.25 * BoyCm) - (5 * yas);
            Bmr = Math.Round(cinsiyet == Cinsiyet.Kadin ? temel - 161 : temel + 5, 0);
        }

        // Ölçüm kaydında üye seçimi ve yağ oranı aralığını doğrular.
        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();
            // Ölçüm için geçerli bir üye seçilip seçilmediğini kontrol eder.
            if (UyeId <= 0) hatalar.Add("Ölçüm için üye seçilmelidir.");
            // Yağ oranının yüzde 0 ile 70 arasında geçerli bir değer olmasını kontrol eder.
            if (YagOrani < 0 || YagOrani > 70) hatalar.Add("Yağ oranı %0 - %70 arasında olmalıdır.");
            return hatalar;
        }
    }
}
