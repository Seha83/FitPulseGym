using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    /// <summary>
    /// Grup dersi veya PT randevu oturumu.
    /// </summary>
    public class GrupDersi : BaseEntity
    {
        public int AntrenorId { get; set; }
        public string DersAdi { get; set; } = string.Empty;
        public string SalonAdi { get; set; } = "Stüdyo A";
        public DateTime BaslangicZamani { get; set; } = DateTime.Today.AddHours(18);
        public DateTime BitisZamani { get; set; } = DateTime.Today.AddHours(19);
        public int Kontenjan { get; set; } = 15;
        public string Aciklama { get; set; } = string.Empty;

        public virtual Antrenor Antrenor { get; set; }
        public virtual ICollection<DersKaydi> Kayitlar { get; set; } = new List<DersKaydi>();

        [NotMapped]
        public int KayitliUyeSayisi => Kayitlar?.Count ?? 0;

        [NotMapped]
        public int BosKontenjan => Math.Max(0, Kontenjan - KayitliUyeSayisi);

        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();
            if (string.IsNullOrWhiteSpace(DersAdi)) hatalar.Add("Ders adı boş olamaz.");
            if (AntrenorId <= 0) hatalar.Add("Ders için antrenör seçilmelidir.");
            if (BitisZamani <= BaslangicZamani) hatalar.Add("Bitiş zamanı başlangıç zamanından sonra olmalıdır.");
            if (Kontenjan <= 0 || Kontenjan > 200) hatalar.Add("Kontenjan 1 - 200 arasında olmalıdır.");
            return hatalar;
        }
    }

    /// <summary>
    /// Üye ile GrupDersi arasındaki Çoka-Çok (M-N) katılım tablosu.
    /// </summary>
    public class DersKaydi : BaseEntity
    {
        public int GrupDersiId { get; set; }
        public int UyeId { get; set; }
        public DateTime KayitTarihi { get; set; } = DateTime.Now;
        public bool KatildiMi { get; set; }

        public virtual GrupDersi GrupDersi { get; set; }
        public virtual Uye Uye { get; set; }
    }

    /// <summary>
    /// Yapay zeka tarafından üretilen antrenman, beslenme ve analiz geçmişi.
    /// </summary>
    public class AiProgramKaydi : BaseEntity
    {
        public int? UyeId { get; set; }
        public string SaglayiciAdi { get; set; } = string.Empty;
        public AiProgramTipi ProgramTipi { get; set; } = AiProgramTipi.AntrenmanProgrami;
        public string Baslik { get; set; } = string.Empty;
        public string PromptOzeti { get; set; } = string.Empty;
        public string UretilenIcerik { get; set; } = string.Empty;

        public virtual Uye Uye { get; set; }
    }
}
