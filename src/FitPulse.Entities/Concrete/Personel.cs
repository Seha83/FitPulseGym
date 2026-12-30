using System.Collections.Generic;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    // Kişi sınıfından türeyen ve sisteme giriş yapabilen personel hesaplarını temsil eden sınıftır.
    public class Personel : Kisi
    {
        // Personelin giriş bilgilerini, şifre özetini, rolünü ve görev tanımını tutar.
        public string KullaniciAdi { get; set; } = string.Empty;
        public string SifreHash { get; set; } = string.Empty;
        public string SifreSalt { get; set; } = string.Empty;
        public KullaniciRolu Rol { get; set; } = KullaniciRolu.Resepsiyon;
        public string GorevTanimi { get; set; } = string.Empty;

        // Personelin tahsil ettiği ödemelerin ilişkisel listesini tutar.
        public virtual ICollection<Odeme> TahsilEdilenOdemeler { get; set; } = new List<Odeme>();

        // Personelin rol değerine göre ekranda gösterilecek Türkçe rol adını döndürür.
        public override string RolBilgisiGetir()
        {
            // Personelin yetki rolünü kontrol ederek uygun rol açıklamasını seçer.
            switch (Rol)
            {
                case KullaniciRolu.Yonetici: return "Sistem Yöneticisi";
                case KullaniciRolu.Antrenor: return "Antrenör Hesabı";
                default: return "Resepsiyon Personeli";
            }
        }

        // Personelin temel kişi bilgilerini ve kullanıcı adı kuralını doğrular.
        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();
            // Kullanıcı adının boş olmamasını ve en az 3 karakter içermesini kontrol eder.
            if (string.IsNullOrWhiteSpace(KullaniciAdi) || KullaniciAdi.Length < 3)
                hatalar.Add("Kullanıcı adı en az 3 karakter olmalıdır.");
            return hatalar;
        }
    }
}
