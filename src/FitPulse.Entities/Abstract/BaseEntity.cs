using System;
using System.Collections.Generic;

namespace FitPulse.Entities.Abstract
{
    // Tüm veritabanı tablolarındaki ortak alanları tanımlayan temel arayüzdür.
    public interface IEntity
    {
        // Kayıt kimliği, tarih bilgileri ve aktiflik durumunu tutan ortak özelliklerdir.
        int Id { get; set; }
        DateTime OlusturmaTarihi { get; set; }
        DateTime? GuncellemeTarihi { get; set; }
        bool AktifMi { get; set; }
    }

    // Varlıkların kendi doğrulama kurallarını çalıştırabilmesi için kullanılan arayüzdür.
    public interface IDogrulanabilir
    {
        // Nesnedeki hatalı alanları kontrol edip hata mesajları listesi döndürür.
        List<string> Dogrula();
    }

    // Tüm model sınıflarının kalıtım aldığı ortak soyut temel sınıftır.
    public abstract class BaseEntity : IEntity, IDogrulanabilir
    {
        // Her kayıt için benzersiz kimlik, oluşturulma ve güncellenme tarihleri ile aktiflik bilgisini tutar.
        public int Id { get; set; }
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
        public DateTime? GuncellemeTarihi { get; set; }
        public bool AktifMi { get; set; } = true;

        // Varsayılan doğrulama metodudur ve alt sınıflarda ezilerek özel kurallar eklenebilir.
        public virtual List<string> Dogrula()
        {
            return new List<string>();
        }
    }
}
