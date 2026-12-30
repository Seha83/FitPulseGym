using System;
using System.Collections.Generic;
using System.Linq;
using FitPulse.Business.Abstract;
using FitPulse.Business.Exceptions;
using FitPulse.Business.Strategies;
using FitPulse.Business.Utilities;
using FitPulse.DataAccess.Concrete;
using FitPulse.DataAccess.Context;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.DTOs;
using FitPulse.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace FitPulse.Business.Concrete
{
    // Üyelik paketlerinin listeleme, ekleme, güncelleme ve silme işlemlerini yürüten servistir.
    public class PaketService : IPaketService
    {
        // Tüm üyelik paketlerini taban fiyatına göre ucuzdan pahalıya sıralı getirir.
        public List<UyelikPaketi> TumPaketleriGetir()
        {
            // Veritabanından paketleri çekip taban fiyata göre bellek içinde sıralar.
            using (var db = new GymDbContext())
            {
                return db.UyelikPaketleri.ToList().OrderBy(p => p.TabanFiyat).ToList();
            }
        }

        // Yeni üyelik paketini doğrular, aynı isimde paket yoksa veritabanına ekler.
        public IslemSonucu<UyelikPaketi> Ekle(UyelikPaketi paket)
        {
            // Paket doğrulama ve ekleme adımlarını hata yakalama bloğunda çalıştırır.
            try
            {
                // Paket alanlarını doğrular ve kural ihlali varsa doğrulama hatası fırlatır.
                var hatalar = paket.Dogrula();
                if (hatalar.Any()) throw new DogrulamaException(hatalar);

                // UnitOfWork ile aynı isimde paket olup olmadığını kontrol edip kaydı ekler.
                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    var repo = uow.Repository<UyelikPaketi>();
                    // Aynı isimle tanımlı başka bir paket varsa mükerrer kaydı engeller.
                    if (repo.VarMi(p => p.PaketAdi.ToLower() == paket.PaketAdi.ToLower()))
                        throw new GymDomainException("Bu isimde bir üyelik paketi zaten mevcut.");

                    repo.Ekle(paket);
                    uow.Kaydet();
                    return IslemSonucu<UyelikPaketi>.Basarili(paket, "Üyelik paketi eklendi.");
                }
            }
            // İş kuralı veya doğrulama hatalarını kullanıcıya döndürür.
            catch (GymDomainException ex) { return IslemSonucu<UyelikPaketi>.Hatali(ex.Message); }
            // Beklenmeyen sistem hatalarını loglar ve hata mesajıyla döndürür.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(PaketService), ex);
                return IslemSonucu<UyelikPaketi>.Hatali("Paket eklenemedi: " + ex.Message);
            }
        }

        // Mevcut bir üyelik paketinin fiyat, süre ve hak özelliklerini günceller.
        public IslemSonucu<UyelikPaketi> Guncelle(UyelikPaketi paket)
        {
            // Paket güncelleme sürecini hata kontrolü altında çalıştırır.
            try
            {
                // Paket verilerini doğrular ve geçersiz alan varsa istisna fırlatır.
                var hatalar = paket.Dogrula();
                if (hatalar.Any()) throw new DogrulamaException(hatalar);

                // Mevcut paketi bulup yeni özellik değerlerini kaydeder.
                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    var repo = uow.Repository<UyelikPaketi>();
                    var mevcut = repo.IdIleGetir(paket.Id);
                    // Güncellenecek paket bulunamazsa hata sonucu döndürür.
                    if (mevcut == null) return IslemSonucu<UyelikPaketi>.Hatali("Paket bulunamadı.");

                    // Güncel paket bilgilerini mevcut veritabanı kaydına aktarır.
                    mevcut.PaketAdi = paket.PaketAdi;
                    mevcut.Kategori = paket.Kategori;
                    mevcut.SureGun = paket.SureGun;
                    mevcut.TabanFiyat = paket.TabanFiyat;
                    mevcut.MaxDondurmaGunu = paket.MaxDondurmaGunu;
                    mevcut.PtSeansHakki = paket.PtSeansHakki;
                    mevcut.Aciklama = paket.Aciklama;

                    repo.Guncelle(mevcut);
                    uow.Kaydet();
                    return IslemSonucu<UyelikPaketi>.Basarili(mevcut, "Paket güncellendi.");
                }
            }
            // İş kuralı hatalarını kullanıcıya döndürür.
            catch (GymDomainException ex) { return IslemSonucu<UyelikPaketi>.Hatali(ex.Message); }
            // Beklenmeyen hataları loglar ve hata sonucu döndürür.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(PaketService), ex);
                return IslemSonucu<UyelikPaketi>.Hatali("Paket güncellenemedi: " + ex.Message);
            }
        }

        // Herhangi bir üyeliğe bağlı olmayan paketi veritabanından siler.
        public IslemSonucu<bool> Sil(int paketId)
        {
            // Paket silme işlemini güvenli blok içinde yürütür.
            try
            {
                // Paketi ilişkili üyelikleriyle birlikte sorgular ve uygunsa siler.
                using (var db = new GymDbContext())
                {
                    var paket = db.UyelikPaketleri.Include(p => p.Uyelikler).FirstOrDefault(p => p.Id == paketId);
                    // Seçilen paket bulunamazsa hata sonucu döndürür.
                    if (paket == null) return IslemSonucu<bool>.Hatali("Paket bulunamadı.");
                    // Bu paketi kullanan üyelik kayıtları varsa silme işlemini engeller.
                    if (paket.Uyelikler.Any())
                        return IslemSonucu<bool>.Hatali("Bu pakete bağlı üyelik kayıtları olduğundan silinemez.");

                    db.UyelikPaketleri.Remove(paket);
                    db.SaveChanges();
                    return IslemSonucu<bool>.Basarili(true, "Paket silindi.");
                }
            }
            // Beklenmeyen hataları loglar ve kullanıcıya bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(PaketService), ex);
                return IslemSonucu<bool>.Hatali("Paket silinemedi: " + ex.Message);
            }
        }
    }

    // Üyelik yaşam döngüsündeki başlatma, dondurma, yenileme ve iptal işlemlerini yöneten servistir.
    public class UyelikService : IUyelikService
    {
        // Bitiş tarihi geçmiş tüm aktif üyelikleri kontrol ederek durumlarını süresi dolmuş yapar.
        public void SuresiDolanlariGuncelle()
        {
            // Aktif durumdaki üyelikleri veritabanından çekip durumlarını tek tek kontrol eder.
            using (var db = new GymDbContext())
            {
                var aktifler = db.Uyelikler.Where(u => u.Durum == UyelikDurumu.Aktif).ToList();
                bool degisti = false;
                // Her aktif üyeliğin tarih kontrolünü yapar ve durumu değişen varsa işaretler.
                foreach (var uyelik in aktifler)
                {
                    var eski = uyelik.Durum;
                    uyelik.DurumGuncelle();
                    // Üyeliğin durumu güncellendiyse veritabanına kaydedilmek üzere bayrağı açar.
                    if (uyelik.Durum != eski) degisti = true;
                }
                // En az bir üyelikte durum değişikliği olduysa değişiklikleri veritabanına yazar.
                if (degisti) db.SaveChanges();
            }
        }

        // Tüm üyelik kayıtlarını üye, paket ve dondurma geçmişiyle birlikte getirir.
        public List<Uyelik> TumUyelikleriGetir()
        {
            // Listeleme öncesinde süresi dolan üyeliklerin durumunu günceller.
            SuresiDolanlariGuncelle();
            // Üyelikleri ilişkili tablolarıyla birlikte en yeni kayıttan başlayarak sorgular.
            using (var db = new GymDbContext())
            {
                return db.Uyelikler
                    .Include(u => u.Uye)
                    .Include(u => u.Paket)
                    .Include(u => u.Dondurmalar)
                    .OrderByDescending(u => u.Id)
                    .ToList();
            }
        }

        // Belirli bir üyeye ait tüm üyelik kayıtlarını başlangıç tarihine göre sıralı getirir.
        public List<Uyelik> UyeUyelikleriniGetir(int uyeId)
        {
            // Seçilen üyenin tüm üyeliklerini paket ve dondurma kayıtlarıyla veritabanından çeker.
            using (var db = new GymDbContext())
            {
                return db.Uyelikler
                    .Include(u => u.Paket)
                    .Include(u => u.Dondurmalar)
                    .Where(u => u.UyeId == uyeId)
                    .OrderByDescending(u => u.BaslangicTarihi)
                    .ToList();
            }
        }

        // Bir üyenin aktif veya dondurulmuş en güncel üyeliğini getirir.
        public Uyelik AktifUyelikGetir(int uyeId)
        {
            // Sorgu öncesinde süresi dolmuş üyelikleri güncel duruma çeker.
            SuresiDolanlariGuncelle();
            // Üyenin aktif veya dondurulmuş en ileri bitiş tarihli üyeliğini döndürür.
            using (var db = new GymDbContext())
            {
                return db.Uyelikler
                    .Include(u => u.Paket)
                    .Where(u => u.UyeId == uyeId && (u.Durum == UyelikDurumu.Aktif || u.Durum == UyelikDurumu.Dondurulmus))
                    .OrderByDescending(u => u.BitisTarihi)
                    .FirstOrDefault();
            }
        }

        // Paket kategorisine uygun fiyat stratejisiyle yeni üyelik başlatır ve ilk ödemeyi oluşturur.
        public IslemSonucu<Uyelik> UyelikBaslat(int uyeId, int paketId, DateTime baslangicTarihi, OdemeYontemi odemeYontemi, int? personelId, string notlar = "")
        {
            // Üyelik başlatma ve otomatik tahsilat sürecini hata yakalama bloğunda çalıştırır.
            try
            {
                // Üye ve paketi doğrulayıp üyelik ile başlangıç ödemesini veritabanına kaydeder.
                using (var db = new GymDbContext())
                {
                    var uye = db.Uyeler.Find(uyeId);
                    // Seçilen üye veritabanında yoksa iş kuralı hatası fırlatır.
                    if (uye == null) throw new GymDomainException("Seçilen üye bulunamadı.");

                    var paket = db.UyelikPaketleri.Find(paketId);
                    // Seçilen üyelik paketi bulunamazsa iş kuralı hatası fırlatır.
                    if (paket == null) throw new GymDomainException("Seçilen üyelik paketi bulunamadı.");

                    // Paket kategorisine göre çok biçimli stratejiyle net tutar, indirim ve dondurma hakkını hesaplar.
                    IUyelikFiyatStratejisi strateji = UyelikStratejiFabrikasi.Olustur(paket.Kategori);
                    decimal netTutar = strateji.NetTutarHesapla(paket.TabanFiyat);
                    decimal indirimYuzde = strateji.IndirimOraniGetir() * 100m;
                    int maxDondurma = Math.Max(paket.MaxDondurmaGunu, strateji.VarsayilanMaxDondurmaGunuGetir());

                    // Hesaplanan tutar ve tarihlerle yeni üyelik kaydını oluşturup veritabanına kaydeder.
                    var uyelik = new Uyelik
                    {
                        UyeId = uyeId,
                        PaketId = paketId,
                        BaslangicTarihi = baslangicTarihi.Date,
                        BitisTarihi = baslangicTarihi.Date.AddDays(paket.SureGun),
                        NetTutar = netTutar,
                        UygulananIndirimOrani = indirimYuzde,
                        Durum = UyelikDurumu.Aktif,
                        MaxDondurmaGunu = maxDondurma,
                        Notlar = string.IsNullOrWhiteSpace(notlar) ? strateji.StratejiAdi : notlar.Trim()
                    };

                    db.Uyelikler.Add(uyelik);
                    db.SaveChanges();

                    // Sıradaki makbuz numarasını üreterek üyeliğin başlangıç tahsilatını kaydeder.
                    int sonrakiMakbuz = (db.Odemeler.Any() ? db.Odemeler.Max(o => o.Id) : 0) + 1;
                    var odeme = new Odeme
                    {
                        MakbuzNo = $"FP-{DateTime.Today.Year}-{sonrakiMakbuz:D4}",
                        UyeId = uyeId,
                        UyelikId = uyelik.Id,
                        PersonelId = personelId,
                        Tutar = netTutar,
                        OdemeYontemi = odemeYontemi,
                        OdemeTarihi = DateTime.Now,
                        Aciklama = $"{paket.PaketAdi} üyelik başlangıç tahsilatı ({strateji.StratejiAdi})"
                    };
                    db.Odemeler.Add(odeme);
                    db.SaveChanges();

                    LogYoneticisi.BilgiYaz(nameof(UyelikService), $"Üyelik başlatıldı: {uye.AdSoyad} -> {paket.PaketAdi} ({netTutar:N2} ₺)");
                    return IslemSonucu<Uyelik>.Basarili(uyelik, $"Üyelik başlatıldı ve {odeme.MakbuzNo} nolu ödeme kaydedildi ({netTutar:N2} ₺).");
                }
            }
            // İş kuralı hatalarını kullanıcıya doğrudan döndürür.
            catch (GymDomainException ex) { return IslemSonucu<Uyelik>.Hatali(ex.Message); }
            // Beklenmeyen hataları loglar ve hata mesajıyla döndürür.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyelikService), ex);
                return IslemSonucu<Uyelik>.Hatali("Üyelik başlatılamadı: " + ex.Message);
            }
        }

        // Aktif bir üyeliği belirtilen gün kadar dondurur ve bitiş tarihini ileri uzatır.
        public IslemSonucu<Uyelik> UyelikDondur(int uyelikId, int gunSayisi, string neden)
        {
            // Üyelik dondurma işlemini hata yakalama bloğunda gerçekleştirir.
            try
            {
                // Üyeliği geçmiş dondurma kayıtlarıyla çekip dondurma kuralını uygular.
                using (var db = new GymDbContext())
                {
                    var uyelik = db.Uyelikler.Include(u => u.Dondurmalar).FirstOrDefault(u => u.Id == uyelikId);
                    // Seçilen üyelik bulunamazsa geçersiz üyelik hatası fırlatır.
                    if (uyelik == null) throw new UyelikGecersizException("Üyelik kaydı bulunamadı.");

                    uyelik.Dondur(gunSayisi, neden);
                    db.SaveChanges();
                    return IslemSonucu<Uyelik>.Basarili(uyelik, $"Üyelik {gunSayisi} gün donduruldu. Yeni bitiş tarihi: {uyelik.BitisTarihi:dd.MM.yyyy}");
                }
            }
            // İş kuralı, durum veya gün aralığı ihlallerini kullanıcıya anlaşılır biçimde döndürür.
            catch (Exception ex) when (ex is GymDomainException || ex is InvalidOperationException || ex is ArgumentOutOfRangeException)
            {
                return IslemSonucu<Uyelik>.Hatali(ex.Message);
            }
            // Beklenmeyen teknik hataları loglar ve bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyelikService), ex);
                return IslemSonucu<Uyelik>.Hatali("Üyelik dondurulamadı: " + ex.Message);
            }
        }

        // Dondurulmuş durumdaki bir üyeliği yeniden aktif hale getirir.
        public IslemSonucu<Uyelik> UyelikAktiflestir(int uyelikId)
        {
            // Üyelik aktifleştirme sürecini hata kontrolü altında çalıştırır.
            try
            {
                // Üyeliği veritabanından bulup aktif duruma geçirir.
                using (var db = new GymDbContext())
                {
                    var uyelik = db.Uyelikler.Find(uyelikId);
                    // Üyelik bulunamazsa geçersiz üyelik hatası fırlatır.
                    if (uyelik == null) throw new UyelikGecersizException("Üyelik kaydı bulunamadı.");

                    uyelik.Aktiflestir();
                    db.SaveChanges();
                    return IslemSonucu<Uyelik>.Basarili(uyelik, "Üyelik yeniden aktifleştirildi.");
                }
            }
            // İş kuralı veya geçersiz durum hatalarını kullanıcıya döndürür.
            catch (Exception ex) when (ex is GymDomainException || ex is InvalidOperationException)
            {
                return IslemSonucu<Uyelik>.Hatali(ex.Message);
            }
            // Beklenmeyen hataları loglar ve bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyelikService), ex);
                return IslemSonucu<Uyelik>.Hatali("Üyelik aktifleştirilemedi: " + ex.Message);
            }
        }

        // Seçilen üyeliğin süresini uzatır ve ek ücret girildiyse yeni ödeme kaydı oluşturur.
        public IslemSonucu<Uyelik> UyelikYenile(int uyelikId, int ekGun, decimal ekTutar, OdemeYontemi odemeYontemi, int? personelId)
        {
            // Üyelik yenileme ve ek ödeme kaydetme adımlarını hata bloğunda yürütür.
            try
            {
                // Üyeliği paket bilgisiyle birlikte bulup süresini uzatır.
                using (var db = new GymDbContext())
                {
                    var uyelik = db.Uyelikler.Include(u => u.Paket).FirstOrDefault(u => u.Id == uyelikId);
                    // Yenilenecek üyelik bulunamazsa geçersiz üyelik hatası fırlatır.
                    if (uyelik == null) throw new UyelikGecersizException("Üyelik kaydı bulunamadı.");

                    uyelik.Yenile(ekGun, ekTutar);
                    // Yenileme için sıfırdan büyük ek tutar alındıysa otomatik tahsilat makbuzu keser.
                    if (ekTutar > 0)
                    {
                        int sonrakiMakbuz = (db.Odemeler.Any() ? db.Odemeler.Max(o => o.Id) : 0) + 1;
                        db.Odemeler.Add(new Odeme
                        {
                            MakbuzNo = $"FP-{DateTime.Today.Year}-{sonrakiMakbuz:D4}",
                            UyeId = uyelik.UyeId,
                            UyelikId = uyelik.Id,
                            PersonelId = personelId,
                            Tutar = ekTutar,
                            OdemeYontemi = odemeYontemi,
                            OdemeTarihi = DateTime.Now,
                            Aciklama = $"{uyelik.Paket?.PaketAdi} +{ekGun} gün üyelik yenileme"
                        });
                    }
                    db.SaveChanges();
                    return IslemSonucu<Uyelik>.Basarili(uyelik, $"Üyelik +{ekGun} gün yenilendi. Yeni bitiş: {uyelik.BitisTarihi:dd.MM.yyyy}");
                }
            }
            // İş kuralı veya geçersiz parametre hatalarını kullanıcıya döndürür.
            catch (Exception ex) when (ex is GymDomainException || ex is ArgumentOutOfRangeException)
            {
                return IslemSonucu<Uyelik>.Hatali(ex.Message);
            }
            // Beklenmeyen hataları loglar ve hata mesajıyla döndürür.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyelikService), ex);
                return IslemSonucu<Uyelik>.Hatali("Üyelik yenilenemedi: " + ex.Message);
            }
        }

        // Seçilen üyeliği iptal gerekçesiyle birlikte iptal durumuna alır.
        public IslemSonucu<bool> UyelikIptalEt(int uyelikId, string neden)
        {
            // Üyelik iptal işlemini hata yakalama bloğunda çalıştırır.
            try
            {
                // Üyeliği veritabanından bulur, iptal durumuna geçirir ve kaydeder.
                using (var db = new GymDbContext())
                {
                    var uyelik = db.Uyelikler.Find(uyelikId);
                    // İptal edilecek üyelik bulunamazsa hata sonucu döndürür.
                    if (uyelik == null) return IslemSonucu<bool>.Hatali("Üyelik bulunamadı.");

                    uyelik.IptalEt(neden);
                    db.SaveChanges();
                    return IslemSonucu<bool>.Basarili(true, "Üyelik iptal edildi.");
                }
            }
            // Beklenmeyen hataları loglar ve kullanıcıya bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyelikService), ex);
                return IslemSonucu<bool>.Hatali("Üyelik iptal edilemedi: " + ex.Message);
            }
        }
    }

    // Tahsilat ve ödeme makbuzlarının listeleme, ekleme ve silme işlemlerini yöneten servistir.
    public class OdemeService : IOdemeService
    {
        // Ödemeleri isteğe bağlı başlangıç tarihi, bitiş tarihi ve yönteme göre filtreleyerek getirir.
        public List<Odeme> TumOdemeleriGetir(DateTime? baslangic = null, DateTime? bitis = null, OdemeYontemi? yontem = null)
        {
            // Ödemeleri üye, üyelik paketi ve tahsilatı yapan personel bilgileriyle sorgular.
            using (var db = new GymDbContext())
            {
                IQueryable<Odeme> query = db.Odemeler
                    .Include(o => o.Uye)
                    .Include(o => o.Uyelik).ThenInclude(u => u.Paket)
                    .Include(o => o.Personel);

                // Başlangıç tarihi verildiyse o günden sonraki ödemeleri filtreler.
                if (baslangic.HasValue)
                    query = query.Where(o => o.OdemeTarihi >= baslangic.Value.Date);
                // Bitiş tarihi verildiyse o günün sonuna kadar olan ödemeleri filtreler.
                if (bitis.HasValue)
                    query = query.Where(o => o.OdemeTarihi < bitis.Value.Date.AddDays(1));
                // Ödeme yöntemi seçildiyse yalnızca o yöntemle yapılan tahsilatları getirir.
                if (yontem.HasValue)
                    query = query.Where(o => o.OdemeYontemi == yontem.Value);

                return query.OrderByDescending(o => o.OdemeTarihi).ToList();
            }
        }

        // Belirtilen numaralı ödemeyi makbuz basımı için tüm ilişkili bilgileriyle getirir.
        public Odeme IdIleDetayliGetir(int odemeId)
        {
            // Ödemeyi üye, üyelik paketi ve personel kayıtlarıyla birlikte veritabanından çeker.
            using (var db = new GymDbContext())
            {
                return db.Odemeler
                    .Include(o => o.Uye)
                    .Include(o => o.Uyelik).ThenInclude(u => u.Paket)
                    .Include(o => o.Personel)
                    .FirstOrDefault(o => o.Id == odemeId);
            }
        }

        // Yeni ödeme kaydını doğrular, makbuz numarası boşsa üretir ve veritabanına ekler.
        public IslemSonucu<Odeme> OdemeEkle(Odeme odeme)
        {
            // Ödeme doğrulama ve kaydetme sürecini hata yakalama bloğunda yürütür.
            try
            {
                // Ödeme bilgilerini doğrular ve eksiklik varsa doğrulama istisnası fırlatır.
                var hatalar = odeme.Dogrula();
                if (hatalar.Any()) throw new DogrulamaException(hatalar);

                // Makbuz numarasını tamamlayıp yeni tahsilat kaydını veritabanına yazar.
                using (var db = new GymDbContext())
                {
                    // Makbuz numarası girilmediyse yıl ve sıra numarasına göre otomatik oluşturur.
                    if (string.IsNullOrWhiteSpace(odeme.MakbuzNo))
                    {
                        int sonraki = (db.Odemeler.Any() ? db.Odemeler.Max(o => o.Id) : 0) + 1;
                        odeme.MakbuzNo = $"FP-{DateTime.Today.Year}-{sonraki:D4}";
                    }
                    db.Odemeler.Add(odeme);
                    db.SaveChanges();
                    return IslemSonucu<Odeme>.Basarili(odeme, $"Tahsilat kaydedildi ({odeme.MakbuzNo}).");
                }
            }
            // İş kuralı veya doğrulama hatalarını kullanıcıya döndürür.
            catch (GymDomainException ex) { return IslemSonucu<Odeme>.Hatali(ex.Message); }
            // Beklenmeyen hataları loglar ve hata sonucu döndürür.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(OdemeService), ex);
                return IslemSonucu<Odeme>.Hatali("Ödeme kaydedilemedi: " + ex.Message);
            }
        }

        // Seçilen ödeme kaydını veritabanından siler.
        public IslemSonucu<bool> OdemeSil(int odemeId)
        {
            // Ödeme silme işlemini güvenli hata bloğunda çalıştırır.
            try
            {
                // Belirtilen ödeme kaydını bulur ve veritabanından kaldırır.
                using (var db = new GymDbContext())
                {
                    var o = db.Odemeler.Find(odemeId);
                    // Ödeme kaydı bulunamazsa hata sonucu döndürür.
                    if (o == null) return IslemSonucu<bool>.Hatali("Ödeme kaydı bulunamadı.");
                    db.Odemeler.Remove(o);
                    db.SaveChanges();
                    return IslemSonucu<bool>.Basarili(true, "Ödeme kaydı silindi.");
                }
            }
            // Beklenmeyen hataları loglar ve kullanıcıya bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(OdemeService), ex);
                return IslemSonucu<bool>.Hatali("Ödeme silinemedi: " + ex.Message);
            }
        }
    }
}
