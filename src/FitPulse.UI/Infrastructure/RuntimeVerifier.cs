using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using DevExpress.XtraReports.UI;
using FitPulse.Business.Strategies;
using FitPulse.DataAccess.Context;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.Enums;
using FitPulse.UI.Forms;
using FitPulse.UI.Modules;
using FitPulse.UI.Reports;

namespace FitPulse.UI.Infrastructure
{
    // Veritabanı, iş kuralları, ML.NET, AI Koç, PDF ve DevExpress ekranlarını tek seferde doğrulayan otomatik test sınıfı.
    public static class RuntimeVerifier
    {
        // --selftest parametresiyle tüm katmanları sırayla test edip rapor ve ekran görüntüsü ürettiğimiz ana metot.
        public static int Calistir(string ciktiKlasoru)
        {
            var rapor = new StringBuilder();
            var raporYolu = Path.Combine(ciktiKlasoru, "selftest_report.txt");
            void Log(string msg)
            {
                rapor.AppendLine($"[{DateTime.Now:HH:mm:ss}] {msg}");
                try { File.WriteAllText(raporYolu, rapor.ToString(), Encoding.UTF8); } catch { }
            }

            try
            {
                Directory.CreateDirectory(ciktiKlasoru);
                var pdfDir = Path.Combine(ciktiKlasoru, "sample-reports");
                var ssDir = Path.Combine(ciktiKlasoru, "screenshots");
                Directory.CreateDirectory(pdfDir);
                Directory.CreateDirectory(ssDir);

                // Veritabanı kurulumu, güvenli giriş (SHA-256) ve OOP paket indirimi stratejilerini test ettiğimiz bölüm.
                try { DatabaseSeeder.BaslatVeTohumla(zorlaSifirla: true); }
                catch (IOException) { DatabaseSeeder.BaslatVeTohumla(zorlaSifirla: false); }
                var uyeler = AppContextServices.Uyeler.TumUyeleriGetir();
                var paketler = AppContextServices.Paketler.TumPaketleriGetir();
                var antrenorler = AppContextServices.Antrenorler.TumunuGetir();
                Log($"PASS [DB/Seed]: Uyeler={uyeler.Count}, Paketler={paketler.Count}, Antrenorler={antrenorler.Count}");
                if (uyeler.Count < 20 || paketler.Count < 5) throw new Exception("Seed verileri eksik!");

                var hataliGiris = AppContextServices.Auth.GirisYap("admin", "yanlis");
                if (hataliGiris.BasariliMi) throw new Exception("Hatalı parola kabul edildi!");
                var dogruGiris = AppContextServices.Auth.GirisYap("admin", "1234");
                if (!dogruGiris.BasariliMi) throw new Exception("Doğru admin girişi başarısız!");
                AppContextServices.AktifKullanici = dogruGiris.Veri;
                Log($"PASS [Auth]: {dogruGiris.Veri.OzetBilgiGetir()}");

                var stVip = UyelikStratejiFabrikasi.Olustur(PaketKategorisi.Vip);
                var stOgr = UyelikStratejiFabrikasi.Olustur(PaketKategorisi.Ogrenci);
                if (stVip.NetTutarHesapla(10000m) != 9000m || stOgr.NetTutarHesapla(1000m) != 800m)
                    throw new Exception("Polimorfik fiyat hesaplama hatası!");
                Log($"PASS [OOP/Polymorphism]: VIP 10000 -> {stVip.NetTutarHesapla(10000m)} TL, Ogrenci 1000 -> {stOgr.NetTutarHesapla(1000m)} TL");

                // Üye kaydı, üyelik dondurma, turnike giriş engeli ve BKİ hesaplama kurallarını denediğimiz blok.
                var yeniUyeRes = AppContextServices.Uyeler.Ekle(new Uye
                {
                    Ad = "Test",
                    Soyad = "Sporcu",
                    TcKimlikNo = "98765432109",
                    Telefon = "0555 111 22 33",
                    Eposta = "test.sporcu@fitpulse.com",
                    DogumTarihi = new DateTime(1999, 4, 15),
                    Cinsiyet = Cinsiyet.Erkek,
                    Hedef = FitnessHedefi.KasKazanimi
                });
                if (!yeniUyeRes.BasariliMi) throw new Exception("Üye ekleme başarısız: " + yeniUyeRes.Mesaj);
                var testUyeId = yeniUyeRes.Veri.Id;

                var uyelikRes = AppContextServices.Uyelikler.UyelikBaslat(testUyeId, paketler[0].Id, DateTime.Today, OdemeYontemi.KrediKarti, dogruGiris.Veri.Id, "Test abonelik");
                if (!uyelikRes.BasariliMi) throw new Exception("Üyelik başlatma başarısız: " + uyelikRes.Mesaj);

                var dondurRes = AppContextServices.Uyelikler.UyelikDondur(uyelikRes.Veri.Id, 5, "Test dondurma");
                if (!dondurRes.BasariliMi) throw new Exception("Dondurma başarısız: " + dondurRes.Mesaj);

                var engelliGiris = AppContextServices.GirisCikis.GirisYap(testUyeId);
                if (engelliGiris.BasariliMi) throw new Exception("Dondurulmuş üyenin turnike girişi engellenmeliydi!");

                var aktifRes = AppContextServices.Uyelikler.UyelikAktiflestir(uyelikRes.Veri.Id);
                if (!aktifRes.BasariliMi) throw new Exception("Aktifleştirme başarısız!");

                var basariliGiris = AppContextServices.GirisCikis.GirisYap(testUyeId);
                if (!basariliGiris.BasariliMi) throw new Exception("Aktif üye girişi başarısız: " + basariliGiris.Mesaj);

                var cikisRes = AppContextServices.GirisCikis.CikisYap(testUyeId);
                if (!cikisRes.BasariliMi) throw new Exception("Çıkış başarısız!");

                var olcumRes = AppContextServices.Olcumler.OlcumEkle(new VucutOlcumu
                {
                    UyeId = testUyeId,
                    AntrenorId = antrenorler[0].Id,
                    BoyCm = 180,
                    KiloKg = 81,
                    YagOrani = 16.5,
                    KasKutlesiKg = 37
                });
                if (!olcumRes.BasariliMi || olcumRes.Veri.Bki != 25.0)
                    throw new Exception("Ölçüm / BKİ hesaplama hatası!");

                AppContextServices.Uyeler.Sil(testUyeId);
                Log("PASS [CRUD & İş Kuralları]: Üye -> Üyelik -> Dondurma -> Turnike Engeli -> Aktifleştirme -> Giriş/Çıkış -> BKİ=25.0");

                // Yapay Zeka (ML.NET + AI Koç): Model eğitimi, kayıp riski tahmini ve program üretimini doğruladığımız kısım.
                var metrik = AppContextServices.Churn.ModeliEgitVeKaydet();
                var churnler = AppContextServices.Churn.TumUyelerIcinTahminYap();
                if (churnler.Count < 20 || metrik.Dogruluk <= 50)
                    throw new Exception("ML.NET tahmin veya doğruluk yetersiz!");
                Log($"PASS [ML.NET]: Örnek={metrik.EgitimOrnekSayisi}, Doğruluk=%{metrik.Dogruluk:N2}, AUC=%{metrik.Auc:N2}, F1=%{metrik.F1Skoru:N2}, Tahmin={churnler.Count} üye");

                var ilkUye = uyeler.First();
                var aiProgram = AppContextServices.AiCoach.KisiselProgramUretAsync(ilkUye.Id, AiProgramTipi.KombineProgram, "Test").GetAwaiter().GetResult();
                var aiSoru = AppContextServices.AiCoach.YoneticiSorusuSorAsync("Bu ayki geliri ve riskli üyeleri özetle").GetAwaiter().GetResult();
                if (!aiProgram.BasariliMi || string.IsNullOrWhiteSpace(aiProgram.Icerik) || !aiSoru.BasariliMi)
                    throw new Exception("AI Koç yanıt üretmedi!");
                Log($"PASS [AI Coach]: Sağlayıcı='{aiProgram.SaglayiciAdi}', Program Uzunluğu={aiProgram.Icerik.Length} karakter");

                // PDF Raporlama (XtraReport): 4 resmi PDF raporunu oluşturup geçerli çıktı verdiğini kontrol ettiğimiz bölüm.
                var ozet = AppContextServices.Dashboard.OzetGetir();
                var odemeler = AppContextServices.Odemeler.TumOdemeleriGetir();
                var detayUye = AppContextServices.Uyeler.DetayliGetir(ilkUye.Id);
                var detayOdeme = AppContextServices.Odemeler.IdIleDetayliGetir(odemeler.First().Id);
                var ilkChurn = churnler.FirstOrDefault(c => c.UyeId == ilkUye.Id);

                PdfKaydetVeDogrula(new UyeProfilRaporu(detayUye), Path.Combine(pdfDir, "01_Uye_Sozlesme_Raporu.pdf"));
                PdfKaydetVeDogrula(new OdemeMakbuzuRaporu(detayOdeme), Path.Combine(pdfDir, "02_Odeme_Makbuzu.pdf"));
                PdfKaydetVeDogrula(new AylikFinansRaporu(ozet, odemeler), Path.Combine(pdfDir, "03_Aylik_Finans_Raporu.pdf"));
                PdfKaydetVeDogrula(new GelisimVeAiRaporu(detayUye, ilkChurn), Path.Combine(pdfDir, "04_Gelisim_ve_AI_Karnesi.pdf"));
                Log("PASS [XtraReports PDF]: 4 resmi PDF raporu başarıyla oluşturuldu ve %PDF başlığı doğrulandı.");

                // DevExpress UI: Giriş formu, ana pencere ve tüm modülleri açıp ekran görüntülerini yakaladığımız kısım.
                EkranGoruntusuAl(new GirisForm(), Path.Combine(ssDir, "01_GirisForm.png"), 780, 480);
                EkranGoruntusuAl(new AnaForm { WindowState = FormWindowState.Normal }, Path.Combine(ssDir, "00_AnaForm_Ribbon.png"), 1366, 820);
                EkranGoruntusuAl(new UyeDetayForm(ilkUye.Id), Path.Combine(ssDir, "11_UyeDetayForm.png"), 920, 660);
                ModulGoruntusuAl(new DashboardModule(), Path.Combine(ssDir, "02_Dashboard.png"));
                ModulGoruntusuAl(new UyelerModule(), Path.Combine(ssDir, "03_Uyeler.png"));
                ModulGoruntusuAl(new UyeliklerModule(), Path.Combine(ssDir, "04_Uyelikler.png"));
                ModulGoruntusuAl(new OdemelerModule(), Path.Combine(ssDir, "05_Odemeler.png"));
                ModulGoruntusuAl(new GirisCikisModule(), Path.Combine(ssDir, "06_GirisCikis.png"));
                ModulGoruntusuAl(new DersTakvimiModule(), Path.Combine(ssDir, "07_DersTakvimi.png"));
                ModulGoruntusuAl(new OlcumlerModule(), Path.Combine(ssDir, "08_Olcumler.png"));
                ModulGoruntusuAl(new YapayZekaModule(), Path.Combine(ssDir, "09_YapayZeka.png"));
                ModulGoruntusuAl(new AyarlarModule(), Path.Combine(ssDir, "10_Ayarlar.png"));
                ModulGoruntusuAl(new AntrenorlerModule(), Path.Combine(ssDir, "12_Antrenorler.png"));
                var rMod = new RaporlarModule();
                rMod.AylikFinansPdfGoster();
                ModulGoruntusuAl(rMod, Path.Combine(ssDir, "13_Raporlar.png"));
                Log("PASS [DevExpress UI]: Tüm formlar ve 10 modül sıfır çalışma zamanı hatasıyla yüklendi ve ekran görüntüleri alındı.");

                File.WriteAllText(Path.Combine(ciktiKlasoru, "selftest_report.txt"), rapor.ToString(), Encoding.UTF8);
                return 0;
            }
            catch (Exception ex)
            {
                Log("FAIL: " + ex);
                File.WriteAllText(Path.Combine(ciktiKlasoru, "selftest_report.txt"), rapor.ToString(), Encoding.UTF8);
                return 1;
            }
        }

