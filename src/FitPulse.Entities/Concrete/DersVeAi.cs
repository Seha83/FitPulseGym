using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    // Spor salonunda açılan grup derslerini ve kontenjan bilgilerini temsil eden sınıftır.
    public class GrupDersi : BaseEntity
    {
        // Dersin antrenörünü, adını, salonunu, saat aralığını, kontenjanını ve açıklamasını tutar.
        public int AntrenorId { get; set; }
        public string DersAdi { get; set; } = string.Empty;
        public string SalonAdi { get; set; } = "Stüdyo A";
        public DateTime BaslangicZamani { get; set; } = DateTime.Today.AddHours(18);
        public DateTime BitisZamani { get; set; } = DateTime.Today.AddHours(19);
        public int Kontenjan { get; set; } = 15;
        public string Aciklama { get; set; } = string.Empty;

        // Dersi veren antrenör ve derse katılan üye kayıtları ile ilişkileri tutar.
        public virtual Antrenor Antrenor { get; set; }
        public virtual ICollection<DersKaydi> Kayitlar { get; set; } = new List<DersKaydi>();

        // Derse kayıtlı mevcut üye sayısını veritabanına yazmadan hesaplar.
        [NotMapped]
        public int KayitliUyeSayisi => Kayitlar?.Count ?? 0;

        // Toplam kontenjandan kayıtlı üye sayısını çıkararak kalan boş yeri hesaplar.
        [NotMapped]
        public int BosKontenjan => Math.Max(0, Kontenjan - KayitliUyeSayisi);

        // Grup dersinin ad, antrenör, saat aralığı ve kontenjan kurallarını doğrular.
        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();
            // Ders adının boş olup olmadığını kontrol eder.
            if (string.IsNullOrWhiteSpace(DersAdi)) hatalar.Add("Ders adı boş olamaz.");
            // Ders için geçerli bir antrenör seçilip seçilmediğini kontrol eder.
            if (AntrenorId <= 0) hatalar.Add("Ders için antrenör seçilmelidir.");
            // Dersin bitiş saatinin başlangıç saatinden sonra olmasını doğrular.
            if (BitisZamani <= BaslangicZamani) hatalar.Add("Bitiş zamanı başlangıç zamanından sonra olmalıdır.");
            // Ders kontenjanının 1 ile 200 arasında olmasını kontrol eder.
            if (Kontenjan <= 0 || Kontenjan > 200) hatalar.Add("Kontenjan 1 - 200 arasında olmalıdır.");
            return hatalar;
        }
    }

    // Üyeler ile grup dersleri arasındaki çoka-çok katılım ilişkisini tutan sınıftır.
    public class DersKaydi : BaseEntity
    {
        // Hangi üyenin hangi derse ne zaman kaydolduğunu ve derse katılım durumunu saklar.
        public int GrupDersiId { get; set; }
        public int UyeId { get; set; }
        public DateTime KayitTarihi { get; set; } = DateTime.Now;
        public bool KatildiMi { get; set; }

        // Kaydın bağlı olduğu grup dersi ve üye nesnelerine erişim sağlar.
        public virtual GrupDersi GrupDersi { get; set; }
        public virtual Uye Uye { get; set; }
    }

    // Yapay zeka tarafından üretilen antrenman, beslenme ve analiz kayıtlarını tutan sınıftır.
    public class AiProgramKaydi : BaseEntity
    {
        // Üretilen yapay zeka içeriğinin üyesini, sağlayıcısını, türünü, başlığını ve metnini saklar.
        public int? UyeId { get; set; }
        public string SaglayiciAdi { get; set; } = string.Empty;
        public AiProgramTipi ProgramTipi { get; set; } = AiProgramTipi.AntrenmanProgrami;
        public string Baslik { get; set; } = string.Empty;
        public string PromptOzeti { get; set; } = string.Empty;
        public string UretilenIcerik { get; set; } = string.Empty;

        // Programın oluşturulduğu üye nesnesine erişim sağlar.
        public virtual Uye Uye { get; set; }
    }
}
