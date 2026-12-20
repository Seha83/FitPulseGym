using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text.RegularExpressions;
using FitPulse.Entities.Enums;

namespace FitPulse.Entities.Abstract
{
    /// <summary>
    /// Üye, Antrenör ve Personel sınıflarının ortak özelliklerini kapsülleyen soyut kişi sınıfı.
    /// </summary>
    public abstract class Kisi : BaseEntity
    {
        private string _ad = string.Empty;
        private string _soyad = string.Empty;
        private string _tcKimlikNo = string.Empty;
        private string _telefon = string.Empty;
        private string _eposta = string.Empty;

        public string Ad
        {
            get => _ad;
            set => _ad = (value ?? string.Empty).Trim();
        }

        public string Soyad
        {
            get => _soyad;
            set => _soyad = (value ?? string.Empty).Trim();
        }

        public string TcKimlikNo
        {
            get => _tcKimlikNo;
            set => _tcKimlikNo = (value ?? string.Empty).Trim();
        }

        public string Telefon
        {
            get => _telefon;
            set => _telefon = (value ?? string.Empty).Trim();
        }

        public string Eposta
        {
            get => _eposta;
            set => _eposta = (value ?? string.Empty).Trim();
        }

        public DateTime DogumTarihi { get; set; } = new DateTime(1998, 1, 1);

        public Cinsiyet Cinsiyet { get; set; } = Cinsiyet.Belirtilmemis;

        [NotMapped]
        public string AdSoyad => $"{Ad} {Soyad}".Trim();

        [NotMapped]
        public int Yas
        {
            get
            {
                var bugun = DateTime.Today;
                int yas = bugun.Year - DogumTarihi.Year;
                if (DogumTarihi.Date > bugun.AddYears(-yas)) yas--;
                return Math.Max(0, yas);
            }
        }

        /// <summary>
        /// Her alt sınıf kendi sistem rolünü çok biçimli (polymorphic) olarak döndürür.
        /// </summary>
        public abstract string RolBilgisiGetir();

        /// <summary>
        /// Kişiye ait özet metin üretir; alt sınıflar tarafından ezilebilir (override).
        /// </summary>
        public virtual string OzetBilgiGetir()
        {
            return $"{AdSoyad} ({RolBilgisiGetir()}) — Tel: {Telefon}";
        }

        public override List<string> Dogrula()
        {
            var hatalar = base.Dogrula();

            if (string.IsNullOrWhiteSpace(Ad) || Ad.Length < 2)
                hatalar.Add("Ad en az 2 karakter olmalıdır.");

            if (string.IsNullOrWhiteSpace(Soyad) || Soyad.Length < 2)
                hatalar.Add("Soyad en az 2 karakter olmalıdır.");

            if (!string.IsNullOrWhiteSpace(TcKimlikNo))
            {
                if (TcKimlikNo.Length != 11 || !TcKimlikNo.All(char.IsDigit) || TcKimlikNo[0] == '0')
                    hatalar.Add("TC Kimlik No 11 haneli olmalı ve 0 ile başlamamalıdır.");
            }

            if (!string.IsNullOrWhiteSpace(Eposta) &&
                !Regex.IsMatch(Eposta, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                hatalar.Add("Geçerli bir e-posta adresi giriniz.");
            }

            if (DogumTarihi > DateTime.Today.AddYears(-12) || DogumTarihi < DateTime.Today.AddYears(-100))
                hatalar.Add("Doğum tarihi geçerli bir yaş aralığında olmalıdır (12 - 100 yaş).");

            return hatalar;
        }
    }
}
