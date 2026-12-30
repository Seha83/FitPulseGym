using System;
using System.Collections.Generic;
using FitPulse.Entities.Abstract;

namespace FitPulse.Entities.Concrete
{
    // Kişi sınıfından türeyen ve spor salonu antrenörlerini temsil eden sınıftır.
    public class Antrenor : Kisi
    {
        // Maaş ve saatlik ders ücreti değerlerini kapsülleyen gizli alanlardır.
        private decimal _tabanMaas;
        private decimal _saatlikPtUcreti;

        // Antrenörün uzmanlık alanını, sertifika numarasını ve deneyim yılını tutar.
        public string UzmanlikAlani { get; set; } = "Fitness & Kondisyon";
        public string SertifikaNo { get; set; } = string.Empty;
        public int DeneyimYili { get; set; }

        // Antrenörün sabit aylık taban maaşını tutar ve negatif değer girilmesini engeller.
        public decimal TabanMaas
        {
            get => _tabanMaas;
            set
            {
                // Taban maaş sıfırdan küçükse hata fırlatır.
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(TabanMaas), "Taban maaş negatif olamaz.");
                _tabanMaas = value;
            }
        }

        // Antrenörün özel ders başına alacağı saatlik ücreti tutar ve negatif değer girilmesini engeller.
        public decimal SaatlikPtUcreti
        {
            get => _saatlikPtUcreti;
            set
            {
                // Saatlik özel ders ücreti sıfırdan küçükse hata fırlatır.
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(SaatlikPtUcreti), "Saatlik PT ücreti negatif olamaz.");
                _saatlikPtUcreti = value;
            }
        }

        // Antrenörün verdiği grup dersleri ve yaptığı vücut ölçümlerinin ilişkisel listeleridir.
        public virtual ICollection<GrupDersi> GrupDersleri { get; set; } = new List<GrupDersi>();
        public virtual ICollection<VucutOlcumu> YaptigiOlcumler { get; set; } = new List<VucutOlcumu>();

        // Antrenörün sistemdeki rolünü uzmanlık alanıyla birlikte döndürür.
        public override string RolBilgisiGetir() => $"Antrenör ({UzmanlikAlani})";

        // Antrenörün taban maaşına aylık özel ders kazancını ekleyerek toplam aylık gelirini hesaplar.
        public virtual decimal AylikKazancHesapla(int aylikPtSaati)
        {
            // Ders saati negatif gönderildiyse hesaplama hatası olmaması için sıfıra eşitler.
            if (aylikPtSaati < 0) aylikPtSaati = 0;
            return TabanMaas + (aylikPtSaati * SaatlikPtUcreti);
        }

        // Antrenöre ait temel kişi bilgilerini, uzmanlık alanını ve deneyim yılını doğrular.
        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();

            // Uzmanlık alanının boş bırakılmamasını kontrol eder.
            if (string.IsNullOrWhiteSpace(UzmanlikAlani))
                hatalar.Add("Antrenör uzmanlık alanı boş olamaz.");

            // Deneyim yılının 0 ile 60 arasında geçerli bir sayı olduğunu kontrol eder.
            if (DeneyimYili < 0 || DeneyimYili > 60)
                hatalar.Add("Deneyim yılı 0 ile 60 arasında olmalıdır.");

            return hatalar;
        }
    }
}
