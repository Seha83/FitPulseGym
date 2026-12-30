using System;
using System.Collections.Generic;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    // Spor salonunda satılan üyelik paketlerinin tanımını ve fiyat kurallarını tutan sınıftır.
    public class UyelikPaketi : BaseEntity
    {
        // Paket fiyatı ve süresini kapsüllemek için kullanılan gizli alanlardır.
        private decimal _tabanFiyat;
        private int _sureGun;

        // Paketin adını ve fiyatlandırma kategorisini tutar.
        public string PaketAdi { get; set; } = string.Empty;
        public PaketKategorisi Kategori { get; set; } = PaketKategorisi.Standart;

        // Paketin geçerlilik süresini gün olarak tutar ve sıfır veya negatif değer girilmesini engeller.
        public int SureGun
        {
            get => _sureGun;
            set
            {
                // Paket süresi sıfırdan küçük veya eşitse hata fırlatır.
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(SureGun), "Paket süresi 0'dan büyük olmalıdır.");
                _sureGun = value;
            }
        }

        // Paketin indirimsiz taban fiyatını tutar ve negatif fiyat girilmesini engeller.
        public decimal TabanFiyat
        {
            get => _tabanFiyat;
            set
            {
                // Taban fiyat negatifse hata fırlatır.
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(TabanFiyat), "Paket fiyatı negatif olamaz.");
                _tabanFiyat = value;
            }
        }

        // Paketin dondurma hakkını, özel ders sayısını ve açıklamasını tutar.
        public int MaxDondurmaGunu { get; set; } = 15;
        public int PtSeansHakki { get; set; }
        public string Aciklama { get; set; } = string.Empty;

        // Bu paketi kullanan tüm üyelik kayıtlarının ilişkisel listesini tutar.
        public virtual ICollection<Uyelik> Uyelikler { get; set; } = new List<Uyelik>();

        // Paket adı, süresi ve taban fiyatının geçerli olup olmadığını doğrular.
        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();
            // Paket adının boş bırakılmamasını kontrol eder.
            if (string.IsNullOrWhiteSpace(PaketAdi))
                hatalar.Add("Paket adı boş olamaz.");
            // Paket süresinin en az 1 gün olmasını kontrol eder.
            if (SureGun <= 0)
                hatalar.Add("Paket süresi en az 1 gün olmalıdır.");
            // Paketin taban fiyatının sıfırdan büyük olmasını kontrol eder.
            if (TabanFiyat <= 0)
                hatalar.Add("Taban fiyat 0'dan büyük olmalıdır.");
            return hatalar;
        }
    }
}
