using System;
using System.Collections.Generic;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    // OOP - Kapsülleme: Üyelerden alınan ödemeleri tuttuğumuz ve 0'dan küçük tutar girilmesini engellediğimiz sınıf.
    public class Odeme : BaseEntity
    {
        private decimal _tutar;

        public string MakbuzNo { get; set; } = string.Empty;
        public int UyeId { get; set; }
        public int? UyelikId { get; set; }
        public int? PersonelId { get; set; }

        public decimal Tutar
        {
            get => _tutar;
            set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(Tutar), "Ödeme tutarı 0'dan büyük olmalıdır.");
                _tutar = value;
            }
        }

        public OdemeYontemi OdemeYontemi { get; set; } = OdemeYontemi.KrediKarti;
        public DateTime OdemeTarihi { get; set; } = DateTime.Now;
        public string Aciklama { get; set; } = string.Empty;

        public virtual Uye Uye { get; set; }
        public virtual Uyelik Uyelik { get; set; }
        public virtual Personel Personel { get; set; }

        // Ödeme kaydında üye seçimi ve tutar geçerliliğini kontrol ettiğimiz metot.
        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();
            if (UyeId <= 0) hatalar.Add("Ödeme için üye seçilmelidir.");
            if (Tutar <= 0) hatalar.Add("Ödeme tutarı 0'dan büyük olmalıdır.");
            return hatalar;
        }
    }

    // Üyelerin turnike giriş-çıkış saatlerini ve salonda kaldıkları süreyi takip ettiğimiz sınıf.
    public class GirisCikisKaydi : BaseEntity
    {
        public int UyeId { get; set; }
        public DateTime GirisZamani { get; set; } = DateTime.Now;
        public DateTime? CikisZamani { get; set; }
        public string TurnikeNotu { get; set; } = string.Empty;

        public virtual Uye Uye { get; set; }

        public int IcerideKalmaDakika
        {
            get
            {
                var bitis = CikisZamani ?? DateTime.Now;
                return Math.Max(0, (int)(bitis - GirisZamani).TotalMinutes);
            }
        }
    }
}
