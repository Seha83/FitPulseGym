using System;
using System.Collections.Generic;

namespace FitPulse.Entities.Abstract
{
    /// <summary>
    /// Tüm veritabanı varlıklarının uyguladığı temel arayüz.
    /// </summary>
    public interface IEntity
    {
        int Id { get; set; }
        DateTime OlusturmaTarihi { get; set; }
        DateTime? GuncellemeTarihi { get; set; }
        bool AktifMi { get; set; }
    }

    /// <summary>
    /// Kendi alan kurallarını doğrulayabilen varlıklar için arayüz.
    /// </summary>
    public interface IDogrulanabilir
    {
        List<string> Dogrula();
    }

    /// <summary>
    /// Tüm domain sınıflarının türediği soyut temel varlık sınıfı.
    /// </summary>
    public abstract class BaseEntity : IEntity, IDogrulanabilir
    {
        public int Id { get; set; }
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
        public DateTime? GuncellemeTarihi { get; set; }
        public bool AktifMi { get; set; } = true;

        public virtual List<string> Dogrula()
        {
            return new List<string>();
        }
    }
}
