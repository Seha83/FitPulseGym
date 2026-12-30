using System;
using System.Collections.Generic;
using System.Linq;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.Enums;

namespace FitPulse.DataAccess.Context
{
    // Veritabanını ilk açılışta oluşturan ve örnek demo verileriyle dolduran başlangıç sınıfıdır.
    public static class DatabaseSeeder
    {
        // Veritabanı tablolarını hazırlar ve boşsa tüm demo kayıtlarını veritabanına ekler.
        public static void BaslatVeTohumla(bool zorlaSifirla = false)
        {
            // Veritabanı işlemlerini güvenli bir bağlantı kapsamı içinde başlatır.
            using (var db = new GymDbContext())
            {
                // Zorla sıfırlama istenmişse mevcut veritabanı dosyasını siler.
                if (zorlaSifirla)
                {
                    db.Database.EnsureDeleted();
                }

                // Veritabanı ve tablolar mevcut değilse otomatik olarak oluşturur.
                db.Database.EnsureCreated();

                // Veritabanında zaten personel kaydı varsa demo verileri tekrar eklemeden çıkar.
                if (db.Personeller.Any())
                    return;

                // Tekrarlanabilir örnek veriler üretmek için sabit tohumlu rastgele sayı üreteci ve bugünün tarihini hazırlar.
                var rnd = new Random(202612);
                var bugun = DateTime.Today;

                // Yönetici, resepsiyon ve antrenör hesapları için şifreleri hashleyip başlangıç personellerini ekler.
                var adminAuth = PasswordHasher.HashOlustur("1234");
                var resAuth = PasswordHasher.HashOlustur("1234");
                var antAuth = PasswordHasher.HashOlustur("1234");

                var personeller = new List<Personel>
                {
                    new Personel
                    {
                        Ad = "Ahmet", Soyad = "Yılmaz", TcKimlikNo = "10234567890",
                        Telefon = "0532 100 20 30", Eposta = "admin@fitpulse.com",
                        DogumTarihi = new DateTime(1990, 5, 14), Cinsiyet = Cinsiyet.Erkek,
                        KullaniciAdi = "admin", SifreHash = adminAuth.Hash, SifreSalt = adminAuth.Salt,
                        Rol = KullaniciRolu.Yonetici, GorevTanimi = "Salon İşletme Yöneticisi"
                    },
                    new Personel
                    {
                        Ad = "Zeynep", Soyad = "Kaya", TcKimlikNo = "20345678901",
                        Telefon = "0533 210 30 40", Eposta = "resepsiyon@fitpulse.com",
                        DogumTarihi = new DateTime(1997, 8, 22), Cinsiyet = Cinsiyet.Kadin,
                        KullaniciAdi = "resepsiyon", SifreHash = resAuth.Hash, SifreSalt = resAuth.Salt,
                        Rol = KullaniciRolu.Resepsiyon, GorevTanimi = "Üye İlişkileri ve Ön Büro"
                    },
                    new Personel
                    {
                        Ad = "Emre", Soyad = "Demir", TcKimlikNo = "30456789012",
                        Telefon = "0534 320 40 50", Eposta = "antrenor@fitpulse.com",
                        DogumTarihi = new DateTime(1993, 3, 10), Cinsiyet = Cinsiyet.Erkek,
                        KullaniciAdi = "antrenor", SifreHash = antAuth.Hash, SifreSalt = antAuth.Salt,
                        Rol = KullaniciRolu.Antrenor, GorevTanimi = "Baş Antrenör & PT Koordinatörü"
                    }
                };
                db.Personeller.AddRange(personeller);
                db.SaveChanges();

                // Farklı uzmanlık alanlarına sahip örnek salon antrenörlerini veritabanına kaydeder.
                var antrenorler = new List<Antrenor>
                {
                    new Antrenor
                    {
                        Ad = "Emre", Soyad = "Demir", TcKimlikNo = "30456789012",
                        Telefon = "0534 320 40 50", Eposta = "emre.demir@fitpulse.com",
                        DogumTarihi = new DateTime(1993, 3, 10), Cinsiyet = Cinsiyet.Erkek,
                        UzmanlikAlani = "Hipertrofi & Fonksiyonel Fitness", SertifikaNo = "TVGFBF-3-2041",
                        DeneyimYili = 8, TabanMaas = 34000m, SaatlikPtUcreti = 750m
                    },
                    new Antrenor
                    {
                        Ad = "Selin", Soyad = "Arslan", TcKimlikNo = "41567890123",
                        Telefon = "0535 430 50 60", Eposta = "selin.arslan@fitpulse.com",
                        DogumTarihi = new DateTime(1995, 11, 5), Cinsiyet = Cinsiyet.Kadin,
                        UzmanlikAlani = "Reformer Pilates & Postür", SertifikaNo = "PILATES-PRO-882",
                        DeneyimYili = 6, TabanMaas = 31000m, SaatlikPtUcreti = 700m
                    },
                    new Antrenor
                    {
                        Ad = "Burak", Soyad = "Çelik", TcKimlikNo = "52678901234",
                        Telefon = "0536 540 60 70", Eposta = "burak.celik@fitpulse.com",
                        DogumTarihi = new DateTime(1991, 7, 19), Cinsiyet = Cinsiyet.Erkek,
                        UzmanlikAlani = "CrossFit & Kondisyon", SertifikaNo = "CF-L2-4419",
                        DeneyimYili = 9, TabanMaas = 36000m, SaatlikPtUcreti = 800m
                    },
                    new Antrenor
                    {
                        Ad = "Merve", Soyad = "Şahin", TcKimlikNo = "63789012345",
                        Telefon = "0537 650 70 80", Eposta = "merve.sahin@fitpulse.com",
                        DogumTarihi = new DateTime(1996, 2, 28), Cinsiyet = Cinsiyet.Kadin,
                        UzmanlikAlani = "Yoga & Mobilite / Rehabilitasyon", SertifikaNo = "RYT-500-1190",
                        DeneyimYili = 5, TabanMaas = 29500m, SaatlikPtUcreti = 650m
                    },
                    new Antrenor
                    {
                        Ad = "Kaan", Soyad = "Öztürk", TcKimlikNo = "74890123456",
                        Telefon = "0538 760 80 90", Eposta = "kaan.ozturk@fitpulse.com",
                        DogumTarihi = new DateTime(1992, 9, 12), Cinsiyet = Cinsiyet.Erkek,
                        UzmanlikAlani = "Kickboks & Yağ Yakım Antrenmanı", SertifikaNo = "TKF-2-7731",
                        DeneyimYili = 7, TabanMaas = 32500m, SaatlikPtUcreti = 720m
                    }
                };
                db.Antrenorler.AddRange(antrenorler);
                db.SaveChanges();

                // Standart, öğrenci, VIP ve kurumsal üyelik paketlerini veritabanına ekler.
                var paketler = new List<UyelikPaketi>
                {
                    new UyelikPaketi { PaketAdi = "Standart Aylık", Kategori = PaketKategorisi.Standart, SureGun = 30, TabanFiyat = 1800m, MaxDondurmaGunu = 7, PtSeansHakki = 0, Aciklama = "Sınırsız fitness ve kardiyo alanı kullanımı." },
                    new UyelikPaketi { PaketAdi = "Standart 3 Aylık", Kategori = PaketKategorisi.Standart, SureGun = 90, TabanFiyat = 4800m, MaxDondurmaGunu = 15, PtSeansHakki = 1, Aciklama = "3 aylık standart erişim + 1 ücretsiz ölçüm/PT tanıtımı." },
                    new UyelikPaketi { PaketAdi = "Öğrenci 3 Aylık", Kategori = PaketKategorisi.Ogrenci, SureGun = 90, TabanFiyat = 4200m, MaxDondurmaGunu = 20, PtSeansHakki = 1, Aciklama = "Üniversite öğrencilerine özel %20 indirimli paket." },
                    new UyelikPaketi { PaketAdi = "VIP 6 Aylık + PT", Kategori = PaketKategorisi.Vip, SureGun = 180, TabanFiyat = 11500m, MaxDondurmaGunu = 45, PtSeansHakki = 8, Aciklama = "Tüm grup dersleri, 8 PT seansı, sauna ve öncelikli ölçüm." },
                    new UyelikPaketi { PaketAdi = "VIP Yıllık Platinum", Kategori = PaketKategorisi.Vip, SureGun = 365, TabanFiyat = 21000m, MaxDondurmaGunu = 60, PtSeansHakki = 16, Aciklama = "Tam yıl limitsiz erişim, 16 PT seansı, özel dolap ve AI koç desteği." },
                    new UyelikPaketi { PaketAdi = "Kurumsal 6 Aylık", Kategori = PaketKategorisi.Kurumsal, SureGun = 180, TabanFiyat = 9600m, MaxDondurmaGunu = 30, PtSeansHakki = 4, Aciklama = "Anlaşmalı şirket çalışanlarına özel %15 kurumsal indirim." }
                };
                db.UyelikPaketleri.AddRange(paketler);
                db.SaveChanges();

                // Farklı yaş, hedef ve sağlık profillerine sahip yirmi altı örnek üye taslağını tanımlar.
                var uyeVerileri = new[]
                {
                    ("Eren", "Aydın", Cinsiyet.Erkek, 1999, FitnessHedefi.KasKazanimi, "A Rh+", "Sağlıklı"),
                    ("Elif", "Yıldız", Cinsiyet.Kadin, 2001, FitnessHedefi.KiloVerme, "0 Rh+", "Diz hassasiyeti - düşük etkili kardiyo"),
                    ("Mert", "Korkmaz", Cinsiyet.Erkek, 1995, FitnessHedefi.KondisyonArtirma, "B Rh+", "Sağlıklı"),
                    ("Ayşe", "Aksoy", Cinsiyet.Kadin, 1992, FitnessHedefi.FormKoruma, "AB Rh+", "Bel fıtığı başlangıcı - core güçlendirme"),
                    ("Can", "Polat", Cinsiyet.Erkek, 2002, FitnessHedefi.KasKazanimi, "A Rh-", "Sağlıklı"),
                    ("Buse", "Erdoğan", Cinsiyet.Kadin, 1998, FitnessHedefi.KiloVerme, "0 Rh-", "Tiroid takibi var"),
                    ("Kerem", "Koç", Cinsiyet.Erkek, 1988, FitnessHedefi.KiloVerme, "A Rh+", "Hafif tansiyon - nabız takibi"),
                    ("Defne", "Karaca", Cinsiyet.Kadin, 2003, FitnessHedefi.FormKoruma, "B Rh+", "Sağlıklı"),
                    ("Yusuf", "Güneş", Cinsiyet.Erkek, 1994, FitnessHedefi.KasKazanimi, "0 Rh+", "Sağlıklı"),
                    ("Nazlı", "Doğan", Cinsiyet.Kadin, 1996, FitnessHedefi.Rehabilitasyon, "A Rh+", "Omuz tendon rehabilitasyonu"),
                    ("Onur", "Şimşek", Cinsiyet.Erkek, 1990, FitnessHedefi.KondisyonArtirma, "B Rh-", "Sağlıklı"),
                    ("Sude", "Taş", Cinsiyet.Kadin, 2004, FitnessHedefi.KiloVerme, "0 Rh+", "Sağlıklı"),
                    ("Barış", "Yalçın", Cinsiyet.Erkek, 1985, FitnessHedefi.FormKoruma, "A Rh+", "Sağlıklı"),
                    ("İrem", "Kılıç", Cinsiyet.Kadin, 2000, FitnessHedefi.KasKazanimi, "AB Rh-", "Sağlıklı"),
                    ("Taha", "Bulut", Cinsiyet.Erkek, 2001, FitnessHedefi.KasKazanimi, "0 Rh+", "Sağlıklı"),
                    ("Melisa", "Özkan", Cinsiyet.Kadin, 1997, FitnessHedefi.KiloVerme, "A Rh+", "Sağlıklı"),
                    ("Furkan", "Eren", Cinsiyet.Erkek, 1993, FitnessHedefi.KondisyonArtirma, "B Rh+", "Astım - ısınma uzun tutulmalı"),
                    ("Ceren", "Uçar", Cinsiyet.Kadin, 1999, FitnessHedefi.FormKoruma, "0 Rh+", "Sağlıklı"),
                    ("Alper", "Tunç", Cinsiyet.Erkek, 1989, FitnessHedefi.KiloVerme, "A Rh-", "Sağlıklı"),
                    ("Sıla", "Avcı", Cinsiyet.Kadin, 2002, FitnessHedefi.KondisyonArtirma, "B Rh+", "Sağlıklı"),
                    ("Hakan", "Sezer", Cinsiyet.Erkek, 1983, FitnessHedefi.Rehabilitasyon, "0 Rh+", "Menisküs ameliyatı sonrası"),
                    ("Dilara", "Kurt", Cinsiyet.Kadin, 1995, FitnessHedefi.KiloVerme, "A Rh+", "Sağlıklı"),
                    ("Umut", "Çetin", Cinsiyet.Erkek, 2000, FitnessHedefi.KasKazanimi, "AB Rh+", "Sağlıklı"),
                    ("Ece", "Bozkurt", Cinsiyet.Kadin, 1991, FitnessHedefi.FormKoruma, "0 Rh-", "Sağlıklı"),
                    ("Serkan", "Mutlu", Cinsiyet.Erkek, 1987, FitnessHedefi.KiloVerme, "A Rh+", "Sağlıklı"),
                    ("Gizem", "Acar", Cinsiyet.Kadin, 1998, FitnessHedefi.KondisyonArtirma, "B Rh+", "Sağlıklı")
                };

                // Her taslak kayıttan benzersiz üye kodu, kimlik numarası ve iletişim bilgilerine sahip üye nesnesi üretir.
                var uyeler = new List<Uye>();
                for (int i = 0; i < uyeVerileri.Length; i++)
                {
                    var d = uyeVerileri[i];
                    uyeler.Add(new Uye
                    {
                        UyeKodu = $"FP-2026-{(i + 1):D4}",
                        Ad = d.Item1,
                        Soyad = d.Item2,
                        TcKimlikNo = $"{11000000000 + (i + 1) * 13579L}",
                        Telefon = $"053{rnd.Next(0, 9)} {rnd.Next(100, 999)} {rnd.Next(10, 99)} {rnd.Next(10, 99)}",
                        Eposta = $"{d.Item1.ToLowerInvariant().Replace("ı", "i").Replace("ş", "s").Replace("ç", "c").Replace("ö", "o").Replace("ü", "u").Replace("ğ", "g")}.{d.Item2.ToLowerInvariant().Replace("ı", "i").Replace("ş", "s").Replace("ç", "c").Replace("ö", "o").Replace("ü", "u").Replace("ğ", "g")}@ornek.com",
                        DogumTarihi = new DateTime(d.Item4, rnd.Next(1, 13), rnd.Next(1, 28)),
                        Cinsiyet = d.Item3,
                        KanGrubu = d.Item6,
                        Hedef = d.Item5,
                        SaglikNotu = d.Item7,
                        AcilDurumKisisi = "Yakın İletişim",
                        AcilDurumTelefonu = $"0542 {rnd.Next(100, 999)} {rnd.Next(10, 99)} {rnd.Next(10, 99)}",
                        Adres = "Elazığ / Merkez"
                    });
                }
                db.Uyeler.AddRange(uyeler);
                db.SaveChanges();

                // Üyelere ait üyelik, ödeme, turnike geçişi ve vücut ölçümü kayıtlarını toplamak için listeleri hazırlar.
                var uyelikler = new List<Uyelik>();
                var odemeler = new List<Odeme>();
                var girisler = new List<GirisCikisKaydi>();
                var olcumler = new List<VucutOlcumu>();
                int makbuzSayac = 1;

                // Her üye için paket indirimini hesaplayıp farklı senaryolara uygun üyelik kayıtları oluşturur.
                for (int i = 0; i < uyeler.Count; i++)
                {
                    var uye = uyeler[i];
                    var paket = paketler[i % paketler.Count];
                    decimal indirim = paket.Kategori == PaketKategorisi.Ogrenci ? 0.20m
                                    : paket.Kategori == PaketKategorisi.Kurumsal ? 0.15m
                                    : paket.Kategori == PaketKategorisi.Vip ? 0.10m : 0m;
                    decimal netTutar = Math.Round(paket.TabanFiyat * (1m - indirim), 2);

                    DateTime baslangic;
                    DateTime bitis;
                    UyelikDurumu durum = UyelikDurumu.Aktif;
                    int kullanilanDondurma = 0;

                    // İlk beş üyeyi süresi birkaç gün içinde dolacak aktif üyeler olarak ayarlar.
                    if (i < 5)
                    {
                        int kalan = 2 + i;
                        bitis = bugun.AddDays(kalan);
                        baslangic = bitis.AddDays(-paket.SureGun);
                    }
                    // Sonraki üç üyeyi dondurulmuş üyelik durumuna getirir.
                    else if (i < 8)
                    {
                        baslangic = bugun.AddDays(-45);
                        bitis = baslangic.AddDays(paket.SureGun + 10);
                        durum = UyelikDurumu.Dondurulmus;
                        kullanilanDondurma = 10;
                    }
                    // Sonraki dört üyeyi makine öğrenmesi eğitimi için süresi dolmuş olarak tanımlar.
                    else if (i < 12)
                    {
                        bitis = bugun.AddDays(-rnd.Next(5, 35));
                        baslangic = bitis.AddDays(-paket.SureGun);
                        durum = UyelikDurumu.SuresiDolmus;
                    }
                    // Kalan üyeleri normal şekilde devam eden uzun süreli aktif üyeler olarak oluşturur.
                    else
                    {
                        int gecen = rnd.Next(10, Math.Max(15, paket.SureGun - 20));
                        baslangic = bugun.AddDays(-gecen);
                        bitis = baslangic.AddDays(paket.SureGun);
                    }

                    // Hesaplanan tarih, indirim ve durum bilgileriyle yeni üyelik nesnesini oluşturur.
                    var uyelik = new Uyelik
                    {
                        UyeId = uye.Id,
                        PaketId = paket.Id,
                        BaslangicTarihi = baslangic,
                        BitisTarihi = bitis,
                        NetTutar = netTutar,
                        UygulananIndirimOrani = indirim * 100m,
                        Durum = durum,
                        KullanilanDondurmaGunu = kullanilanDondurma,
                        MaxDondurmaGunu = paket.MaxDondurmaGunu,
                        Notlar = "Sistem başlangıç kaydı"
                    };
                    // Dondurulmuş üyelikler için örnek bir dondurma hareket kaydı ekler.
                    if (durum == UyelikDurumu.Dondurulmus)
                    {
                        uyelik.Dondurmalar.Add(new UyelikDondurma
                        {
                            BaslangicTarihi = bugun.AddDays(-3),
                            BitisTarihi = bugun.AddDays(7),
                            GunSayisi = 10,
                            Neden = "Seyahat / İş gezisi"
                        });
                    }
                    uyelikler.Add(uyelik);
                }

                db.Uyelikler.AddRange(uyelikler);
                db.SaveChanges();

                // Oluşturulan her üyelik için son altı aya yayılan örnek ödeme tahsilatlarını üretir.
                for (int i = 0; i < uyelikler.Count; i++)
                {
                    var uyelik = uyelikler[i];
                    var odemeTarihi = uyelik.BaslangicTarihi > bugun ? bugun : uyelik.BaslangicTarihi;
                    // Beş aydan eski görünen ödeme tarihlerini grafik aralığında kalması için öne çeker.
                    if (odemeTarihi < bugun.AddMonths(-5))
                        odemeTarihi = bugun.AddDays(-rnd.Next(1, 150));

                    odemeler.Add(new Odeme
                    {
                        MakbuzNo = $"FP-2026-{makbuzSayac++:D4}",
                        UyeId = uyelik.UyeId,
                        UyelikId = uyelik.Id,
                        PersonelId = personeller[i % 2].Id,
                        Tutar = uyelik.NetTutar,
                        OdemeYontemi = (OdemeYontemi)((i % 4) + 1),
                        OdemeTarihi = odemeTarihi.AddHours(rnd.Next(9, 20)),
                        Aciklama = "Üyelik paketi tahsilatı"
                    });

                    // Altı aylık gelir trendini zenginleştirmek için çift indeksli üyelere ek PT veya yenileme ödemesi ekler.
                    if (i % 2 == 0)
                    {
                        int ayGeri = (i / 2) % 6;
                        odemeler.Add(new Odeme
                        {
                            MakbuzNo = $"FP-2026-{makbuzSayac++:D4}",
                            UyeId = uyelik.UyeId,
                            UyelikId = uyelik.Id,
                            PersonelId = personeller[0].Id,
                            Tutar = 1200m + (rnd.Next(1, 8) * 350m),
                            OdemeYontemi = (OdemeYontemi)(((i + 1) % 4) + 1),
                            OdemeTarihi = bugun.AddMonths(-ayGeri).AddDays(-rnd.Next(0, 12)).AddHours(rnd.Next(10, 19)),
                            Aciklama = ayGeri == 0 ? "PT Seans Paketi Tahsilatı" : "Önceki Dönem Yenileme / PT"
                        });
                    }
                }
                db.Odemeler.AddRange(odemeler);

                // Makine öğrenmesi kayıp tahmini için yüksek ve düşük aktiviteli turnike giriş-çıkış kayıtları üretir.
                for (int i = 0; i < uyeler.Count; i++)
                {
                    var uye = uyeler[i];
                    bool dusukAktivite = (i < 5) || (i >= 8 && i < 12) || (i == 16) || (i == 21);
                    int girisAdedi = dusukAktivite ? rnd.Next(1, 3) : rnd.Next(8, 16);

                    // Üyenin aktivite düzeyine göre geçmiş günlere dağılmış turnike geçişleri oluşturur.
                    for (int g = 0; g < girisAdedi; g++)
                    {
                        int gunOnce = dusukAktivite ? rnd.Next(16, 42) : rnd.Next(1, 29);
                        var giris = bugun.AddDays(-gunOnce).AddHours(rnd.Next(7, 21)).AddMinutes(rnd.Next(0, 55));
                        girisler.Add(new GirisCikisKaydi
                        {
                            UyeId = uye.Id,
                            GirisZamani = giris,
                            CikisZamani = giris.AddMinutes(rnd.Next(45, 115)),
                            TurnikeNotu = "Normal turnike geçişi"
                        });
                    }

                    // Bugün giriş yapmış ve bir kısmı hâlen içeride olan aktif üyeler için güncel turnike kaydı ekler.
                    if (i >= 12 && i < 19)
                    {
                        var saatOnce = DateTime.Now.AddMinutes(-rnd.Next(20, 130));
                        bool suAnIceride = i < 16;
                        girisler.Add(new GirisCikisKaydi
                        {
                            UyeId = uye.Id,
                            GirisZamani = saatOnce,
                            CikisZamani = suAnIceride ? (DateTime?)null : saatOnce.AddMinutes(65),
                            TurnikeNotu = suAnIceride ? "Aktif antrenman" : "Günlük giriş"
                        });
                    }
                }
                db.GirisCikisKayitlari.AddRange(girisler);

                // İlk on altı üye için gelişim grafiklerinde kullanılacak üçer adet vücut ölçümü üretir.
                for (int i = 0; i < 16; i++)
                {
                    var uye = uyeler[i];
                    double boy = uye.Cinsiyet == Cinsiyet.Kadin ? rnd.Next(158, 174) : rnd.Next(172, 192);
                    double baslangicKilo = uye.Cinsiyet == Cinsiyet.Kadin ? rnd.Next(56, 78) : rnd.Next(72, 102);
                    double baslangicYag = uye.Cinsiyet == Cinsiyet.Kadin ? rnd.Next(21, 33) : rnd.Next(14, 27);
                    double kiloDegisim = uye.Hedef == FitnessHedefi.KasKazanimi ? 1.1 : -1.8;

                    // Birer ay arayla üç farklı ölçüm oluşturup VKİ gibi türetilmiş değerleri hesaplar.
                    for (int m = 2; m >= 0; m--)
                    {
                        double kilo = Math.Round(baslangicKilo + ((2 - m) * kiloDegisim), 1);
                        double yag = Math.Round(Math.Max(8, baslangicYag - ((2 - m) * 1.1)), 1);
                        var olcum = new VucutOlcumu
                        {
                            UyeId = uye.Id,
                            AntrenorId = antrenorler[i % antrenorler.Count].Id,
                            OlcumTarihi = bugun.AddDays(-m * 30),
                            BoyCm = boy,
                            KiloKg = kilo,
                            YagOrani = yag,
                            KasKutlesiKg = Math.Round(kilo * (1 - yag / 100.0) * 0.52, 1),
                            BelCm = Math.Round(74 + (kilo - 60) * 0.55, 1),
                            GogusCm = Math.Round(88 + (kilo - 60) * 0.45, 1),
                            KolCm = Math.Round(30 + (kilo - 60) * 0.22, 1),
                            Notlar = m == 0 ? "Son dönem kontrol ölçümü" : "Periyodik takip ölçümü"
                        };
                        olcum.MetrikleriHesapla(uye.Yas, uye.Cinsiyet);
                        olcumler.Add(olcum);
                    }
                }
                db.VucutOlcumleri.AddRange(olcumler);

                // Haftalık örnek grup derslerinin ad, salon, saat ve kontenjan şablonlarını tanımlar.
                var dersSablonlari = new[]
                {
                    ("Morning Reformer Pilates", "Pilates Stüdyo", 0, 9, 10, 10, 1),
                    ("HIIT Yağ Yakım", "Fonksiyonel Alan", 0, 18, 19, 18, 2),
                    ("Vinyasa Yoga & Esneme", "Zen Stüdyo", 1, 10, 11, 15, 3),
                    ("Kickboks Teknik & Kondisyon", "Ring Salonu", 1, 19, 20, 14, 4),
                    ("CrossFit WOD", "Fonksiyonel Alan", 2, 18, 19, 16, 2),
                    ("Full Body Hipertrofi", "Ana Salon", 3, 17, 18, 12, 0),
                    ("Akşam Pilates & Core", "Pilates Stüdyo", 4, 19, 20, 10, 1),
                    ("Hafta Sonu Mobilite & Yoga", "Zen Stüdyo", 5, 11, 12, 16, 3)
                };

                // Her ders şablonunu bugünden ileri tarihlere yerleştirerek grup dersi kaydına dönüştürür.
                var dersler = new List<GrupDersi>();
                foreach (var s in dersSablonlari)
                {
                    var gun = bugun.AddDays(s.Item3);
                    dersler.Add(new GrupDersi
                    {
                        DersAdi = s.Item1,
                        SalonAdi = s.Item2,
                        BaslangicZamani = gun.AddHours(s.Item4),
                        BitisZamani = gun.AddHours(s.Item5),
                        Kontenjan = s.Item6,
                        AntrenorId = antrenorler[s.Item7].Id,
                        Aciklama = "Tüm seviyelere açık grup dersi."
                    });
                }
                db.GrupDersleri.AddRange(dersler);
                db.SaveChanges();

                // Her grup dersine farklı üyelerden beşer adet örnek katılım kaydı ekler.
                var dersKayitlari = new List<DersKaydi>();
                for (int dIdx = 0; dIdx < dersler.Count; dIdx++)
                {
                    // İlgili dersin katılımcı listesine sırayla üye kayıtlarını bağlar.
                    for (int k = 0; k < 5; k++)
                    {
                        var uye = uyeler[(dIdx * 3 + k) % uyeler.Count];
                        dersKayitlari.Add(new DersKaydi
                        {
                            GrupDersiId = dersler[dIdx].Id,
                            UyeId = uye.Id,
                            KatildiMi = dIdx < 2
                        });
                    }
                }
                db.DersKayitlari.AddRange(dersKayitlari);

                // Yapay zeka koç modülünün örnek çıktısını göstermek için ilk üyeye hazır program kaydı ekler.
                db.AiProgramKayitlari.Add(new AiProgramKaydi
                {
                    UyeId = uyeler[0].Id,
                    SaglayiciAdi = "FitPulse Yerel Akıllı Motor",
                    ProgramTipi = AiProgramTipi.KombineProgram,
                    Baslik = $"{uyeler[0].AdSoyad} - 4 Günlük Hipertrofi & Beslenme Planı",
                    PromptOzeti = "Kas kazanımı hedefi, haftada 4 gün kuvvet + yüksek protein beslenme.",
                    UretilenIcerik = "1. Gün: Göğüs & Triceps (Bench Press 4x8, Incline DB Press 3x10, Cable Fly 3x12)\r\n" +
                                     "2. Gün: Sırt & Biceps (Pull-Up 4x8, Barbell Row 4x8, Face Pull 3x15)\r\n" +
                                     "3. Gün: Dinlenme / 30 dk hafif yürüyüş\r\n" +
                                     "4. Gün: Bacak & Core (Squat 4x8, RDL 3x10, Plank 3x60 sn)\r\n" +
                                     "5. Gün: Omuz & Kol (OHP 4x8, Lateral Raise 4x15)\r\n" +
                                     "Beslenme Özeti: Günlük ~2700 kcal, 155g protein, 3L su."
                });

                // Hazırlanan tüm kalan demo kayıtlarını tek seferde veritabanına kaydeder.
                db.SaveChanges();
            }
        }
    }
}