        // XtraReport çıktısını PDF olarak kaydedip dosyanın geçerli olduğunu doğruladığımız metot.
        private static void PdfKaydetVeDogrula(XtraReport rapor, string yol)
        {
            rapor.ExportToPdf(yol);
            var info = new FileInfo(yol);
            if (!info.Exists || info.Length < 1000)
                throw new Exception($"PDF oluşturulamadı veya boş: {yol}");
            var bas = File.ReadAllBytes(yol).Take(4).ToArray();
            if (Encoding.ASCII.GetString(bas) != "%PDF")
                throw new Exception($"Geçersiz PDF başlığı: {yol}");
        }

        // Bir formu ekranda görünmeden çizdirip PNG ekran görüntüsü aldığımız yardımcı metot.
        private static void EkranGoruntusuAl(Form form, string yol, int genislik, int yukseklik)
        {
            using (form)
            {
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-3000, -3000);
                form.Size = new Size(genislik, yukseklik);
                form.ShowInTaskbar = false;
                form.Show();
                Application.DoEvents();
                using (var bmp = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                    bmp.Save(yol, ImageFormat.Png);
                }
                form.Close();
            }
        }

        // Her bir DevExpress modülünü geçici pencerede açıp PNG görüntüsünü kaydettiğimiz metot.
        private static void ModulGoruntusuAl(BaseModuleControl modul, string yol)
        {
            using (var host = new DevExpress.XtraEditors.XtraForm
            {
                Text = $"FitPulse Gym Manager — {modul.ModulBasligi}",
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-3000, -3000),
                Size = new Size(1280, 760),
                ShowInTaskbar = false
            })
            {
                modul.Dock = DockStyle.Fill;
                host.Controls.Add(modul);
                host.Show();
                Application.DoEvents();
                using (var bmp = new Bitmap(host.Width, host.Height))
                {
                    host.DrawToBitmap(bmp, new Rectangle(0, 0, host.Width, host.Height));
                    bmp.Save(yol, ImageFormat.Png);
                }
                host.Close();
            }
        }
    }
}
