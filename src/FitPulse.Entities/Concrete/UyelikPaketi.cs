using System;
using System.Collections.Generic;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    /// <summary>
    /// Üyelik paketi tanımı (ör. Standart Aylık, VIP 6 Aylık, Öğrenci 3 Aylık).
    /// </summary>
    public class UyelikPaketi : BaseEntity
    {
        private decimal _tabanFiyat;
        private int _sureGun;

        public string PaketAdi { get; set; } = string.Empty;
        public PaketKategorisi Kategori { get; set; } = PaketKategorisi.Standart;

        public int SureGun
        {
            get => _sureGun;
            set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(SureGun), "Paket süresi 0'dan büyük olmalıdır.");
                _sureGun = value;
            }
        }

        public decimal TabanFiyat
        {
            get => _tabanFiyat;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(TabanFiyat), "Paket fiyatı negatif olamaz.");
                _tabanFiyat = value;
            }
        }

        public int MaxDondurmaGunu { get; set; } = 15;
        public int PtSeansHakki { get; set; }
        public string Aciklama { get; set; } = string.Empty;

        public virtual ICollection<Uyelik> Uyelikler { get; set; } = new List<Uyelik>();

        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();
            if (string.IsNullOrWhiteSpace(PaketAdi))
                hatalar.Add("Paket adı boş olamaz.");
            if (SureGun <= 0)
                hatalar.Add("Paket süresi en az 1 gün olmalıdır.");
            if (TabanFiyat <= 0)
                hatalar.Add("Taban fiyat 0'dan büyük olmalıdır.");
            return hatalar;
        }
    }
}
