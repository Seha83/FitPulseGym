using System.Collections.Generic;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    // Kişi sınıfından türeyen ve spor salonu üyelerini temsil eden somut sınıftır.
    public class Uye : Kisi
    {
        // Üyenin kodu, kan grubu, fitness hedefi, sağlık notu, acil durum bilgisi, adresi ve fotoğrafını tutar.
        public string UyeKodu { get; set; } = string.Empty;
        public string KanGrubu { get; set; } = "Belirtilmedi";
        public FitnessHedefi Hedef { get; set; } = FitnessHedefi.FormKoruma;
        public string SaglikNotu { get; set; } = string.Empty;
        public string AcilDurumKisisi { get; set; } = string.Empty;
        public string AcilDurumTelefonu { get; set; } = string.Empty;
        public string Adres { get; set; } = string.Empty;
        public byte[] Fotograf { get; set; }

        // Üyenin üyelik, ödeme, giriş-çıkış, ölçüm, ders ve yapay zeka kayıtlarıyla olan ilişkisel listeleridir.
        public virtual ICollection<Uyelik> Uyelikler { get; set; } = new List<Uyelik>();
        public virtual ICollection<Odeme> Odemeler { get; set; } = new List<Odeme>();
        public virtual ICollection<GirisCikisKaydi> GirisCikisKayitlari { get; set; } = new List<GirisCikisKaydi>();
        public virtual ICollection<VucutOlcumu> VucutOlcumleri { get; set; } = new List<VucutOlcumu>();
        public virtual ICollection<DersKaydi> DersKayitlari { get; set; } = new List<DersKaydi>();
        public virtual ICollection<AiProgramKaydi> AiProgramKayitlari { get; set; } = new List<AiProgramKaydi>();

        // Üyenin sistemdeki rol bilgisini çok biçimli olarak döndürür.
        public override string RolBilgisiGetir() => "Spor Salonu Üyesi";

        // Üye kodu, ad soyad, fitness hedefi ve telefon bilgisini içeren özel özet metnini döndürür.
        public override string OzetBilgiGetir()
        {
            return $"[{UyeKodu}] {AdSoyad} — Hedef: {Hedef} | Tel: {Telefon}";
        }

        // Üyenin temel kişi bilgilerine ek olarak telefon ve TC kimlik zorunluluğunu doğrular.
        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();

            // Üyenin telefon numarasının girilmiş olup olmadığını kontrol eder.
            if (string.IsNullOrWhiteSpace(Telefon))
                hatalar.Add("Üye telefon numarası zorunludur.");

            // Üyenin TC kimlik numarasının girilmiş olup olmadığını kontrol eder.
            if (string.IsNullOrWhiteSpace(TcKimlikNo))
                hatalar.Add("Üye TC Kimlik No alanı zorunludur.");

            return hatalar;
        }
    }
}
