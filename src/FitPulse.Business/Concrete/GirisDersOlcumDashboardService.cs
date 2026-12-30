using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FitPulse.Business.Abstract;
using FitPulse.Business.Exceptions;
using FitPulse.Business.Utilities;
using FitPulse.DataAccess.Context;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.DTOs;
using FitPulse.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace FitPulse.Business.Concrete
{
    // Üyelerin spor salonu turnike giriş ve çıkış kayıtlarını yöneten servis sınıfıdır.
    public class GirisCikisService : IGirisCikisService
    {
        // Belirtilen son gün sayısı içindeki giriş-çıkış hareketlerini en yeniden eskiye listeler.
        public List<GirisCikisKaydi> SonKayitlariGetir(int gun = 30)
        {
            // Veritabanından tarih sınırından sonraki giriş-çıkış kayıtlarını üye bilgisiyle çeker.
            using (var db = new GymDbContext())
            {
                var baslangic = DateTime.Today.AddDays(-gun);
                return db.GirisCikisKayitlari
                    .Include(g => g.Uye)
                    .Where(g => g.GirisZamani >= baslangic)
                    .OrderByDescending(g => g.GirisZamani)
                    .ToList();
            }
        }

        // Henüz çıkış kaydı oluşturulmamış yani şu an salonda olan üyeleri listeler.
        public List<GirisCikisKaydi> SuAnSalondakileriGetir()
        {
            // Çıkış zamanı boş olan tüm aktif giriş kayıtlarını veritabanından getirir.
            using (var db = new GymDbContext())
            {
                return db.GirisCikisKayitlari
                    .Include(g => g.Uye)
                    .Where(g => g.CikisZamani == null)
                    .OrderByDescending(g => g.GirisZamani)
                    .ToList();
            }
        }

        // Üyenin aktif üyeliğini ve içeride olup olmadığını kontrol ederek turnike girişini kaydeder.
        public IslemSonucu<GirisCikisKaydi> GirisYap(int uyeId, string not = "")
        {
            // Turnike giriş doğrulamalarını ve kayıt işlemini hata kontrolü altında çalıştırır.
            try
            {
                // Üye, açık giriş ve son üyelik durumunu veritabanı üzerinden denetler.
                using (var db = new GymDbContext())
                {
                    var uye = db.Uyeler.Include(u => u.Uyelikler).FirstOrDefault(u => u.Id == uyeId);
                    // Seçilen üye veritabanında bulunamazsa iş kuralı hatası fırlatır.
                    if (uye == null) throw new GymDomainException("Üye bulunamadı.");

                    // Üyenin kapatılmamış bir girişi varsa mükerrer salon girişini engeller.
                    var acikKayit = db.GirisCikisKayitlari.FirstOrDefault(g => g.UyeId == uyeId && g.CikisZamani == null);
                    if (acikKayit != null)
                        throw new UyelikGecersizException($"{uye.AdSoyad} şu anda zaten salonda görünüyor (Giriş: {acikKayit.GirisZamani:HH:mm}).");

                    // Üyenin en son bitiş tarihli üyeliğini bulur ve üyeliği yoksa girişi reddeder.
                    var sonUyelik = uye.Uyelikler.OrderByDescending(u => u.BitisTarihi).FirstOrDefault();
                    if (sonUyelik == null)
                        throw new UyelikGecersizException($"{uye.AdSoyad} için tanımlı bir üyelik bulunmamaktadır. Giriş reddedildi!");

                    // Üyelik durumunu günceller ve dondurulmuş üyeliklerin salona girişini engeller.
                    sonUyelik.DurumGuncelle();
                    if (sonUyelik.Durum == UyelikDurumu.Dondurulmus)
                        throw new UyelikGecersizException($"{uye.AdSoyad} adlı üyenin üyeliği DONDURULMUŞ durumda. Giriş yapılamaz.");

                    // Üyelik aktif değilse veya bitiş tarihi geçmişse durumu kaydedip girişi reddeder.
                    if (sonUyelik.Durum != UyelikDurumu.Aktif || sonUyelik.BitisTarihi.Date < DateTime.Today)
                    {
                        db.SaveChanges();
                        throw new UyelikGecersizException($"{uye.AdSoyad} adlı üyenin üyelik süresi dolmuştur (Bitiş: {sonUyelik.BitisTarihi:dd.MM.yyyy}). Lütfen yenileme yapın.");
                    }

                    // Tüm kontrollerden geçen üye için yeni turnike giriş kaydı oluşturup kaydeder.
                    var kayit = new GirisCikisKaydi
                    {
                        UyeId = uyeId,
                        GirisZamani = DateTime.Now,
                        TurnikeNotu = string.IsNullOrWhiteSpace(not) ? "Turnike girişi onaylandı" : not.Trim()
                    };
                    db.GirisCikisKayitlari.Add(kayit);
                    db.SaveChanges();

                    // Kalan süre yedi gün veya daha azsa kullanıcıya bitiş uyarısı içeren mesaj hazırlar.
                    string uyari = sonUyelik.KalanGun <= 7
                        ? $" DİKKAT: Üyeliğin bitmesine {sonUyelik.KalanGun} gün kaldı!"
                        : $" (Kalan süre: {sonUyelik.KalanGun} gün)";

                    return IslemSonucu<GirisCikisKaydi>.Basarili(kayit, $"Giriş onaylandı: {uye.AdSoyad}.{uyari}");
                }
            }
            // Üyelik veya turnike kuralı ihlallerini doğrudan hata mesajıyla döndürür.
            catch (GymDomainException ex) { return IslemSonucu<GirisCikisKaydi>.Hatali(ex.Message); }
            // Beklenmeyen sistem hatalarını loglar ve kullanıcıya bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(GirisCikisService), ex);
                return IslemSonucu<GirisCikisKaydi>.Hatali("Giriş kaydedilemedi: " + ex.Message);
            }
        }

        // Salonda bulunan üyenin açık giriş kaydına çıkış saatini işleyerek kaydı kapatır.
        public IslemSonucu<GirisCikisKaydi> CikisYap(int uyeId)
        {
            // Turnike çıkış işlemini güvenli hata bloğunda çalıştırır.
            try
            {
                // Üyenin açık giriş kaydını bulup şimdiki zamanı çıkış saati olarak kaydeder.
                using (var db = new GymDbContext())
                {
                    var kayit = db.GirisCikisKayitlari
                        .Include(g => g.Uye)
                        .FirstOrDefault(g => g.UyeId == uyeId && g.CikisZamani == null);

                    // Üyenin açık bir giriş kaydı yoksa çıkış yapılamayacağını bildirir.
                    if (kayit == null)
                        return IslemSonucu<GirisCikisKaydi>.Hatali("Bu üye için açık bir giriş kaydı bulunamadı.");

                    kayit.CikisZamani = DateTime.Now;
                    db.SaveChanges();
                    return IslemSonucu<GirisCikisKaydi>.Basarili(kayit, $"Çıkış kaydedildi: {kayit.Uye?.AdSoyad} (Salonda kalma: {kayit.IcerideKalmaDakika} dk).");
                }
            }
            // Beklenmeyen hataları loglar ve hata sonucu döndürür.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(GirisCikisService), ex);
                return IslemSonucu<GirisCikisKaydi>.Hatali("Çıkış kaydedilemedi: " + ex.Message);
            }
        }
    }

    // Grup derslerinin planlanması ve üye ders kayıtlarını yöneten servis sınıfıdır.
    public class DersService : IDersService
    {
        // Tüm grup derslerini antrenörleri ve kayıtlı üyeleriyle başlangıç zamanına göre getirir.
        public List<GrupDersi> TumDersleriGetir()
        {
            // Grup derslerini ilişkili antrenör ve katılımcı listesiyle veritabanından sorgular.
            using (var db = new GymDbContext())
            {
                return db.GrupDersleri
                    .Include(d => d.Antrenor)
                    .Include(d => d.Kayitlar).ThenInclude(k => k.Uye)
                    .OrderBy(d => d.BaslangicZamani)
                    .ToList();
            }
        }

        // Yeni grup dersini doğrular ve ders takvimine kaydeder.
        public IslemSonucu<GrupDersi> DersEkle(GrupDersi ders)
        {
            // Ders doğrulama ve ekleme adımlarını hata bloğu içinde yürütür.
            try
            {
                // Ders alanlarını doğrular ve kural ihlali varsa istisna fırlatır.
                var hatalar = ders.Dogrula();
                if (hatalar.Any()) throw new DogrulamaException(hatalar);

                // Yeni grup dersini veritabanına ekleyip kaydeder.
                using (var db = new GymDbContext())
                {
                    db.GrupDersleri.Add(ders);
                    db.SaveChanges();
                    return IslemSonucu<GrupDersi>.Basarili(ders, "Grup dersi takvime eklendi.");
                }
            }
            // Doğrulama veya iş kuralı hatalarını doğrudan döndürür.
            catch (GymDomainException ex) { return IslemSonucu<GrupDersi>.Hatali(ex.Message); }
            // Beklenmeyen teknik hataları loglar ve bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(DersService), ex);
                return IslemSonucu<GrupDersi>.Hatali("Ders eklenemedi: " + ex.Message);
            }
        }

        // Seçilen grup dersini veritabanından siler.
        public IslemSonucu<bool> DersSil(int dersId)
        {
            // Ders silme işlemini hata kontrolü altında çalıştırır.
            try
            {
                // Belirtilen numaralı dersi bulur ve veritabanından kaldırır.
                using (var db = new GymDbContext())
                {
                    var d = db.GrupDersleri.Find(dersId);
                    // Silinecek ders bulunamazsa hata sonucu döndürür.
                    if (d == null) return IslemSonucu<bool>.Hatali("Ders bulunamadı.");
                    db.GrupDersleri.Remove(d);
                    db.SaveChanges();
                    return IslemSonucu<bool>.Basarili(true, "Ders silindi.");
                }
            }
            // Beklenmeyen hataları loglar ve kullanıcıya bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(DersService), ex);
                return IslemSonucu<bool>.Hatali("Ders silinemedi: " + ex.Message);
            }
        }

        // Mükerrer kayıt ve kontenjan kontrolü yaparak üyeyi seçilen grup dersine kaydeder.
        public IslemSonucu<DersKaydi> UyeyiDerseKaydet(int dersId, int uyeId)
        {
            // Üye ders kaydı sürecini hata yakalama bloğu içinde çalıştırır.
            try
            {
                // Dersi mevcut kayıtlarıyla birlikte çekip kayıt kurallarını denetler.
                using (var db = new GymDbContext())
                {
                    var ders = db.GrupDersleri.Include(d => d.Kayitlar).FirstOrDefault(d => d.Id == dersId);
                    // Seçilen ders bulunamazsa iş kuralı hatası fırlatır.
                    if (ders == null) throw new GymDomainException("Ders bulunamadı.");

                    // Üye bu derse daha önce kaydedilmişse ikinci kaydı engeller.
                    if (ders.Kayitlar.Any(k => k.UyeId == uyeId))
                        throw new GymDomainException("Bu üye derse zaten kayıtlı.");

                    // Katılımcı sayısı kontenjana ulaştıysa kontenjan dolu istisnası fırlatır.
                    if (ders.Kayitlar.Count >= ders.Kontenjan)
                        throw new KontenjanDoluException($"'{ders.DersAdi}' dersinin kontenjanı ({ders.Kontenjan}) tamamen dolmuştur.");

                    // Yeni ders kaydını oluşturup veritabanına ekler.
                    var kayit = new DersKaydi { GrupDersiId = dersId, UyeId = uyeId, KayitTarihi = DateTime.Now };
                    db.DersKayitlari.Add(kayit);
                    db.SaveChanges();
                    return IslemSonucu<DersKaydi>.Basarili(kayit, "Üye derse başarıyla kaydedildi.");
                }
            }
            // İş kuralı veya kontenjan hatalarını kullanıcıya döndürür.
            catch (GymDomainException ex) { return IslemSonucu<DersKaydi>.Hatali(ex.Message); }
            // Beklenmeyen hataları loglar ve hata sonucu döndürür.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(DersService), ex);
                return IslemSonucu<DersKaydi>.Hatali("Ders kaydı yapılamadı: " + ex.Message);
            }
        }

        // Bir üyenin grup dersi katılım kaydını veritabanından kaldırır.
        public IslemSonucu<bool> DersKaydiSil(int dersKaydiId)
        {
            // Ders kaydı silme işlemini hata kontrolü altında yapar.
            try
            {
                // Belirtilen ders kaydını bulur ve veritabanından siler.
                using (var db = new GymDbContext())
                {
                    var k = db.DersKayitlari.Find(dersKaydiId);
                    // İlgili ders kaydı bulunamazsa hata sonucu döndürür.
                    if (k == null) return IslemSonucu<bool>.Hatali("Ders kaydı bulunamadı.");
                    db.DersKayitlari.Remove(k);
                    db.SaveChanges();
                    return IslemSonucu<bool>.Basarili(true, "Üye dersten çıkarıldı.");
                }
            }
            // Beklenmeyen hataları loglar ve kullanıcıya bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(DersService), ex);
                return IslemSonucu<bool>.Hatali("Kayıt silinemedi: " + ex.Message);
            }
        }
    }

    // Üyelerin boy, kilo, yağ oranı, BKİ ve BMR vücut ölçümlerini yöneten servis sınıfıdır.
    public class OlcumService : IOlcumService
    {
        // Tüm vücut ölçümlerini veya seçilen bir üyenin ölçümlerini tarihe göre sıralı getirir.
        public List<VucutOlcumu> TumOlcumleriGetir(int? uyeId = null)
        {
            // Ölçümleri üye ve ölçümü alan antrenör bilgileriyle birlikte veritabanından sorgular.
            using (var db = new GymDbContext())
            {
                IQueryable<VucutOlcumu> q = db.VucutOlcumleri
                    .Include(v => v.Uye)
                    .Include(v => v.Antrenor);

                // Belirli bir üye numarası verildiyse yalnızca o üyenin ölçümlerini filtreler.
                if (uyeId.HasValue)
                    q = q.Where(v => v.UyeId == uyeId.Value);

                return q.OrderByDescending(v => v.OlcumTarihi).ToList();
            }
        }

        // Yeni vücut ölçümünü doğrular, BKİ ve BMR değerlerini hesaplayıp veritabanına kaydeder.
        public IslemSonucu<VucutOlcumu> OlcumEkle(VucutOlcumu olcum)
        {
            // Ölçüm doğrulama, hesaplama ve kayıt sürecini hata yakalama bloğunda yürütür.
            try
            {
                // Ölçüm değerlerini doğrular ve hata varsa istisna fırlatır.
                var hatalar = olcum.Dogrula();
                if (hatalar.Any()) throw new DogrulamaException(hatalar);

                // İlgili üyeyi bulur, sağlık metriklerini hesaplatır ve ölçümü kaydeder.
                using (var db = new GymDbContext())
                {
                    var uye = db.Uyeler.Find(olcum.UyeId);
                    // Ölçüm girilmek istenen üye bulunamazsa iş kuralı hatası fırlatır.
                    if (uye == null) throw new GymDomainException("Üye bulunamadı.");

                    olcum.MetrikleriHesapla(uye.Yas, uye.Cinsiyet);
                    db.VucutOlcumleri.Add(olcum);
                    db.SaveChanges();
                    return IslemSonucu<VucutOlcumu>.Basarili(olcum, $"Ölçüm kaydedildi (BKİ: {olcum.Bki:N2} - {olcum.BkiKategori}, BMR: {olcum.Bmr:N0} kcal).");
                }
            }
            // Doğrulama veya iş kuralı hatalarını doğrudan döndürür.
            catch (GymDomainException ex) { return IslemSonucu<VucutOlcumu>.Hatali(ex.Message); }
            // Beklenmeyen hataları loglar ve hata sonucu döndürür.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(OlcumService), ex);
                return IslemSonucu<VucutOlcumu>.Hatali("Ölçüm eklenemedi: " + ex.Message);
            }
        }

        // Seçilen vücut ölçümü kaydını veritabanından siler.
        public IslemSonucu<bool> OlcumSil(int olcumId)
        {
            // Ölçüm silme işlemini hata kontrolü altında gerçekleştirir.
            try
            {
                // Belirtilen numaralı ölçümü bulup veritabanından siler.
                using (var db = new GymDbContext())
                {
                    var o = db.VucutOlcumleri.Find(olcumId);
                    // Ölçüm kaydı bulunamazsa hata sonucu döndürür.
                    if (o == null) return IslemSonucu<bool>.Hatali("Ölçüm bulunamadı.");
                    db.VucutOlcumleri.Remove(o);
                    db.SaveChanges();
                    return IslemSonucu<bool>.Basarili(true, "Ölçüm silindi.");
                }
            }
            // Beklenmeyen hataları loglar ve kullanıcıya bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(OlcumService), ex);
                return IslemSonucu<bool>.Hatali("Ölçüm silinemedi: " + ex.Message);
            }
        }
    }

    // Ana gösterge panelindeki tüm özet kartları ve grafik verilerini hesaplayan servis sınıfıdır.
    public class DashboardService : IDashboardService
    {
        // Süresi dolmuş üyelikleri güncellemek için kullanılan üyelik servisidir.
        private readonly IUyelikService _uyelikService;

        // Üyelik servisini dışarıdan alır veya verilmezse varsayılan örneğini oluşturur.
        public DashboardService(IUyelikService uyelikService = null)
        {
            _uyelikService = uyelikService ?? new UyelikService();
        }

        // Üye sayıları, gelirler, doluluk oranı ve grafik serilerini hesaplayıp özet DTO döndürür.
        public DashboardOzetDto OzetGetir()
        {
            // Hesaplama öncesinde süresi dolan üyelikleri günceller ve tarih referanslarını hazırlar.
            _uyelikService.SuresiDolanlariGuncelle();
            var tr = new CultureInfo("tr-TR");
            var bugun = DateTime.Today;
            var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);

            // Veritabanından üyelik, ödeme ve son yedi günlük giriş verilerini okuyup istatistikleri üretir.
            using (var db = new GymDbContext())
            {
                // Özet hesaplamalarında kullanılacak temel listeleri veritabanından çeker.
                var uyelikler = db.Uyelikler.Include(u => u.Uye).Include(u => u.Paket).ToList();
                var odemeler = db.Odemeler.ToList();
                var girisler = db.GirisCikisKayitlari.Where(g => g.GirisZamani >= bugun.AddDays(-7)).ToList();

                // Aktif üyelikleri ayırır ve bitmesine 10 gün veya daha az kalanları listeler.
                var aktifler = uyelikler.Where(u => u.Durum == UyelikDurumu.Aktif).ToList();
                var yaklasanlar = aktifler
                    .Where(u => u.KalanGun <= 10)
                    .OrderBy(u => u.BitisTarihi)
                    .Select(u => new YaklasanUyelikDto
                    {
                        UyelikId = u.Id,
                        UyeId = u.UyeId,
                        UyeKodu = u.Uye?.UyeKodu,
                        UyeAdSoyad = u.Uye?.AdSoyad,
                        Telefon = u.Uye?.Telefon,
                        PaketAdi = u.Paket?.PaketAdi,
                        BitisTarihi = u.BitisTarihi,
                        KalanGun = u.KalanGun
                    })
                    .ToList();

                // Şu an salonda bulunan kişi sayısını ve toplam kayıtlı üye sayısını hesaplar.
                var suAnSalonda = db.GirisCikisKayitlari.Count(g => g.CikisZamani == null);
                var toplamUye = db.Uyeler.Count();

                // Son 6 ayın her biri için toplam ödeme tutarını hesaplayarak gelir grafiği serisini kurar.
                var aylikGelirler = new List<AylikGelirDto>();
                for (int i = 5; i >= 0; i--)
                {
                    var hedefAy = ayBasi.AddMonths(-i);
                    var sonrakiAy = hedefAy.AddMonths(1);
                    decimal tutar = odemeler
                        .Where(o => o.OdemeTarihi >= hedefAy && o.OdemeTarihi < sonrakiAy)
                        .Sum(o => o.Tutar);

                    aylikGelirler.Add(new AylikGelirDto
                    {
                        AyEtiketi = hedefAy.ToString("MMM yyyy", tr),
                        Tutar = tutar
                    });
                }

                // Üyelikleri paket adına göre gruplayarak pasta grafiği için dağılım listesi oluşturur.
                var paketDagilimi = uyelikler
                    .Where(u => u.Paket != null)
                    .GroupBy(u => u.Paket.PaketAdi)
                    .Select(g => new PaketDagilimDto { PaketAdi = g.Key, UyeSayisi = g.Count() })
                    .OrderByDescending(x => x.UyeSayisi)
                    .ToList();

                // Son 7 günün her biri için toplam salon giriş sayısını hesaplayarak yoğunluk serisini kurar.
                var gunlukYogunluk = new List<GunlukYogunlukDto>();
                for (int i = 6; i >= 0; i--)
                {
                    var gun = bugun.AddDays(-i);
                    int adet = girisler.Count(g => g.GirisZamani.Date == gun);
                    gunlukYogunluk.Add(new GunlukYogunlukDto
                    {
                        GunEtiketi = gun.ToString("dd MMM", tr),
                        GirisSayisi = adet
                    });
                }

                // Varsayılan 50 kişilik anlık kapasiteye göre salonun yüzde doluluk oranını hesaplar.
                double doluluk = Math.Min(100.0, Math.Round((suAnSalonda / 50.0) * 100.0, 1));

                // Tüm hesaplanan metrik ve grafik listelerini tek bir gösterge paneli özetinde döndürür.
                return new DashboardOzetDto
                {
                    ToplamUyeSayisi = toplamUye,
                    AktifUyelikSayisi = aktifler.Count,
                    DondurulmusUyelikSayisi = uyelikler.Count(u => u.Durum == UyelikDurumu.Dondurulmus),
                    YaklasanBitimSayisi = yaklasanlar.Count,
                    BugunkuGirisSayisi = girisler.Count(g => g.GirisZamani.Date == bugun),
                    SuAnSalondaSayisi = suAnSalonda,
                    BuAykiGelir = odemeler.Where(o => o.OdemeTarihi >= ayBasi).Sum(o => o.Tutar),
                    ToplamGelir = odemeler.Sum(o => o.Tutar),
                    SalonDolulukOrani = doluluk,
                    AylikGelirler = aylikGelirler,
                    PaketDagilimi = paketDagilimi,
                    Son7GunGirisler = gunlukYogunluk,
                    YaklasanUyelikler = yaklasanlar
                };
            }
        }
    }
}
