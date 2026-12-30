using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    // OOP - Kapsülleme: Üyenin boy, kilo ve vücut ölçümlerini geçerli aralıklarla sakladığımız takip sınıfı.
    public class VucutOlcumu : BaseEntity
    {
        private double _boyCm = 170;
        private double _kiloKg = 70;

        public int UyeId { get; set; }
        public int? AntrenorId { get; set; }
        public DateTime OlcumTarihi { get; set; } = DateTime.Today;

        public double BoyCm
        {
            get => _boyCm;
            set
            {
                if (value < 100 || value > 250)
                    throw new ArgumentOutOfRangeException(nameof(BoyCm), "Boy 100 - 250 cm aralığında olmalıdır.");
                _boyCm = value;
            }
        }

        public double KiloKg
        {
            get => _kiloKg;
            set
            {
                if (value < 25 || value > 300)
                    throw new ArgumentOutOfRangeException(nameof(KiloKg), "Kilo 25 - 300 kg aralığında olmalıdır.");
                _kiloKg = value;
            }
        }

        public double YagOrani { get; set; }
        public double KasKutlesiKg { get; set; }
        public double BelCm { get; set; }
        public double GogusCm { get; set; }
        public double KolCm { get; set; }
        public double Bki { get; set; }
        public double Bmr { get; set; }
        public string Notlar { get; set; } = string.Empty;

        public virtual Uye Uye { get; set; }
        public virtual Antrenor Antrenor { get; set; }

        [NotMapped]
        public string BkiKategori
        {
            get
            {
                if (Bki < 18.5) return "Zayıf";
                if (Bki < 25.0) return "Normal";
                if (Bki < 30.0) return "Fazla Kilolu";
                return "Obez";
            }
        }

        // Boy, kilo, yaş ve cinsiyete göre BKİ (BMI) ve bazal metabolizma (BMR) değerlerini hesapladığımız metot.
        public void MetrikleriHesapla(int yas, Cinsiyet cinsiyet)
        {
            double boyMetre = BoyCm / 100.0;
            Bki = Math.Round(KiloKg / (boyMetre * boyMetre), 2);

            double temel = (10 * KiloKg) + (6.25 * BoyCm) - (5 * yas);
            Bmr = Math.Round(cinsiyet == Cinsiyet.Kadin ? temel - 161 : temel + 5, 0);
        }

        // Ölçüm kaydında üye seçimi ve yağ oranı aralığını kontrol ettiğimiz metot.
        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();
            if (UyeId <= 0) hatalar.Add("Ölçüm için üye seçilmelidir.");
            if (YagOrani < 0 || YagOrani > 70) hatalar.Add("Yağ oranı %0 - %70 arasında olmalıdır.");
            return hatalar;
        }
    }
}
