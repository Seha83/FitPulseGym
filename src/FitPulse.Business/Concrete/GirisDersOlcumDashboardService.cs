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
    // Turnike giriş-çıkış işlemlerini ve anlık salondaki üyeleri takip ettiğimiz servis.
    public class GirisCikisService : IGirisCikisService
    {
        // Son belirli gündeki turnike giriş-çıkış geçmişini listelediğimiz metot.
        public List<GirisCikisKaydi> SonKayitlariGetir(int gun = 30)
        {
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

        // Çıkış yapmamış, yani şu an salonda bulunan üyeleri listelediğimiz metot.
        public List<GirisCikisKaydi> SuAnSalondakileriGetir()
        {
            using (var db = new GymDbContext())
            {
                return db.GirisCikisKayitlari
                    .Include(g => g.Uye)
                    .Where(g => g.CikisZamani == null)
                    .OrderByDescending(g => g.GirisZamani)
                    .ToList();
            }
        }

        // Turnike girişinde üyenin aktif üyeliğini kontrol edip içeri aldığımız metot.
        public IslemSonucu<GirisCikisKaydi> GirisYap(int uyeId, string not = "")
        {
            try
            {
                using (var db = new GymDbContext())
                {
                    var uye = db.Uyeler.Include(u => u.Uyelikler).FirstOrDefault(u => u.Id == uyeId);
                    if (uye == null) throw new GymDomainException("Üye bulunamadı.");

                    var acikKayit = db.GirisCikisKayitlari.FirstOrDefault(g => g.UyeId == uyeId && g.CikisZamani == null);
                    if (acikKayit != null)
                        throw new UyelikGecersizException($"{uye.AdSoyad} şu anda zaten salonda görünüyor (Giriş: {acikKayit.GirisZamani:HH:mm}).");

                    // Turnike girişinde süresi dolmuş veya dondurulmuş üyeyi engellediğimiz kontrol.
                    var sonUyelik = uye.Uyelikler.OrderByDescending(u => u.BitisTarihi).FirstOrDefault();
                    if (sonUyelik == null)
                        throw new UyelikGecersizException($"{uye.AdSoyad} için tanımlı bir üyelik bulunmamaktadır. Giriş reddedildi!");

                    sonUyelik.DurumGuncelle();
                    if (sonUyelik.Durum == UyelikDurumu.Dondurulmus)
                        throw new UyelikGecersizException($"{uye.AdSoyad} adlı üyenin üyeliği DONDURULMUŞ durumda. Giriş yapılamaz.");

                    if (sonUyelik.Durum != UyelikDurumu.Aktif || sonUyelik.BitisTarihi.Date < DateTime.Today)
                    {
                        db.SaveChanges();
                        throw new UyelikGecersizException($"{uye.AdSoyad} adlı üyenin üyelik süresi dolmuştur (Bitiş: {sonUyelik.BitisTarihi:dd.MM.yyyy}). Lütfen yenileme yapın.");
                    }

                    // Kontrollerden geçen üye için giriş kaydı oluşturup kalan günü bildirdiğimiz blok.
                    var kayit = new GirisCikisKaydi
                    {
                        UyeId = uyeId,
                        GirisZamani = DateTime.Now,
                        TurnikeNotu = string.IsNullOrWhiteSpace(not) ? "Turnike girişi onaylandı" : not.Trim()
                    };
                    db.GirisCikisKayitlari.Add(kayit);
                    db.SaveChanges();

                    string uyari = sonUyelik.KalanGun <= 7
                        ? $" DİKKAT: Üyeliğin bitmesine {sonUyelik.KalanGun} gün kaldı!"
                        : $" (Kalan süre: {sonUyelik.KalanGun} gün)";

                    return IslemSonucu<GirisCikisKaydi>.Basarili(kayit, $"Giriş onaylandı: {uye.AdSoyad}.{uyari}");
                }
            }
            catch (GymDomainException ex) { return IslemSonucu<GirisCikisKaydi>.Hatali(ex.Message); }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(GirisCikisService), ex);
                return IslemSonucu<GirisCikisKaydi>.Hatali("Giriş kaydedilemedi: " + ex.Message);
            }
        }

        // Salondaki üyenin çıkış saatini kaydedip içeride kaldığı süreyi hesapladığımız metot.
        public IslemSonucu<GirisCikisKaydi> CikisYap(int uyeId)
        {
            try
            {
                using (var db = new GymDbContext())
                {
                    var kayit = db.GirisCikisKayitlari
                        .Include(g => g.Uye)
                        .FirstOrDefault(g => g.UyeId == uyeId && g.CikisZamani == null);

                    if (kayit == null)
                        return IslemSonucu<GirisCikisKaydi>.Hatali("Bu üye için açık bir giriş kaydı bulunamadı.");

                    kayit.CikisZamani = DateTime.Now;
                    db.SaveChanges();
                    return IslemSonucu<GirisCikisKaydi>.Basarili(kayit, $"Çıkış kaydedildi: {kayit.Uye?.AdSoyad} (Salonda kalma: {kayit.IcerideKalmaDakika} dk).");
                }
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(GirisCikisService), ex);
                return IslemSonucu<GirisCikisKaydi>.Hatali("Çıkış kaydedilemedi: " + ex.Message);
            }
        }
    }

    // Grup dersleri takvimini ve üye ders kayıtlarını yönettiğimiz servis.
    public class DersService : IDersService
    {
        // Grup derslerini antrenör ve kayıtlı üyelerle birlikte listelediğimiz metot.
        public List<GrupDersi> TumDersleriGetir()
        {
            using (var db = new GymDbContext())
            {
                return db.GrupDersleri
                    .Include(d => d.Antrenor)
                    .Include(d => d.Kayitlar).ThenInclude(k => k.Uye)
                    .OrderBy(d => d.BaslangicZamani)
                    .ToList();
            }
        }

        // Yeni grup dersini doğrulayıp takvime eklediğimiz metot.
        public IslemSonucu<GrupDersi> DersEkle(GrupDersi ders)
        {
            try
            {
                var hatalar = ders.Dogrula();
                if (hatalar.Any()) throw new DogrulamaException(hatalar);

                using (var db = new GymDbContext())
                {
                    db.GrupDersleri.Add(ders);
                    db.SaveChanges();
                    return IslemSonucu<GrupDersi>.Basarili(ders, "Grup dersi takvime eklendi.");
                }
            }
            catch (GymDomainException ex) { return IslemSonucu<GrupDersi>.Hatali(ex.Message); }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(DersService), ex);
                return IslemSonucu<GrupDersi>.Hatali("Ders eklenemedi: " + ex.Message);
            }
        }

        // Seçili grup dersini takvimden kaldırdığımız metot.
        public IslemSonucu<bool> DersSil(int dersId)
        {
            try
            {
                using (var db = new GymDbContext())
                {
                    var d = db.GrupDersleri.Find(dersId);
                    if (d == null) return IslemSonucu<bool>.Hatali("Ders bulunamadı.");
                    db.GrupDersleri.Remove(d);
                    db.SaveChanges();
                    return IslemSonucu<bool>.Basarili(true, "Ders silindi.");
                }
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(DersService), ex);
                return IslemSonucu<bool>.Hatali("Ders silinemedi: " + ex.Message);
            }
        }

        // Ders kontenjanı dolmadıysa üyeyi grup dersine kaydettiğimiz metot.
        public IslemSonucu<DersKaydi> UyeyiDerseKaydet(int dersId, int uyeId)
        {
            try
            {
                using (var db = new GymDbContext())
                {
                    var ders = db.GrupDersleri.Include(d => d.Kayitlar).FirstOrDefault(d => d.Id == dersId);
                    if (ders == null) throw new GymDomainException("Ders bulunamadı.");

                    if (ders.Kayitlar.Any(k => k.UyeId == uyeId))
                        throw new GymDomainException("Bu üye derse zaten kayıtlı.");

                    if (ders.Kayitlar.Count >= ders.Kontenjan)
                        throw new KontenjanDoluException($"'{ders.DersAdi}' dersinin kontenjanı ({ders.Kontenjan}) tamamen dolmuştur.");

                    var kayit = new DersKaydi { GrupDersiId = dersId, UyeId = uyeId, KayitTarihi = DateTime.Now };
                    db.DersKayitlari.Add(kayit);
                    db.SaveChanges();
                    return IslemSonucu<DersKaydi>.Basarili(kayit, "Üye derse başarıyla kaydedildi.");
                }
            }
            catch (GymDomainException ex) { return IslemSonucu<DersKaydi>.Hatali(ex.Message); }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(DersService), ex);
                return IslemSonucu<DersKaydi>.Hatali("Ders kaydı yapılamadı: " + ex.Message);
            }
        }

        // Üyenin grup dersi kaydını iptal ettiğimiz metot.
        public IslemSonucu<bool> DersKaydiSil(int dersKaydiId)
        {
            try
            {
                using (var db = new GymDbContext())
                {
                    var k = db.DersKayitlari.Find(dersKaydiId);
                    if (k == null) return IslemSonucu<bool>.Hatali("Ders kaydı bulunamadı.");
                    db.DersKayitlari.Remove(k);
                    db.SaveChanges();
                    return IslemSonucu<bool>.Basarili(true, "Üye dersten çıkarıldı.");
                }
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(DersService), ex);
                return IslemSonucu<bool>.Hatali("Kayıt silinemedi: " + ex.Message);
            }
        }
    }

    // Üyelerin vücut ölçümü kayıtlarını ve BKİ/BMR hesaplamalarını yönettiğimiz servis.
    public class OlcumService : IOlcumService
    {
        // Tüm üyelerin veya seçili üyenin vücut ölçümlerini tarih sırasıyla getirdiğimiz metot.
        public List<VucutOlcumu> TumOlcumleriGetir(int? uyeId = null)
        {
            using (var db = new GymDbContext())
            {
                IQueryable<VucutOlcumu> q = db.VucutOlcumleri
                    .Include(v => v.Uye)
                    .Include(v => v.Antrenor);

                if (uyeId.HasValue)
                    q = q.Where(v => v.UyeId == uyeId.Value);

                return q.OrderByDescending(v => v.OlcumTarihi).ToList();
            }
        }

        // Üyenin boy ve kilosundan BKİ ile BMR değerlerini hesaplayıp ölçümü kaydettiğimiz metot.
        public IslemSonucu<VucutOlcumu> OlcumEkle(VucutOlcumu olcum)
        {
            try
            {
                var hatalar = olcum.Dogrula();
                if (hatalar.Any()) throw new DogrulamaException(hatalar);

                using (var db = new GymDbContext())
                {
                    var uye = db.Uyeler.Find(olcum.UyeId);
                    if (uye == null) throw new GymDomainException("Üye bulunamadı.");

                    olcum.MetrikleriHesapla(uye.Yas, uye.Cinsiyet);
                    db.VucutOlcumleri.Add(olcum);
                    db.SaveChanges();
                    return IslemSonucu<VucutOlcumu>.Basarili(olcum, $"Ölçüm kaydedildi (BKİ: {olcum.Bki:N2} - {olcum.BkiKategori}, BMR: {olcum.Bmr:N0} kcal).");
                }
            }
            catch (GymDomainException ex) { return IslemSonucu<VucutOlcumu>.Hatali(ex.Message); }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(OlcumService), ex);
                return IslemSonucu<VucutOlcumu>.Hatali("Ölçüm eklenemedi: " + ex.Message);
            }
        }

        // Seçili vücut ölçümü kaydını veritabanından sildiğimiz metot.
        public IslemSonucu<bool> OlcumSil(int olcumId)
        {
            try
            {
                using (var db = new GymDbContext())
                {
                    var o = db.VucutOlcumleri.Find(olcumId);
                    if (o == null) return IslemSonucu<bool>.Hatali("Ölçüm bulunamadı.");
                    db.VucutOlcumleri.Remove(o);
                    db.SaveChanges();
                    return IslemSonucu<bool>.Basarili(true, "Ölçüm silindi.");
                }
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(OlcumService), ex);
                return IslemSonucu<bool>.Hatali("Ölçüm silinemedi: " + ex.Message);
            }
        }
    }

    // Ana ekrandaki özet kartları, grafikleri ve doluluk oranını hesapladığımız servis.
    public class DashboardService : IDashboardService
    {
        private readonly IUyelikService _uyelikService;

        public DashboardService(IUyelikService uyelikService = null)
        {
            _uyelikService = uyelikService ?? new UyelikService();
        }

        // Dashboard ekranındaki tüm istatistik ve grafik verilerini tek seferde hazırladığımız metot.
        public DashboardOzetDto OzetGetir()
        {
            _uyelikService.SuresiDolanlariGuncelle();
            var tr = new CultureInfo("tr-TR");
            var bugun = DateTime.Today;
            var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);

            using (var db = new GymDbContext())
            {
                var uyelikler = db.Uyelikler.Include(u => u.Uye).Include(u => u.Paket).ToList();
                var odemeler = db.Odemeler.ToList();
                var girisler = db.GirisCikisKayitlari.Where(g => g.GirisZamani >= bugun.AddDays(-7)).ToList();

                // Aktif üyelikleri ve bitimine 10 gün kalan üyeleri çıkardığımız blok.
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

                var suAnSalonda = db.GirisCikisKayitlari.Count(g => g.CikisZamani == null);
                var toplamUye = db.Uyeler.Count();

                // Son 6 aylık gelir grafiği verilerini hesapladığımız kısım.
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

                // Paketlere göre üye dağılımını pasta grafiği için grupladığımız blok.
                var paketDagilimi = uyelikler
                    .Where(u => u.Paket != null)
                    .GroupBy(u => u.Paket.PaketAdi)
                    .Select(g => new PaketDagilimDto { PaketAdi = g.Key, UyeSayisi = g.Count() })
                    .OrderByDescending(x => x.UyeSayisi)
                    .ToList();

                // Son 7 günün turnike giriş yoğunluğunu çıkardığımız blok.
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

                // Anlık salon doluluk yüzdesini hesaplayıp özet paketi döndürdüğümüz kısım.
                double doluluk = Math.Min(100.0, Math.Round((suAnSalonda / 50.0) * 100.0, 1));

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
