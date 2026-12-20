using System;
using System.Collections.Generic;
using FitPulse.Entities.Abstract;

namespace FitPulse.Entities.Concrete
{
    /// <summary>
    /// Spor salonu antrenör / eğitmen sınıfı.
    /// </summary>
    public class Antrenor : Kisi
    {
        private decimal _tabanMaas;
        private decimal _saatlikPtUcreti;

        public string UzmanlikAlani { get; set; } = "Fitness & Kondisyon";
        public string SertifikaNo { get; set; } = string.Empty;
        public int DeneyimYili { get; set; }

        public decimal TabanMaas
        {
            get => _tabanMaas;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(TabanMaas), "Taban maaş negatif olamaz.");
                _tabanMaas = value;
            }
        }

        public decimal SaatlikPtUcreti
        {
            get => _saatlikPtUcreti;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(SaatlikPtUcreti), "Saatlik PT ücreti negatif olamaz.");
                _saatlikPtUcreti = value;
            }
        }

        public virtual ICollection<GrupDersi> GrupDersleri { get; set; } = new List<GrupDersi>();
        public virtual ICollection<VucutOlcumu> YaptigiOlcumler { get; set; } = new List<VucutOlcumu>();

        public override string RolBilgisiGetir() => $"Antrenör ({UzmanlikAlani})";

        /// <summary>
        /// Antrenörün taban maaşı ve aylık verdiği PT ders saatine göre kazancını hesaplar.
        /// </summary>
        public virtual decimal AylikKazancHesapla(int aylikPtSaati)
        {
            if (aylikPtSaati < 0) aylikPtSaati = 0;
            return TabanMaas + (aylikPtSaati * SaatlikPtUcreti);
        }

        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();

            if (string.IsNullOrWhiteSpace(UzmanlikAlani))
                hatalar.Add("Antrenör uzmanlık alanı boş olamaz.");

            if (DeneyimYili < 0 || DeneyimYili > 60)
                hatalar.Add("Deneyim yılı 0 ile 60 arasında olmalıdır.");

            return hatalar;
        }
    }
}
