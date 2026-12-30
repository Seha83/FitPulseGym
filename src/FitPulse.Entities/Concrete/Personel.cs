using System.Collections.Generic;
using FitPulse.Entities.Abstract;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Concrete
{
    // OOP - Kalıtım: Kisi sınıfından türeyen, programa giriş yapan yönetici ve personel hesaplarını tuttuğumuz sınıf.
    public class Personel : Kisi
    {
        public string KullaniciAdi { get; set; } = string.Empty;
        public string SifreHash { get; set; } = string.Empty;
        public string SifreSalt { get; set; } = string.Empty;
        public KullaniciRolu Rol { get; set; } = KullaniciRolu.Resepsiyon;
        public string GorevTanimi { get; set; } = string.Empty;

        public virtual ICollection<Odeme> TahsilEdilenOdemeler { get; set; } = new List<Odeme>();

        // OOP - Çok Biçimlilik: Personelin yetki rolünü ekranda gösterilecek Türkçe metne çevirdiğimiz metot.
        public override string RolBilgisiGetir()
        {
            switch (Rol)
            {
                case KullaniciRolu.Yonetici: return "Sistem Yöneticisi";
                case KullaniciRolu.Antrenor: return "Antrenör Hesabı";
                default: return "Resepsiyon Personeli";
            }
        }

        // Personel kaydında kullanıcı adının geçerliliğini kontrol ettiğimiz metot.
        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();
            if (string.IsNullOrWhiteSpace(KullaniciAdi) || KullaniciAdi.Length < 3)
                hatalar.Add("Kullanıcı adı en az 3 karakter olmalıdır.");
            return hatalar;
        }
    }
}
