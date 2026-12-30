using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    // OOP - Kapsülleme: Üyenin abonelik bilgilerini ve dondurma, yenileme, iptal kurallarını yönettiğimiz sınıf.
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

        // OOP - Kapsülleme: Üyeliği dondurduğumuz, dondurma hakkını kontrol edip bitiş tarihini otomatik uzattığımız metot.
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

        // Dondurulmuş üyeliği tekrar aktif hale getirdiğimiz metot.
        public void Aktiflestir()
        {
            if (Durum != UyelikDurumu.Dondurulmus)
                throw new InvalidOperationException("Yalnızca dondurulmuş üyelikler aktifleştirilebilir.");

            Durum = BitisTarihi.Date >= DateTime.Today ? UyelikDurumu.Aktif : UyelikDurumu.SuresiDolmus;
            GuncellemeTarihi = DateTime.Now;
        }

        // Üyeliğin süresini uzattığımız ve toplam tutarını güncellediğimiz yenileme metodu.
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

        // Üyeliği iptal durumuna çekip iptal nedenini notlara eklediğimiz metot.
        public void IptalEt(string neden)
        {
            Durum = UyelikDurumu.IptalEdildi;
            if (!string.IsNullOrWhiteSpace(neden))
                Notlar = string.IsNullOrWhiteSpace(Notlar) ? $"İptal: {neden}" : $"{Notlar} | İptal: {neden}";
            GuncellemeTarihi = DateTime.Now;
        }

        // Bitiş tarihi geçmiş aktif üyelikleri otomatik olarak süresi dolmuş durumuna çektiğimiz kontrol.
        public void DurumGuncelle()
        {
            if (Durum == UyelikDurumu.Aktif && BitisTarihi.Date < DateTime.Today)
            {
                Durum = UyelikDurumu.SuresiDolmus;
                GuncellemeTarihi = DateTime.Now;
            }
        }
    }

    // Üyeliklerin hangi tarihlerde ve neden dondurulduğunu sakladığımız geçmiş tablosu.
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
