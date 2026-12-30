using System;
using System.Collections.Generic;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    // Üyelerden tahsil edilen ödemeleri ve makbuz bilgilerini temsil eden sınıftır.
    public class Odeme : BaseEntity
    {
        // Ödeme tutarını kapsüllemek için kullanılan gizli alandır.
        private decimal _tutar;

        // Makbuz numarası ile ödemenin bağlı olduğu üye, üyelik ve personel kimliklerini tutar.
        public string MakbuzNo { get; set; } = string.Empty;
        public int UyeId { get; set; }
        public int? UyelikId { get; set; }
        public int? PersonelId { get; set; }

        // Ödeme tutarını saklar ve sıfır ya da negatif değer girilmesini engeller.
        public decimal Tutar
        {
            get => _tutar;
            set
            {
                // Ödeme tutarı sıfırdan küçük veya eşitse hata fırlatır.
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(Tutar), "Ödeme tutarı 0'dan büyük olmalıdır.");
                _tutar = value;
            }
        }

        // Ödeme yöntemini, ödeme tarihini ve açıklama bilgisini tutar.
        public OdemeYontemi OdemeYontemi { get; set; } = OdemeYontemi.KrediKarti;
        public DateTime OdemeTarihi { get; set; } = DateTime.Now;
        public string Aciklama { get; set; } = string.Empty;

        // Ödemenin ilişkili olduğu üye, üyelik ve tahsilatı yapan personel nesnelerini tutar.
        public virtual Uye Uye { get; set; }
        public virtual Uyelik Uyelik { get; set; }
        public virtual Personel Personel { get; set; }

        // Ödeme kaydında üye seçimi ve tutar kurallarını doğrular.
        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();
            // Ödeme için geçerli bir üye seçilip seçilmediğini kontrol eder.
            if (UyeId <= 0) hatalar.Add("Ödeme için üye seçilmelidir.");
            // Ödeme tutarının sıfırdan büyük olup olmadığını kontrol eder.
            if (Tutar <= 0) hatalar.Add("Ödeme tutarı 0'dan büyük olmalıdır.");
            return hatalar;
        }
    }

    // Üyelerin spor salonuna turnikeden giriş ve çıkış hareketlerini tutan sınıftır.
    public class GirisCikisKaydi : BaseEntity
    {
        // Üyenin salona giriş zamanını, çıkış zamanını ve turnike notunu saklar.
        public int UyeId { get; set; }
        public DateTime GirisZamani { get; set; } = DateTime.Now;
        public DateTime? CikisZamani { get; set; }
        public string TurnikeNotu { get; set; } = string.Empty;

        // Giriş çıkış kaydının ait olduğu üye nesnesine erişim sağlar.
        public virtual Uye Uye { get; set; }

        // Üyenin salonda geçirdiği toplam süreyi dakika cinsinden hesaplar.
        public int IcerideKalmaDakika
        {
            get
            {
                // Çıkış yapılmadıysa şu anki zamanı baz alarak içeride kalınan dakikayı hesaplar.
                var bitis = CikisZamani ?? DateTime.Now;
                return Math.Max(0, (int)(bitis - GirisZamani).TotalMinutes);
            }
        }
    }
}
