using System;
using System.Collections.Generic;
using System.Linq;
using FitPulse.Business.Abstract;
using FitPulse.Business.Exceptions;
using FitPulse.Business.Utilities;
using FitPulse.DataAccess.Concrete;
using FitPulse.DataAccess.Context;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FitPulse.Business.Concrete
{
    // Personel giriş doğrulaması ve kullanıcı hesaplarını yönettiğimiz servis.
    public class AuthService : IAuthService
    {
        // Kullanıcı adı ve salted hash parola kontrolüyle sisteme giriş yaptırdığımız metot.
        public IslemSonucu<Personel> GirisYap(string kullaniciAdi, string parola)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrWhiteSpace(parola))
                    return IslemSonucu<Personel>.Hatali("Kullanıcı adı ve parola boş bırakılamaz.");

                using (var db = new GymDbContext())
                {
                    var kAdi = kullaniciAdi.Trim().ToLowerInvariant();
                    var personel = db.Personeller.FirstOrDefault(p => p.KullaniciAdi.ToLower() == kAdi && p.AktifMi);
                    if (personel == null || !PasswordHasher.Dogrula(parola, personel.SifreHash, personel.SifreSalt))
                        return IslemSonucu<Personel>.Hatali("Kullanıcı adı veya parola hatalı.");

                    LogYoneticisi.BilgiYaz(nameof(AuthService), $"Giriş başarılı: {personel.KullaniciAdi} ({personel.Rol})");
                    return IslemSonucu<Personel>.Basarili(personel, $"Hoş geldiniz, {personel.AdSoyad}!");
                }
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AuthService), ex);
                return IslemSonucu<Personel>.Hatali("Giriş işlemi sırasında beklenmeyen hata oluştu: " + ex.Message);
            }
        }

        // Kayıtlı tüm personelleri rol ve ada göre listelediğimiz metot.
        public List<Personel> TumPersonelleriGetir()
        {
            using (var db = new GymDbContext())
            {
                return db.Personeller.OrderBy(p => p.Rol).ThenBy(p => p.Ad).ToList();
            }
        }

        // Yeni personel hesabını parolasını hashleyerek veritabanına eklediğimiz metot.
        public IslemSonucu<Personel> PersonelEkle(Personel personel, string duzParola)
        {
            try
            {
                var hatalar = personel.Dogrula();
                if (string.IsNullOrWhiteSpace(duzParola) || duzParola.Length < 4)
                    hatalar.Add("Parola en az 4 karakter olmalıdır.");
                if (hatalar.Any())
                    throw new DogrulamaException(hatalar);

                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    var repo = uow.Repository<Personel>();
                    if (repo.VarMi(p => p.KullaniciAdi.ToLower() == personel.KullaniciAdi.ToLower()))
                        throw new GymDomainException("Bu kullanıcı adı zaten kayıtlı.");

                    var hash = PasswordHasher.HashOlustur(duzParola);
                    personel.SifreHash = hash.Hash;
                    personel.SifreSalt = hash.Salt;

                    repo.Ekle(personel);
                    uow.Kaydet();
                    return IslemSonucu<Personel>.Basarili(personel, "Personel hesabı oluşturuldu.");
                }
            }
            catch (GymDomainException ex)
            {
                return IslemSonucu<Personel>.Hatali(ex.Message);
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AuthService), ex);
                return IslemSonucu<Personel>.Hatali("Personel eklenemedi: " + ex.Message);
            }
        }

        // Ana admin hesabını koruyarak seçili personeli sildiğimiz metot.
        public IslemSonucu<bool> PersonelSil(int personelId)
        {
            try
            {
                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    var repo = uow.Repository<Personel>();
                    var p = repo.IdIleGetir(personelId);
                    if (p == null)
                        return IslemSonucu<bool>.Hatali("Personel kaydı bulunamadı.");
                    if (p.KullaniciAdi.Equals("admin", StringComparison.OrdinalIgnoreCase))
                        return IslemSonucu<bool>.Hatali("Ana sistem yöneticisi hesabı silinemez.");

                    repo.Sil(p);
                    uow.Kaydet();
                    return IslemSonucu<bool>.Basarili(true, "Personel silindi.");
                }
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AuthService), ex);
                return IslemSonucu<bool>.Hatali("Personel silinemedi: " + ex.Message);
            }
        }
    }

    // Spor salonu üyelerinin kayıt, güncelleme ve silme işlemlerini yönettiğimiz servis.
    public class UyeService : IUyeService
    {
        // Üyeleri paket bilgileriyle birlikte tabloda listelemek için çektiğimiz metot.
        public List<Uye> TumUyeleriGetir(bool sadeceAktifler = false)
        {
            using (var db = new GymDbContext())
            {
                IQueryable<Uye> query = db.Uyeler
                    .Include(u => u.Uyelikler).ThenInclude(uy => uy.Paket)
                    .OrderByDescending(u => u.Id);

                if (sadeceAktifler)
                    query = query.Where(u => u.AktifMi);

                return query.ToList();
            }
        }

        // Üye detay ekranı için üyelik, ödeme, giriş ve ölçüm geçmişini tek seferde çektiğimiz metot.
        public Uye DetayliGetir(int uyeId)
        {
            using (var db = new GymDbContext())
            {
                return db.Uyeler
                    .Include(u => u.Uyelikler).ThenInclude(uy => uy.Paket)
                    .Include(u => u.Uyelikler).ThenInclude(uy => uy.Dondurmalar)
                    .Include(u => u.Odemeler)
                    .Include(u => u.GirisCikisKayitlari)
                    .Include(u => u.VucutOlcumleri).ThenInclude(v => v.Antrenor)
                    .Include(u => u.AiProgramKayitlari)
                    .FirstOrDefault(u => u.Id == uyeId);
            }
        }

        // TC kimlik kontrolü yapıp otomatik üye kodu üreterek yeni üye eklediğimiz metot.
        public IslemSonucu<Uye> Ekle(Uye uye)
        {
            try
            {
                var hatalar = uye.Dogrula();
                if (hatalar.Any())
                    throw new DogrulamaException(hatalar);

                using (var db = new GymDbContext())
                using (var uow = new UnitOfWork(db))
                {
                    var repo = uow.Repository<Uye>();
                    if (repo.VarMi(x => x.TcKimlikNo == uye.TcKimlikNo))
                        throw new GymDomainException("Bu TC Kimlik Numarası ile kayıtlı başka bir üye zaten mevcut.");

                    if (string.IsNullOrWhiteSpace(uye.UyeKodu))
                    {
                        int sonraki = (db.Uyeler.Any() ? db.Uyeler.Max(x => x.Id) : 0) + 1;
                        uye.UyeKodu = $"FP-{DateTime.Today.Year}-{sonraki:D4}";
                    }

                    repo.Ekle(uye);
                    uow.Kaydet();
                    LogYoneticisi.BilgiYaz(nameof(UyeService), $"Yeni üye eklendi: {uye.UyeKodu} - {uye.AdSoyad}");
                    return IslemSonucu<Uye>.Basarili(uye, $"Üye başarıyla kaydedildi ({uye.UyeKodu}).");
                }
            }
            catch (GymDomainException ex)
            {
                return IslemSonucu<Uye>.Hatali(ex.Message);
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyeService), ex);
                return IslemSonucu<Uye>.Hatali("Üye kaydı sırasında hata oluştu: " + ex.Message);
            }
        }

        // Mevcut üyenin profil, sağlık notu ve fotoğraf bilgilerini güncellediğimiz metot.
        public IslemSonucu<Uye> Guncelle(Uye uye)
        {
            try
            {
                var hatalar = uye.Dogrula();
                if (hatalar.Any())
                    throw new DogrulamaException(hatalar);

                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    var repo = uow.Repository<Uye>();
                    var mevcut = repo.IdIleGetir(uye.Id);
                    if (mevcut == null)
                        throw new GymDomainException("Güncellenecek üye bulunamadı.");

                    if (repo.VarMi(x => x.TcKimlikNo == uye.TcKimlikNo && x.Id != uye.Id))
                        throw new GymDomainException("Bu TC Kimlik Numarası başka bir üyeye aittir.");

                    mevcut.Ad = uye.Ad;
                    mevcut.Soyad = uye.Soyad;
                    mevcut.TcKimlikNo = uye.TcKimlikNo;
                    mevcut.Telefon = uye.Telefon;
                    mevcut.Eposta = uye.Eposta;
                    mevcut.DogumTarihi = uye.DogumTarihi;
                    mevcut.Cinsiyet = uye.Cinsiyet;
                    mevcut.KanGrubu = uye.KanGrubu;
                    mevcut.Hedef = uye.Hedef;
                    mevcut.SaglikNotu = uye.SaglikNotu;
                    mevcut.AcilDurumKisisi = uye.AcilDurumKisisi;
                    mevcut.AcilDurumTelefonu = uye.AcilDurumTelefonu;
                    mevcut.Adres = uye.Adres;
                    mevcut.AktifMi = uye.AktifMi;
                    if (uye.Fotograf != null && uye.Fotograf.Length > 0)
                        mevcut.Fotograf = uye.Fotograf;

                    repo.Guncelle(mevcut);
                    uow.Kaydet();
                    return IslemSonucu<Uye>.Basarili(mevcut, "Üye bilgileri güncellendi.");
                }
            }
            catch (GymDomainException ex)
            {
                return IslemSonucu<Uye>.Hatali(ex.Message);
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyeService), ex);
                return IslemSonucu<Uye>.Hatali("Üye güncellenemedi: " + ex.Message);
            }
        }

        // Seçili üyeyi ve ilişkili kayıtlarını veritabanından sildiğimiz metot.
        public IslemSonucu<bool> Sil(int uyeId)
        {
            try
            {
                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    var repo = uow.Repository<Uye>();
                    var mevcut = repo.IdIleGetir(uyeId);
                    if (mevcut == null)
                        return IslemSonucu<bool>.Hatali("Silinecek üye bulunamadı.");

                    repo.Sil(mevcut);
                    uow.Kaydet();
                    LogYoneticisi.BilgiYaz(nameof(UyeService), $"Üye silindi: {mevcut.AdSoyad}");
                    return IslemSonucu<bool>.Basarili(true, "Üye kaydı ve ilişkili geçmişi silindi.");
                }
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyeService), ex);
                return IslemSonucu<bool>.Hatali("Üye silinemedi: " + ex.Message);
            }
        }
    }

    // Salon antrenörlerinin kayıt ve yönetim işlemlerini yaptığımız servis.
    public class AntrenorService : IAntrenorService
    {
        // Antrenörleri verdikleri grup dersleriyle birlikte listelediğimiz metot.
        public List<Antrenor> TumunuGetir()
        {
            using (var db = new GymDbContext())
            {
                return db.Antrenorler
                    .Include(a => a.GrupDersleri)
                    .OrderBy(a => a.Ad)
                    .ToList();
            }
        }

        // Doğrulama kurallarından geçirip yeni antrenör eklediğimiz metot.
        public IslemSonucu<Antrenor> Ekle(Antrenor antrenor)
        {
            try
            {
                var hatalar = antrenor.Dogrula();
                if (hatalar.Any()) throw new DogrulamaException(hatalar);

                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    uow.Repository<Antrenor>().Ekle(antrenor);
                    uow.Kaydet();
                    return IslemSonucu<Antrenor>.Basarili(antrenor, "Antrenör başarıyla eklendi.");
                }
            }
            catch (GymDomainException ex) { return IslemSonucu<Antrenor>.Hatali(ex.Message); }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AntrenorService), ex);
                return IslemSonucu<Antrenor>.Hatali("Antrenör eklenemedi: " + ex.Message);
            }
        }

        // Antrenörün uzmanlık, maaş ve iletişim bilgilerini güncellediğimiz metot.
        public IslemSonucu<Antrenor> Guncelle(Antrenor antrenor)
        {
            try
            {
                var hatalar = antrenor.Dogrula();
                if (hatalar.Any()) throw new DogrulamaException(hatalar);

                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    var repo = uow.Repository<Antrenor>();
                    var mevcut = repo.IdIleGetir(antrenor.Id);
                    if (mevcut == null) return IslemSonucu<Antrenor>.Hatali("Antrenör bulunamadı.");

                    mevcut.Ad = antrenor.Ad;
                    mevcut.Soyad = antrenor.Soyad;
                    mevcut.TcKimlikNo = antrenor.TcKimlikNo;
                    mevcut.Telefon = antrenor.Telefon;
                    mevcut.Eposta = antrenor.Eposta;
                    mevcut.UzmanlikAlani = antrenor.UzmanlikAlani;
                    mevcut.SertifikaNo = antrenor.SertifikaNo;
                    mevcut.DeneyimYili = antrenor.DeneyimYili;
                    mevcut.TabanMaas = antrenor.TabanMaas;
                    mevcut.SaatlikPtUcreti = antrenor.SaatlikPtUcreti;

                    repo.Guncelle(mevcut);
                    uow.Kaydet();
                    return IslemSonucu<Antrenor>.Basarili(mevcut, "Antrenör bilgileri güncellendi.");
                }
            }
            catch (GymDomainException ex) { return IslemSonucu<Antrenor>.Hatali(ex.Message); }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AntrenorService), ex);
                return IslemSonucu<Antrenor>.Hatali("Antrenör güncellenemedi: " + ex.Message);
            }
        }

        // Aktif grup dersi olmayan antrenör kaydını güvenle sildiğimiz metot.
        public IslemSonucu<bool> Sil(int antrenorId)
        {
            try
            {
                using (var db = new GymDbContext())
                {
                    var ant = db.Antrenorler.Include(a => a.GrupDersleri).FirstOrDefault(a => a.Id == antrenorId);
                    if (ant == null) return IslemSonucu<bool>.Hatali("Antrenör bulunamadı.");
                    if (ant.GrupDersleri.Any())
                        return IslemSonucu<bool>.Hatali("Bu antrenöre bağlı grup dersleri bulunduğu için silinemez. Önce dersleri başka antrenöre atayın.");

                    db.Antrenorler.Remove(ant);
                    db.SaveChanges();
                    return IslemSonucu<bool>.Basarili(true, "Antrenör kaydı silindi.");
                }
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AntrenorService), ex);
                return IslemSonucu<bool>.Hatali("Antrenör silinemedi: " + ex.Message);
            }
        }
    }
}
