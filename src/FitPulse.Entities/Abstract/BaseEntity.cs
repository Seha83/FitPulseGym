using System;
using System.Collections.Generic;

namespace FitPulse.Entities.Abstract
{
    // OOP - Soyutlama: Veritabanındaki her tabloda bulunması gereken ortak alanların sözleşmesi.
    public interface IEntity
    {
        int Id { get; set; }
        DateTime OlusturmaTarihi { get; set; }
        DateTime? GuncellemeTarihi { get; set; }
        bool AktifMi { get; set; }
    }

    // OOP - Soyutlama: Sınıfların kendi verilerini kaydetmeden önce doğrulaması için ortak arayüz.
    public interface IDogrulanabilir
    {
        List<string> Dogrula();
    }

    // OOP - Kalıtım: Tüm veritabanı sınıflarının Id, tarih ve aktiflik alanlarını miras aldığı temel sınıf.
    public abstract class BaseEntity : IEntity, IDogrulanabilir
    {
        public int Id { get; set; }
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
        public DateTime? GuncellemeTarihi { get; set; }
        public bool AktifMi { get; set; } = true;

        // OOP - Çok Biçimlilik: Alt sınıfların kendi doğrulama kurallarını yazmak için ezdiği temel metot.
        public virtual List<string> Dogrula()
        {
            return new List<string>();
        }
    }
}
