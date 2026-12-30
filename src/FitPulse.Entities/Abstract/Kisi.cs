using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text.RegularExpressions;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Abstract
{
    // Üye, antrenör ve personel sınıflarının ortak kişi bilgilerini tutan soyut temel sınıftır.
    public abstract class Kisi : BaseEntity
    {
        // Kapsülleme için kişi bilgilerini saklayan gizli alanlardır.
        private string _ad = string.Empty;
        private string _soyad = string.Empty;
        private string _tcKimlikNo = string.Empty;
        private string _telefon = string.Empty;
        private string _eposta = string.Empty;

        // Kişinin adını alır ve kaydederken başındaki ve sonundaki boşlukları temizler.
        public string Ad
        {
            get => _ad;
            set => _ad = (value ?? string.Empty).Trim();
        }

        // Kişinin soyadını alır ve kaydederken başındaki ve sonundaki boşlukları temizler.
        public string Soyad
        {
            get => _soyad;
            set => _soyad = (value ?? string.Empty).Trim();
        }

        // Kişinin TC kimlik numarasını saklar ve gereksiz boşlukları temizler.
        public string TcKimlikNo
        {
            get => _tcKimlikNo;
            set => _tcKimlikNo = (value ?? string.Empty).Trim();
        }

        // Kişinin telefon numarasını saklar ve gereksiz boşlukları temizler.
        public string Telefon
        {
            get => _telefon;
            set => _telefon = (value ?? string.Empty).Trim();
        }

        // Kişinin e-posta adresini saklar ve gereksiz boşlukları temizler.
        public string Eposta
        {
            get => _eposta;
            set => _eposta = (value ?? string.Empty).Trim();
        }

        // Kişinin doğum tarihini ve cinsiyet bilgisini tutar.
        public DateTime DogumTarihi { get; set; } = new DateTime(1998, 1, 1);

        public Cinsiyet Cinsiyet { get; set; } = Cinsiyet.Belirtilmemis;

        // Veritabanına kaydedilmeden ad ve soyadı birleştirerek tam adı döndürür.
        [NotMapped]
        public string AdSoyad => $"{Ad} {Soyad}".Trim();

        // Doğum tarihine göre kişinin güncel yaşını hesaplar.
        [NotMapped]
        public int Yas
        {
            get
            {
                var bugun = DateTime.Today;
                int yas = bugun.Year - DogumTarihi.Year;
                // Kişinin bu yılki doğum günü henüz gelmediyse yaşından bir düşer.
                if (DogumTarihi.Date > bugun.AddYears(-yas)) yas--;
                return Math.Max(0, yas);
            }
        }

        // Alt sınıfların kendi rol bilgisini çok biçimli olarak döndürmesini zorunlu kılar.
        public abstract string RolBilgisiGetir();

        // Kişinin ad soyad, rol ve telefon bilgisinden oluşan özet metni döndürür.
        public virtual string OzetBilgiGetir()
        {
            return $"{AdSoyad} ({RolBilgisiGetir()}) — Tel: {Telefon}";
        }

        // Kişinin ad, soyad, TC kimlik, e-posta ve doğum tarihi bilgilerini doğrular.
        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();

            // Adın boş olmamasını ve en az 2 karakter içermesini kontrol eder.
            if (string.IsNullOrWhiteSpace(Ad) || Ad.Length < 2)
                hatalar.Add("Ad en az 2 karakter olmalıdır.");

            // Soyadın boş olmamasını ve en az 2 karakter içermesini kontrol eder.
            if (string.IsNullOrWhiteSpace(Soyad) || Soyad.Length < 2)
                hatalar.Add("Soyad en az 2 karakter olmalıdır.");

            // TC kimlik numarası girilmişse format kurallarına uygunluğunu kontrol eder.
            if (!string.IsNullOrWhiteSpace(TcKimlikNo))
            {
                // TC kimlik numarasının 11 haneli, sadece rakamlardan oluşan ve 0 ile başlamayan bir değer olduğunu doğrular.
                if (TcKimlikNo.Length != 11 || !TcKimlikNo.All(char.IsDigit) || TcKimlikNo[0] == '0')
                    hatalar.Add("TC Kimlik No 11 haneli olmalı ve 0 ile başlamamalıdır.");
            }

            // E-posta adresi girilmişse geçerli bir e-posta formatında olup olmadığını kontrol eder.
            if (!string.IsNullOrWhiteSpace(Eposta) &&
                !Regex.IsMatch(Eposta, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                hatalar.Add("Geçerli bir e-posta adresi giriniz.");
            }

            // Kişinin yaşının 12 ile 100 arasında makul bir aralıkta olduğunu doğrular.
            if (DogumTarihi > DateTime.Today.AddYears(-12) || DogumTarihi < DateTime.Today.AddYears(-100))
                hatalar.Add("Doğum tarihi geçerli bir yaş aralığında olmalıdır (12 - 100 yaş).");

            return hatalar;
        }
    }
}
