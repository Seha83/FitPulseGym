using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    /// <summary>
    /// Bir üyenin satın aldığı somut abonelik/üyelik kaydı.
    /// Durum geçişleri (Dondur, Aktifleştir, Yenile, İptal Et) kapsüllenmiş iş kuralları ile yönetilir.
    /// </summary>
    public class Uyelik : BaseEntity
    {
        public int UyeId { get; set; }
        public int PaketId { get; set; }

        public DateTime BaslangicTarihi { get; set; } = DateTime.Today;
        public DateTime BitisTarihi { get; set; } = DateTime.Today.AddDays(30);
        public decimal NetTutar { get; set; }
        public decimal UygulananIndirimOrani { get; set; }
        public UyelikDurumu Durum { get; set; } = UyelikDurumu.Aktif;
        public int KullanilanDondurmaGunu { get; set; }
        public int MaxDondurmaGunu { get; set; } = 15;
        public string Notlar { get; set; } = string.Empty;

        public virtual Uye Uye { get; set; }
        public virtual UyelikPaketi Paket { get; set; }
        public virtual ICollection<UyelikDondurma> Dondurmalar { get; set; } = new List<UyelikDondurma>();
        public virtual ICollection<Odeme> Odemeler { get; set; } = new List<Odeme>();

        [NotMapped]
        public int KalanGun => Math.Max(0, (BitisTarihi.Date - DateTime.Today).Days);

        [NotMapped]
        public int KalanDondurmaHakki => Math.Max(0, MaxDondurmaGunu - KullanilanDondurmaGunu);

        public void Dondur(int gunSayisi, string neden)
        {
            if (Durum != UyelikDurumu.Aktif)
                throw new InvalidOperationException("Yalnızca aktif durumdaki üyelikler dondurulabilir.");

            if (gunSayisi <= 0)
                throw new ArgumentOutOfRangeException(nameof(gunSayisi), "Dondurma süresi en az 1 gün olmalıdır.");

            if (KullanilanDondurmaGunu + gunSayisi > MaxDondurmaGunu)
                throw new InvalidOperationException(
                    $"Kalan dondurma hakkı ({KalanDondurmaHakki} gün) aşıldı.");

            Durum = UyelikDurumu.Dondurulmus;
            KullanilanDondurmaGunu += gunSayisi;
            BitisTarihi = BitisTarihi.AddDays(gunSayisi);
            GuncellemeTarihi = DateTime.Now;

            Dondurmalar.Add(new UyelikDondurma
            {
                UyelikId = Id,
                BaslangicTarihi = DateTime.Today,
                BitisTarihi = DateTime.Today.AddDays(gunSayisi),
                GunSayisi = gunSayisi,
                Neden = string.IsNullOrWhiteSpace(neden) ? "Üye talebi" : neden.Trim()
            });
        }

        public void Aktiflestir()
        {
            if (Durum != UyelikDurumu.Dondurulmus)
                throw new InvalidOperationException("Yalnızca dondurulmuş üyelikler aktifleştirilebilir.");

            Durum = BitisTarihi.Date >= DateTime.Today ? UyelikDurumu.Aktif : UyelikDurumu.SuresiDolmus;
            GuncellemeTarihi = DateTime.Now;
        }

        public void Yenile(int ekGun, decimal ekTutar)
        {
            if (ekGun <= 0)
                throw new ArgumentOutOfRangeException(nameof(ekGun), "Yenileme günü 0'dan büyük olmalıdır.");

            var bazTarih = BitisTarihi.Date > DateTime.Today ? BitisTarihi.Date : DateTime.Today;
            BitisTarihi = bazTarih.AddDays(ekGun);
            NetTutar += ekTutar;
            Durum = UyelikDurumu.Aktif;
            GuncellemeTarihi = DateTime.Now;
        }

        public void IptalEt(string neden)
        {
            Durum = UyelikDurumu.IptalEdildi;
            if (!string.IsNullOrWhiteSpace(neden))
                Notlar = string.IsNullOrWhiteSpace(Notlar) ? $"İptal: {neden}" : $"{Notlar} | İptal: {neden}";
            GuncellemeTarihi = DateTime.Now;
        }

        public void DurumGuncelle()
        {
            if (Durum == UyelikDurumu.Aktif && BitisTarihi.Date < DateTime.Today)
            {
                Durum = UyelikDurumu.SuresiDolmus;
                GuncellemeTarihi = DateTime.Now;
            }
        }
    }

    /// <summary>
    /// Üyelik dondurma geçmişi tablosu.
    /// </summary>
    public class UyelikDondurma : BaseEntity
    {
        public int UyelikId { get; set; }
        public DateTime BaslangicTarihi { get; set; }
        public DateTime BitisTarihi { get; set; }
        public int GunSayisi { get; set; }
        public string Neden { get; set; } = string.Empty;

        public virtual Uyelik Uyelik { get; set; }
    }
}
