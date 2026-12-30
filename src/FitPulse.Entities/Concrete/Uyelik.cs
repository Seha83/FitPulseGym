using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    // Bir üyenin satın aldığı üyelik aboneliğini ve durum geçiş kurallarını yöneten sınıftır.
    public class Uyelik : BaseEntity
    {
        // Üyeliğin bağlı olduğu üye ve paket kimliklerini tutar.
        public int UyeId { get; set; }
        public int PaketId { get; set; }

        // Üyeliğin tarih aralığını, tutarını, indirimini, durumunu, dondurma haklarını ve notlarını saklar.
        public DateTime BaslangicTarihi { get; set; } = DateTime.Today;
        public DateTime BitisTarihi { get; set; } = DateTime.Today.AddDays(30);
        public decimal NetTutar { get; set; }
        public decimal UygulananIndirimOrani { get; set; }
        public UyelikDurumu Durum { get; set; } = UyelikDurumu.Aktif;
        public int KullanilanDondurmaGunu { get; set; }
        public int MaxDondurmaGunu { get; set; } = 15;
        public string Notlar { get; set; } = string.Empty;

        // Üyeliğin ilişkili olduğu üye, paket, dondurma geçmişi ve ödeme kayıtlarına erişim sağlar.
        public virtual Uye Uye { get; set; }
        public virtual UyelikPaketi Paket { get; set; }
        public virtual ICollection<UyelikDondurma> Dondurmalar { get; set; } = new List<UyelikDondurma>();
        public virtual ICollection<Odeme> Odemeler { get; set; } = new List<Odeme>();

        // Bitiş tarihine göre üyeliğin kaç gün daha aktif kalacağını hesaplar.
        [NotMapped]
        public int KalanGun => Math.Max(0, (BitisTarihi.Date - DateTime.Today).Days);

        // Toplam dondurma hakkından kullanılan günleri çıkararak kalan dondurma hakkını hesaplar.
        [NotMapped]
        public int KalanDondurmaHakki => Math.Max(0, MaxDondurmaGunu - KullanilanDondurmaGunu);

        // Aktif bir üyeliği belirtilen gün kadar dondurur ve bitiş tarihini dondurulan gün kadar ileri uzatır.
        public void Dondur(int gunSayisi, string neden)
        {
            // Yalnızca aktif durumdaki üyeliklerin dondurulabilmesini garanti eder.
            if (Durum != UyelikDurumu.Aktif)
                throw new InvalidOperationException("Yalnızca aktif durumdaki üyelikler dondurulabilir.");

            // Dondurma süresinin en az 1 gün olmasını kontrol eder.
            if (gunSayisi <= 0)
                throw new ArgumentOutOfRangeException(nameof(gunSayisi), "Dondurma süresi en az 1 gün olmalıdır.");

            // İstenen sürenin kalan dondurma hakkını aşmamasını denetler.
            if (KullanilanDondurmaGunu + gunSayisi > MaxDondurmaGunu)
                throw new InvalidOperationException(
                    $"Kalan dondurma hakkı ({KalanDondurmaHakki} gün) aşıldı.");

            // Üyelik durumunu dondurulmuş yapar ve bitiş tarihini dondurulan gün kadar uzatır.
            Durum = UyelikDurumu.Dondurulmus;
            KullanilanDondurmaGunu += gunSayisi;
            BitisTarihi = BitisTarihi.AddDays(gunSayisi);
            GuncellemeTarihi = DateTime.Now;

            // Yapılan dondurma işlemini tarih ve neden bilgisiyle geçmiş listesine ekler.
            Dondurmalar.Add(new UyelikDondurma
            {
                UyelikId = Id,
                BaslangicTarihi = DateTime.Today,
                BitisTarihi = DateTime.Today.AddDays(gunSayisi),
                GunSayisi = gunSayisi,
                Neden = string.IsNullOrWhiteSpace(neden) ? "Üye talebi" : neden.Trim()
            });
        }

        // Dondurulmuş bir üyeliği tekrar aktif hale getirir veya süresi dolduysa durumunu günceller.
        public void Aktiflestir()
        {
            // Yalnızca dondurulmuş durumdaki üyeliklerin aktifleştirilebilmesini kontrol eder.
            if (Durum != UyelikDurumu.Dondurulmus)
                throw new InvalidOperationException("Yalnızca dondurulmuş üyelikler aktifleştirilebilir.");

            // Bitiş tarihi geçmediyse üyeliği aktif, geçtiyse süresi dolmuş olarak ayarlar.
            Durum = BitisTarihi.Date >= DateTime.Today ? UyelikDurumu.Aktif : UyelikDurumu.SuresiDolmus;
            GuncellemeTarihi = DateTime.Now;
        }

        // Mevcut üyeliğin süresini ek gün kadar uzatır ve toplam tutarı günceller.
        public void Yenile(int ekGun, decimal ekTutar)
        {
            // Yenileme için eklenen gün sayısının sıfırdan büyük olmasını kontrol eder.
            if (ekGun <= 0)
                throw new ArgumentOutOfRangeException(nameof(ekGun), "Yenileme günü 0'dan büyük olmalıdır.");

            // Bitiş tarihini uygun başlangıç tarihinden itibaren uzatıp üyeliği aktif duruma getirir.
            var bazTarih = BitisTarihi.Date > DateTime.Today ? BitisTarihi.Date : DateTime.Today;
            BitisTarihi = bazTarih.AddDays(ekGun);
            NetTutar += ekTutar;
            Durum = UyelikDurumu.Aktif;
            GuncellemeTarihi = DateTime.Now;
        }

        // Üyeliği iptal durumuna alır ve varsa iptal nedenini notlara ekler.
        public void IptalEt(string neden)
        {
            Durum = UyelikDurumu.IptalEdildi;
            // İptal nedeni girilmişse mevcut notların sonuna ekler.
            if (!string.IsNullOrWhiteSpace(neden))
                Notlar = string.IsNullOrWhiteSpace(Notlar) ? $"İptal: {neden}" : $"{Notlar} | İptal: {neden}";
            GuncellemeTarihi = DateTime.Now;
        }

        // Bitiş tarihi geçmiş aktif üyeliklerin durumunu otomatik olarak süresi dolmuş yapar.
        public void DurumGuncelle()
        {
            // Üyelik aktifse ve bitiş tarihi bugünden önceyse durumu süresi dolmuş olarak değiştirir.
            if (Durum == UyelikDurumu.Aktif && BitisTarihi.Date < DateTime.Today)
            {
                Durum = UyelikDurumu.SuresiDolmus;
                GuncellemeTarihi = DateTime.Now;
            }
        }
    }

    // Bir üyeliğe ait geçmiş dondurma işlemlerini saklayan sınıftır.
    public class UyelikDondurma : BaseEntity
    {
        // Dondurma işleminin hangi üyeliğe ait olduğunu, tarih aralığını, gün sayısını ve nedenini tutar.
        public int UyelikId { get; set; }
        public DateTime BaslangicTarihi { get; set; }
        public DateTime BitisTarihi { get; set; }
        public int GunSayisi { get; set; }
        public string Neden { get; set; } = string.Empty;

        // Dondurma kaydının bağlı olduğu üyelik nesnesine erişim sağlar.
        public virtual Uyelik Uyelik { get; set; }
    }
}
