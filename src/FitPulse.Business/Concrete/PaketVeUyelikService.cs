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
    // Üyelik paketlerini (Standart, VIP, Öğrenci, Kurumsal) yönettiğimiz servis.
    public class PaketService : IPaketService
    {
        // Tüm üyelik paketlerini taban fiyat sırasına göre listelediğimiz metot.
        public List<UyelikPaketi> TumPaketleriGetir()
        {
            using (var db = new GymDbContext())
            {
                return db.UyelikPaketleri.ToList().OrderBy(p => p.TabanFiyat).ToList();
            }
        }

        // Aynı isimde paket yoksa yeni üyelik paketini kaydettiğimiz metot.
        public IslemSonucu<UyelikPaketi> Ekle(UyelikPaketi paket)
        {
            try
            {
                var hatalar = paket.Dogrula();
                if (hatalar.Any()) throw new DogrulamaException(hatalar);

                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    var repo = uow.Repository<UyelikPaketi>();
                    if (repo.VarMi(p => p.PaketAdi.ToLower() == paket.PaketAdi.ToLower()))
                        throw new GymDomainException("Bu isimde bir üyelik paketi zaten mevcut.");

                    repo.Ekle(paket);
                    uow.Kaydet();
                    return IslemSonucu<UyelikPaketi>.Basarili(paket, "Üyelik paketi eklendi.");
                }
            }
            catch (GymDomainException ex) { return IslemSonucu<UyelikPaketi>.Hatali(ex.Message); }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(PaketService), ex);
                return IslemSonucu<UyelikPaketi>.Hatali("Paket eklenemedi: " + ex.Message);
            }
        }

        // Mevcut paketin fiyat, süre ve dondurma hakkı bilgilerini güncellediğimiz metot.
        public IslemSonucu<UyelikPaketi> Guncelle(UyelikPaketi paket)
        {
            try
            {
                var hatalar = paket.Dogrula();
                if (hatalar.Any()) throw new DogrulamaException(hatalar);

                using (var uow = new UnitOfWork(new GymDbContext()))
                {
                    var repo = uow.Repository<UyelikPaketi>();
                    var mevcut = repo.IdIleGetir(paket.Id);
                    if (mevcut == null) return IslemSonucu<UyelikPaketi>.Hatali("Paket bulunamadı.");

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
            catch (GymDomainException ex) { return IslemSonucu<UyelikPaketi>.Hatali(ex.Message); }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(PaketService), ex);
                return IslemSonucu<UyelikPaketi>.Hatali("Paket güncellenemedi: " + ex.Message);
            }
        }

        // Hiçbir üyeye tanımlı olmayan paketi veritabanından sildiğimiz metot.
        public IslemSonucu<bool> Sil(int paketId)
        {
            try
            {
                using (var db = new GymDbContext())
                {
                    var paket = db.UyelikPaketleri.Include(p => p.Uyelikler).FirstOrDefault(p => p.Id == paketId);
                    if (paket == null) return IslemSonucu<bool>.Hatali("Paket bulunamadı.");
                    if (paket.Uyelikler.Any())
                        return IslemSonucu<bool>.Hatali("Bu pakete bağlı üyelik kayıtları olduğundan silinemez.");

                    db.UyelikPaketleri.Remove(paket);
                    db.SaveChanges();
                    return IslemSonucu<bool>.Basarili(true, "Paket silindi.");
                }
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(PaketService), ex);
                return IslemSonucu<bool>.Hatali("Paket silinemedi: " + ex.Message);
            }
        }
    }

    // Üyelik başlatma, dondurma, yenileme ve iptal iş kurallarını yönettiğimiz servis.
    public class UyelikService : IUyelikService
    {
        // Bitiş tarihi geçen aktif üyeliklerin durumunu otomatik olarak Süresi Dolmuş yaptığımız metot.
        public void SuresiDolanlariGuncelle()
        {
            using (var db = new GymDbContext())
            {
                var aktifler = db.Uyelikler.Where(u => u.Durum == UyelikDurumu.Aktif).ToList();
                bool degisti = false;
                foreach (var uyelik in aktifler)
                {
                    var eski = uyelik.Durum;
                    uyelik.DurumGuncelle();
                    if (uyelik.Durum != eski) degisti = true;
                }
                if (degisti) db.SaveChanges();
            }
        }

        // Tüm üyelikleri üye, paket ve dondurma bilgileriyle listelediğimiz metot.
        public List<Uyelik> TumUyelikleriGetir()
        {
            SuresiDolanlariGuncelle();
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

        // Seçili bir üyenin geçmiş ve güncel tüm üyeliklerini getirdiğimiz metot.
        public List<Uyelik> UyeUyelikleriniGetir(int uyeId)
        {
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

        // Üyenin şu an geçerli olan aktif veya dondurulmuş son üyeliğini getirdiğimiz metot.
        public Uyelik AktifUyelikGetir(int uyeId)
        {
            SuresiDolanlariGuncelle();
            using (var db = new GymDbContext())
            {
                return db.Uyelikler
                    .Include(u => u.Paket)
                    .Where(u => u.UyeId == uyeId && (u.Durum == UyelikDurumu.Aktif || u.Durum == UyelikDurumu.Dondurulmus))
                    .OrderByDescending(u => u.BitisTarihi)
                    .FirstOrDefault();
            }
        }

        // Seçilen pakete göre indirim hesaplayıp üyeliği ve ilk ödeme makbuzunu oluşturduğumuz metot.
        public IslemSonucu<Uyelik> UyelikBaslat(int uyeId, int paketId, DateTime baslangicTarihi, OdemeYontemi odemeYontemi, int? personelId, string notlar = "")
        {
            try
            {
                using (var db = new GymDbContext())
                {
                    var uye = db.Uyeler.Find(uyeId);
                    if (uye == null) throw new GymDomainException("Seçilen üye bulunamadı.");

                    var paket = db.UyelikPaketleri.Find(paketId);
                    if (paket == null) throw new GymDomainException("Seçilen üyelik paketi bulunamadı.");

                    // OOP - Çok Biçimlilik: Paket kategorisine göre fiyat ve indirim stratejisini seçtiğimiz blok.
                    IUyelikFiyatStratejisi strateji = UyelikStratejiFabrikasi.Olustur(paket.Kategori);
                    decimal netTutar = strateji.NetTutarHesapla(paket.TabanFiyat);
                    decimal indirimYuzde = strateji.IndirimOraniGetir() * 100m;
                    int maxDondurma = Math.Max(paket.MaxDondurmaGunu, strateji.VarsayilanMaxDondurmaGunuGetir());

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

                    // Başlatılan üyelik için otomatik makbuz numarasıyla ilk tahsilatı kaydettiğimiz kısım.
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
            catch (GymDomainException ex) { return IslemSonucu<Uyelik>.Hatali(ex.Message); }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyelikService), ex);
                return IslemSonucu<Uyelik>.Hatali("Üyelik başlatılamadı: " + ex.Message);
            }
        }

        // OOP - Kapsülleme: Üyeliği dondurup bitiş tarihini otomatik uzattığımız metot.
        public IslemSonucu<Uyelik> UyelikDondur(int uyelikId, int gunSayisi, string neden)
        {
            try
            {
                using (var db = new GymDbContext())
                {
                    var uyelik = db.Uyelikler.Include(u => u.Dondurmalar).FirstOrDefault(u => u.Id == uyelikId);
                    if (uyelik == null) throw new UyelikGecersizException("Üyelik kaydı bulunamadı.");

                    uyelik.Dondur(gunSayisi, neden);
                    db.SaveChanges();
                    return IslemSonucu<Uyelik>.Basarili(uyelik, $"Üyelik {gunSayisi} gün donduruldu. Yeni bitiş tarihi: {uyelik.BitisTarihi:dd.MM.yyyy}");
                }
            }
            catch (Exception ex) when (ex is GymDomainException || ex is InvalidOperationException || ex is ArgumentOutOfRangeException)
            {
                return IslemSonucu<Uyelik>.Hatali(ex.Message);
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyelikService), ex);
                return IslemSonucu<Uyelik>.Hatali("Üyelik dondurulamadı: " + ex.Message);
            }
        }

        // Dondurulmuş bir üyeliği tekrar aktif duruma getirdiğimiz metot.
        public IslemSonucu<Uyelik> UyelikAktiflestir(int uyelikId)
        {
            try
            {
                using (var db = new GymDbContext())
                {
                    var uyelik = db.Uyelikler.Find(uyelikId);
                    if (uyelik == null) throw new UyelikGecersizException("Üyelik kaydı bulunamadı.");

                    uyelik.Aktiflestir();
                    db.SaveChanges();
                    return IslemSonucu<Uyelik>.Basarili(uyelik, "Üyelik yeniden aktifleştirildi.");
                }
            }
            catch (Exception ex) when (ex is GymDomainException || ex is InvalidOperationException)
            {
                return IslemSonucu<Uyelik>.Hatali(ex.Message);
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyelikService), ex);
                return IslemSonucu<Uyelik>.Hatali("Üyelik aktifleştirilemedi: " + ex.Message);
            }
        }

        // Üyeliğe ek gün tanımlayıp varsa yenileme ödemesini kaydettiğimiz metot.
        public IslemSonucu<Uyelik> UyelikYenile(int uyelikId, int ekGun, decimal ekTutar, OdemeYontemi odemeYontemi, int? personelId)
        {
            try
            {
                using (var db = new GymDbContext())
                {
                    var uyelik = db.Uyelikler.Include(u => u.Paket).FirstOrDefault(u => u.Id == uyelikId);
                    if (uyelik == null) throw new UyelikGecersizException("Üyelik kaydı bulunamadı.");

                    uyelik.Yenile(ekGun, ekTutar);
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
            catch (Exception ex) when (ex is GymDomainException || ex is ArgumentOutOfRangeException)
            {
                return IslemSonucu<Uyelik>.Hatali(ex.Message);
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyelikService), ex);
                return IslemSonucu<Uyelik>.Hatali("Üyelik yenilenemedi: " + ex.Message);
            }
        }

        // Üyeliği neden belirterek iptal durumuna çektiğimiz metot.
        public IslemSonucu<bool> UyelikIptalEt(int uyelikId, string neden)
        {
            try
            {
                using (var db = new GymDbContext())
                {
                    var uyelik = db.Uyelikler.Find(uyelikId);
                    if (uyelik == null) return IslemSonucu<bool>.Hatali("Üyelik bulunamadı.");

                    uyelik.IptalEt(neden);
                    db.SaveChanges();
                    return IslemSonucu<bool>.Basarili(true, "Üyelik iptal edildi.");
                }
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(UyelikService), ex);
                return IslemSonucu<bool>.Hatali("Üyelik iptal edilemedi: " + ex.Message);
            }
        }
    }

    // Üyelerden alınan ödemeleri ve tahsilat geçmişini yönettiğimiz servis.
    public class OdemeService : IOdemeService
    {
        // Ödemeleri tarih aralığı ve ödeme yöntemine göre filtreleyip listelediğimiz metot.
        public List<Odeme> TumOdemeleriGetir(DateTime? baslangic = null, DateTime? bitis = null, OdemeYontemi? yontem = null)
        {
            using (var db = new GymDbContext())
            {
                IQueryable<Odeme> query = db.Odemeler
                    .Include(o => o.Uye)
                    .Include(o => o.Uyelik).ThenInclude(u => u.Paket)
                    .Include(o => o.Personel);

                if (baslangic.HasValue)
                    query = query.Where(o => o.OdemeTarihi >= baslangic.Value.Date);
                if (bitis.HasValue)
                    query = query.Where(o => o.OdemeTarihi < bitis.Value.Date.AddDays(1));
                if (yontem.HasValue)
                    query = query.Where(o => o.OdemeYontemi == yontem.Value);

                return query.OrderByDescending(o => o.OdemeTarihi).ToList();
            }
        }

        // PDF makbuz yazdırmak için tek bir ödemeyi tüm detaylarıyla getirdiğimiz metot.
        public Odeme IdIleDetayliGetir(int odemeId)
        {
            using (var db = new GymDbContext())
            {
                return db.Odemeler
                    .Include(o => o.Uye)
                    .Include(o => o.Uyelik).ThenInclude(u => u.Paket)
                    .Include(o => o.Personel)
                    .FirstOrDefault(o => o.Id == odemeId);
            }
        }

        // Otomatik makbuz numarası vererek yeni tahsilat kaydı eklediğimiz metot.
        public IslemSonucu<Odeme> OdemeEkle(Odeme odeme)
        {
            try
            {
                var hatalar = odeme.Dogrula();
                if (hatalar.Any()) throw new DogrulamaException(hatalar);

                using (var db = new GymDbContext())
                {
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
            catch (GymDomainException ex) { return IslemSonucu<Odeme>.Hatali(ex.Message); }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(OdemeService), ex);
                return IslemSonucu<Odeme>.Hatali("Ödeme kaydedilemedi: " + ex.Message);
            }
        }

        // Seçili ödeme kaydını veritabanından sildiğimiz metot.
        public IslemSonucu<bool> OdemeSil(int odemeId)
        {
            try
            {
                using (var db = new GymDbContext())
                {
                    var o = db.Odemeler.Find(odemeId);
                    if (o == null) return IslemSonucu<bool>.Hatali("Ödeme kaydı bulunamadı.");
                    db.Odemeler.Remove(o);
                    db.SaveChanges();
                    return IslemSonucu<bool>.Basarili(true, "Ödeme kaydı silindi.");
                }
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(OdemeService), ex);
                return IslemSonucu<bool>.Hatali("Ödeme silinemedi: " + ex.Message);
            }
        }
    }
}
