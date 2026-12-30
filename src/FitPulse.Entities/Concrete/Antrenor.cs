using System;
using System.Collections.Generic;
using FitPulse.Entities.Abstract;

namespace FitPulse.Entities.Concrete
{
    // OOP - Kalıtım ve Kapsülleme: Kisi sınıfından türeyen, maaş ve PT ücreti negatif girilemeyen antrenör sınıfı.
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

        // OOP - Çok Biçimlilik: Antrenörün uzmanlık alanıyla birlikte rol bilgisini döndürdüğümüz yer.
        public override string RolBilgisiGetir() => $"Antrenör ({UzmanlikAlani})";

        // Antrenörün taban maaşı ile aylık verdiği PT ders saatlerini toplayıp kazancını hesapladığımız metot.
        public virtual decimal AylikKazancHesapla(int aylikPtSaati)
        {
            if (aylikPtSaati < 0) aylikPtSaati = 0;
            return TabanMaas + (aylikPtSaati * SaatlikPtUcreti);
        }

        // Antrenörün uzmanlık alanı ve deneyim yılı bilgilerini kontrol ettiğimiz doğrulama metodu.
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
