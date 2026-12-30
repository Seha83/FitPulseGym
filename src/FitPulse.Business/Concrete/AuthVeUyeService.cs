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
    // Personel kimlik doğrulama ve personel hesap yönetimini gerçekleştiren servis sınıfıdır.
    public class AuthService : IAuthService
    {
        // Verilen kullanıcı adı ve parolayı doğrulayarak personelin sisteme girişini sağlar.
        public IslemSonucu<Personel> GirisYap(string kullaniciAdi, string parola)
        {
            // Giriş ve veritabanı doğrulama adımlarını hata yakalama bloğu içinde çalıştırır.
            try
            {
                // Kullanıcı adı veya parola boş girilmişse giriş işlemini reddeder.
                if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrWhiteSpace(parola))
                    return IslemSonucu<Personel>.Hatali("Kullanıcı adı ve parola boş bırakılamaz.");

                // Veritabanında aktif personeli arar ve parolasının hash değerini doğrular.
                using (var db = new GymDbContext())
                {
                    var kAdi = kullaniciAdi.Trim().ToLowerInvariant();
                    var personel = db.Personeller.FirstOrDefault(p => p.KullaniciAdi.ToLower() == kAdi && p.AktifMi);
                    // Personel bulunamazsa veya girilen parola eşleşmezse hatalı giriş sonucu döndürür.
                    if (personel == null || !PasswordHasher.Dogrula(parola, personel.SifreHash, personel.SifreSalt))
                        return IslemSonucu<Personel>.Hatali("Kullanıcı adı veya parola hatalı.");

                    LogYoneticisi.BilgiYaz(nameof(AuthService), $"Giriş başarılı: {personel.KullaniciAdi} ({personel.Rol})");
                    return IslemSonucu<Personel>.Basarili(personel, $"Hoş geldiniz, {personel.AdSoyad}!");
                }
            }
            // Beklenmeyen bir sistem hatası oluşursa loglar ve kullanıcıya bilgi verir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AuthService), ex);
                return IslemSonucu<Personel>.Hatali("Giriş işlemi sırasında beklenmeyen hata oluştu: " + ex.Message);
            }
        }

        // Tüm personel kayıtlarını rol ve ad sırasına göre veritabanından getirir.
        public List<Personel> TumPersonelleriGetir()
        {
            // Veritabanı bağlamını açıp personelleri sıralı liste halinde çeker.
            using (var db = new GymDbContext())
            {
                return db.Personeller.OrderBy(p => p.Rol).ThenBy(p => p.Ad).ToList();
            }
        }

        // Yeni personel bilgilerini doğrular, parolasını hashler ve veritabanına kaydeder.
        public IslemSonucu<Personel> PersonelEkle(Personel personel, string duzParola)
        {
            // Doğrulama ve kayıt adımlarını güvenli bir hata yönetim bloğunda yürütür.
            try
            {
                // Personel alanlarını doğrular ve parolanın en az dört karakter olmasını kontrol eder.
                var hatalar = personel.Dogrula();
                if (string.IsNullOrWhiteSpace(duzParola) || duzParola.Length < 4)
                    hatalar.Add("Parola en az 4 karakter olmalıdır.");
                // Herhangi bir doğrulama hatası varsa doğrulama istisnası fırlatır.
                if (hatalar.Any())
                    throw new DogrulamaException(hatalar);

                // UnitOfWork ile kullanıcı adı tekilliğini denetleyip yeni personeli kaydeder.
                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    var repo = uow.Repository<Personel>();
                    // Aynı kullanıcı adına sahip başka bir personel varsa işlemi engeller.
                    if (repo.VarMi(p => p.KullaniciAdi.ToLower() == personel.KullaniciAdi.ToLower()))
                        throw new GymDomainException("Bu kullanıcı adı zaten kayıtlı.");

                    // Düz parolayı tuzlu hash değerine dönüştürüp personel nesnesine atar.
                    var hash = PasswordHasher.HashOlustur(duzParola);
                    personel.SifreHash = hash.Hash;
                    personel.SifreSalt = hash.Salt;

                    repo.Ekle(personel);
                    uow.Kaydet();
                    return IslemSonucu<Personel>.Basarili(personel, "Personel hesabı oluşturuldu.");
                }
            }
            // İş kuralı veya doğrulama hatası oluşursa doğrudan mesajını döndürür.
            catch (GymDomainException ex)
            {
                return IslemSonucu<Personel>.Hatali(ex.Message);
            }
            // Beklenmeyen teknik hataları loglar ve hata mesajıyla sonuç döndürür.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AuthService), ex);
                return IslemSonucu<Personel>.Hatali("Personel eklenemedi: " + ex.Message);
            }
        }

        // Ana admin hesabı hariç seçilen personel kaydını veritabanından siler.
        public IslemSonucu<bool> PersonelSil(int personelId)
        {
            // Personel silme işlemini hata kontrolü altında gerçekleştirir.
            try
            {
                // UnitOfWork ile personeli bulur, admin kontrolü yapar ve kaydı siler.
                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    var repo = uow.Repository<Personel>();
                    var p = repo.IdIleGetir(personelId);
                    // Belirtilen numaralı personel yoksa hata mesajı döndürür.
                    if (p == null)
                        return IslemSonucu<bool>.Hatali("Personel kaydı bulunamadı.");
                    // Ana yönetici hesabının yanlışlıkla silinmesini engeller.
                    if (p.KullaniciAdi.Equals("admin", StringComparison.OrdinalIgnoreCase))
                        return IslemSonucu<bool>.Hatali("Ana sistem yöneticisi hesabı silinemez.");

                    repo.Sil(p);
                    uow.Kaydet();
                    return IslemSonucu<bool>.Basarili(true, "Personel silindi.");
                }
            }
            // Silme sırasında oluşan beklenmeyen hataları loglar ve geri bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AuthService), ex);
                return IslemSonucu<bool>.Hatali("Personel silinemedi: " + ex.Message);
            }
        }
    }

    // Spor salonu üyelerinin listeleme, ekleme, güncelleme ve silme işlemlerini yürüten servistir.
    public class UyeService : IUyeService
    {
        // Üyeleri üyelik paket bilgileriyle birlikte ve isteğe göre yalnızca aktif olanlarla getirir.
        public List<Uye> TumUyeleriGetir(bool sadeceAktifler = false)
        {
            // Veritabanından üyeleri ilişkili üyelik ve paket kayıtlarıyla sorgular.
            using (var db = new GymDbContext())
            {
                IQueryable<Uye> query = db.Uyeler
                    .Include(u => u.Uyelikler).ThenInclude(uy => uy.Paket)
                    .OrderByDescending(u => u.Id);

                // Yalnızca aktif üyeler istenmişse sorguya aktiflik filtresi uygular.
                if (sadeceAktifler)
                    query = query.Where(u => u.AktifMi);

                return query.ToList();
            }
        }

        // Seçilen üyenin üyelik, ödeme, giriş-çıkış, ölçüm ve yapay zeka geçmişini tek seferde getirir.
        public Uye DetayliGetir(int uyeId)
        {
            // Üyeye bağlı tüm alt tabloları dahil ederek ayrıntılı kaydı sorgular.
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

        // Yeni üyenin bilgilerini doğrular, otomatik üye kodu üretir ve veritabanına kaydeder.
        public IslemSonucu<Uye> Ekle(Uye uye)
        {
            // Üye doğrulama ve kaydetme sürecini hata yönetimi içinde çalıştırır.
            try
            {
                // Üye nesnesinin zorunlu alanlarını doğrular ve hata varsa istisna fırlatır.
                var hatalar = uye.Dogrula();
                if (hatalar.Any())
                    throw new DogrulamaException(hatalar);

                // Veritabanı bağlamı ve UnitOfWork açarak TC kontrolü ve kayıt işlemini yapar.
                using (var db = new GymDbContext())
                using (var uow = new UnitOfWork(db))
                {
                    var repo = uow.Repository<Uye>();
                    // Aynı TC Kimlik Numarası ile kayıtlı üye varsa mükerrer kaydı engeller.
                    if (repo.VarMi(x => x.TcKimlikNo == uye.TcKimlikNo))
                        throw new GymDomainException("Bu TC Kimlik Numarası ile kayıtlı başka bir üye zaten mevcut.");

                    // Üye kodu boş bırakıldıysa yıl ve sıra numarasına göre otomatik kod üretir.
                    if (string.IsNullOrWhiteSpace(uye.UyeKodu))
                    {
                        int sonraki = (db.Uyeler.Any() ? db.Uyeler.Max(x => x.Id) : 0) + 1;
                        uye.UyeKodu = $"FP-{DateTime.Today.Year}-{sonraki:D4}";
                    }

                    // Üyeyi veritabanına ekler, değişiklikleri kaydeder ve olayı loglar.
                    repo.Ekle(uye);
                    uow.Kaydet();
                    LogYoneticisi.BilgiYaz(nameof(UyeService), $"Yeni üye eklendi: {uye.UyeKodu} - {uye.AdSoyad}");
                    return IslemSonucu<Uye>.Basarili(uye, $"Üye başarıyla kaydedildi ({uye.UyeKodu}).");
                }
            }
            // İş kuralı veya doğrulama hatası oluşursa kullanıcıya anlaşılır mesaj döndürür.
            catch (GymDomainException ex)
            {
                return IslemSonucu<Uye>.Hatali(ex.Message);
            }
            // Beklenmeyen sistem hatalarını loglar ve hata sonucu döndürür.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyeService), ex);
                return IslemSonucu<Uye>.Hatali("Üye kaydı sırasında hata oluştu: " + ex.Message);
            }
        }

        // Mevcut bir üyenin kişisel, sağlık ve fotoğraf bilgilerini doğrulayarak günceller.
        public IslemSonucu<Uye> Guncelle(Uye uye)
        {
            // Üye güncelleme adımlarını hata yakalama bloğu içinde yürütür.
            try
            {
                // Güncellenecek üye verilerini doğrular ve eksiklik varsa istisna fırlatır.
                var hatalar = uye.Dogrula();
                if (hatalar.Any())
                    throw new DogrulamaException(hatalar);

                // UnitOfWork ile mevcut üye kaydını bulup yeni değerleri aktarır.
                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    var repo = uow.Repository<Uye>();
                    var mevcut = repo.IdIleGetir(uye.Id);
                    // Güncellenmek istenen üye veritabanında yoksa iş kuralı hatası fırlatır.
                    if (mevcut == null)
                        throw new GymDomainException("Güncellenecek üye bulunamadı.");

                    // Girilen TC Kimlik Numarası başka bir üyeye aitse güncellemeyi engeller.
                    if (repo.VarMi(x => x.TcKimlikNo == uye.TcKimlikNo && x.Id != uye.Id))
                        throw new GymDomainException("Bu TC Kimlik Numarası başka bir üyeye aittir.");

                    // Formdan gelen güncel üye bilgilerini mevcut veritabanı kaydına kopyalar.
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
                    // Yeni bir fotoğraf yüklendiyse mevcut fotoğraf verisinin üzerine yazar.
                    if (uye.Fotograf != null && uye.Fotograf.Length > 0)
                        mevcut.Fotograf = uye.Fotograf;

                    repo.Guncelle(mevcut);
                    uow.Kaydet();
                    return IslemSonucu<Uye>.Basarili(mevcut, "Üye bilgileri güncellendi.");
                }
            }
            // İş kuralı hatalarını doğrudan kullanıcıya döndürür.
            catch (GymDomainException ex)
            {
                return IslemSonucu<Uye>.Hatali(ex.Message);
            }
            // Beklenmeyen hataları loglayıp başarısız sonuç döndürür.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyeService), ex);
                return IslemSonucu<Uye>.Hatali("Üye güncellenemedi: " + ex.Message);
            }
        }

        // Seçilen üye kaydını ve veritabanındaki ilişkili geçmişini siler.
        public IslemSonucu<bool> Sil(int uyeId)
        {
            // Üye silme işlemini hata kontrolü altında çalıştırır.
            try
            {
                // UnitOfWork ile üyeyi bulur, siler ve işlemi log dosyasına yazar.
                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    var repo = uow.Repository<Uye>();
                    var mevcut = repo.IdIleGetir(uyeId);
                    // Silinecek üye bulunamazsa hata sonucu döndürür.
                    if (mevcut == null)
                        return IslemSonucu<bool>.Hatali("Silinecek üye bulunamadı.");

                    repo.Sil(mevcut);
                    uow.Kaydet();
                    LogYoneticisi.BilgiYaz(nameof(UyeService), $"Üye silindi: {mevcut.AdSoyad}");
                    return IslemSonucu<bool>.Basarili(true, "Üye kaydı ve ilişkili geçmişi silindi.");
                }
            }
            // Beklenmeyen hata oluşursa loglar ve kullanıcıya bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyeService), ex);
                return IslemSonucu<bool>.Hatali("Üye silinemedi: " + ex.Message);
            }
        }
    }

    // Spor salonundaki antrenör kayıtlarının yönetimini sağlayan servis sınıfıdır.
    public class AntrenorService : IAntrenorService
    {
        // Tüm antrenörleri verdikleri grup dersleriyle birlikte alfabetik sırada getirir.
        public List<Antrenor> TumunuGetir()
        {
            // Veritabanından antrenör listesini grup dersleriyle ilişkili olarak çeker.
            using (var db = new GymDbContext())
            {
                return db.Antrenorler
                    .Include(a => a.GrupDersleri)
                    .OrderBy(a => a.Ad)
                    .ToList();
            }
        }

        // Yeni antrenör bilgilerini doğrular ve veritabanına kaydeder.
        public IslemSonucu<Antrenor> Ekle(Antrenor antrenor)
        {
            // Antrenör ekleme işlemini hata yakalama bloğunda yürütür.
            try
            {
                // Antrenör verilerini doğrular ve hata varsa doğrulama istisnası fırlatır.
                var hatalar = antrenor.Dogrula();
                if (hatalar.Any()) throw new DogrulamaException(hatalar);

                // UnitOfWork kullanarak yeni antrenörü veritabanına ekler.
                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    uow.Repository<Antrenor>().Ekle(antrenor);
                    uow.Kaydet();
                    return IslemSonucu<Antrenor>.Basarili(antrenor, "Antrenör başarıyla eklendi.");
                }
            }
            // Doğrulama veya iş kuralı hatasını doğrudan kullanıcıya döndürür.
            catch (GymDomainException ex) { return IslemSonucu<Antrenor>.Hatali(ex.Message); }
            // Beklenmeyen hataları loglayıp hata mesajıyla döndürür.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AntrenorService), ex);
                return IslemSonucu<Antrenor>.Hatali("Antrenör eklenemedi: " + ex.Message);
            }
        }

        // Mevcut bir antrenörün kişisel, uzmanlık ve ücret bilgilerini günceller.
        public IslemSonucu<Antrenor> Guncelle(Antrenor antrenor)
        {
            // Antrenör güncelleme işlemini güvenli blok içinde çalıştırır.
            try
            {
                // Antrenör alanlarını doğrular ve geçersiz alan varsa istisna fırlatır.
                var hatalar = antrenor.Dogrula();
                if (hatalar.Any()) throw new DogrulamaException(hatalar);

                // Mevcut antrenörü veritabanından bulup tüm alanlarını günceller.
                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    var repo = uow.Repository<Antrenor>();
                    var mevcut = repo.IdIleGetir(antrenor.Id);
                    // Güncellenecek antrenör bulunamazsa hata sonucu döndürür.
                    if (mevcut == null) return IslemSonucu<Antrenor>.Hatali("Antrenör bulunamadı.");

                    // Yeni antrenör bilgilerini mevcut veritabanı kaydına aktarır.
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
            // İş kuralı hatalarını kullanıcıya döndürür.
            catch (GymDomainException ex) { return IslemSonucu<Antrenor>.Hatali(ex.Message); }
            // Beklenmeyen hataları loglar ve hata sonucu döndürür.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AntrenorService), ex);
                return IslemSonucu<Antrenor>.Hatali("Antrenör güncellenemedi: " + ex.Message);
            }
        }

        // Bağlı grup dersi bulunmayan bir antrenör kaydını veritabanından siler.
        public IslemSonucu<bool> Sil(int antrenorId)
        {
            // Antrenör silme sürecini hata yakalama bloğunda gerçekleştirir.
            try
            {
                // Antrenörü grup dersleriyle birlikte sorgulayarak silme koşullarını kontrol eder.
                using (var db = new GymDbContext())
                {
                    var ant = db.Antrenorler.Include(a => a.GrupDersleri).FirstOrDefault(a => a.Id == antrenorId);
                    // Antrenör kaydı bulunamazsa hata sonucu döndürür.
                    if (ant == null) return IslemSonucu<bool>.Hatali("Antrenör bulunamadı.");
                    // Antrenöre atanmış grup dersleri varsa veri bütünlüğü için silmeye izin vermez.
                    if (ant.GrupDersleri.Any())
                        return IslemSonucu<bool>.Hatali("Bu antrenöre bağlı grup dersleri bulunduğu için silinemez. Önce dersleri başka antrenöre atayın.");

                    db.Antrenorler.Remove(ant);
                    db.SaveChanges();
                    return IslemSonucu<bool>.Basarili(true, "Antrenör kaydı silindi.");
                }
            }
            // Beklenmeyen bir hata oluşursa loglar ve hata sonucu döndürür.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AntrenorService), ex);
                return IslemSonucu<bool>.Hatali("Antrenör silinemedi: " + ex.Message);
            }
        }
    }
}
