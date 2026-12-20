using System.Collections.Generic;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    /// <summary>
    /// Spor salonu üyesini temsil eden somut varlık sınıfı.
    /// </summary>
    public class Uye : Kisi
    {
        public string UyeKodu { get; set; } = string.Empty;
        public string KanGrubu { get; set; } = "Belirtilmedi";
        public FitnessHedefi Hedef { get; set; } = FitnessHedefi.FormKoruma;
        public string SaglikNotu { get; set; } = string.Empty;
        public string AcilDurumKisisi { get; set; } = string.Empty;
        public string AcilDurumTelefonu { get; set; } = string.Empty;
        public string Adres { get; set; } = string.Empty;
        public byte[] Fotograf { get; set; }

        // İlişkisel koleksiyonlar (Navigation Properties)
        public virtual ICollection<Uyelik> Uyelikler { get; set; } = new List<Uyelik>();
        public virtual ICollection<Odeme> Odemeler { get; set; } = new List<Odeme>();
        public virtual ICollection<GirisCikisKaydi> GirisCikisKayitlari { get; set; } = new List<GirisCikisKaydi>();
        public virtual ICollection<VucutOlcumu> VucutOlcumleri { get; set; } = new List<VucutOlcumu>();
        public virtual ICollection<DersKaydi> DersKayitlari { get; set; } = new List<DersKaydi>();
        public virtual ICollection<AiProgramKaydi> AiProgramKayitlari { get; set; } = new List<AiProgramKaydi>();

        public override string RolBilgisiGetir() => "Spor Salonu Üyesi";

        public override string OzetBilgiGetir()
        {
            return $"[{UyeKodu}] {AdSoyad} — Hedef: {Hedef} | Tel: {Telefon}";
        }

        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();

            if (string.IsNullOrWhiteSpace(Telefon))
                hatalar.Add("Üye telefon numarası zorunludur.");

            if (string.IsNullOrWhiteSpace(TcKimlikNo))
                hatalar.Add("Üye TC Kimlik No alanı zorunludur.");

            return hatalar;
        }
    }
}
