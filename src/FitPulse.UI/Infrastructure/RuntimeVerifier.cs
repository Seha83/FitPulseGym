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
    // Uygulamanın veritabanı, iş kuralları, ML.NET, yapay zeka, PDF ve arayüz katmanlarını otomatik doğrulayan test sınıfıdır.
    public static class RuntimeVerifier
    {
        // Uçtan uca tüm sistem testlerini çalıştırır, doğrulama raporu ve ekran görüntüleri üretir.
        public static int Calistir(string ciktiKlasoru)
        {
            // Test adımlarının sonuçlarını toplayacak metin arabelleğini ve rapor dosya yolunu hazırlar.
            var rapor = new StringBuilder();
            var raporYolu = Path.Combine(ciktiKlasoru, "selftest_report.txt");
            // Her test adımının sonucunu saat damgasıyla rapor metnine ekleyip dosyaya yazar.
            void Log(string msg)
            {
                rapor.AppendLine($"[{DateTime.Now:HH:mm:ss}] {msg}");
                // Rapor dosyasını her adımda anlık olarak günceller ve yazma hatalarını yoksayar.
                try { File.WriteAllText(raporYolu, rapor.ToString(), Encoding.UTF8); } catch { }
            }

            // Tüm doğrulama aşamalarını sırayla yürütüp herhangi bir hatayı yakalar.
            try
            {
                // Test raporu, örnek PDF belgeleri ve ekran görüntüleri için gerekli çıktı klasörlerini oluşturur.
                Directory.CreateDirectory(ciktiKlasoru);
                var pdfDir = Path.Combine(ciktiKlasoru, "sample-reports");
                var ssDir = Path.Combine(ciktiKlasoru, "screenshots");
                Directory.CreateDirectory(pdfDir);
                Directory.CreateDirectory(ssDir);

                // Veritabanını sıfırdan kurar ve başlangıç verilerinin eksiksiz yüklendiğini doğrular.
                DatabaseSeeder.BaslatVeTohumla(zorlaSifirla: true);
                var uyeler = AppContextServices.Uyeler.TumUyeleriGetir();
                var paketler = AppContextServices.Paketler.TumPaketleriGetir();
                var antrenorler = AppContextServices.Antrenorler.TumunuGetir();
                Log($"PASS [DB/Seed]: Uyeler={uyeler.Count}, Paketler={paketler.Count}, Antrenorler={antrenorler.Count}");
                // Beklenen minimum üye ve paket sayısı oluşmadıysa testi hata ile sonlandırır.
                if (uyeler.Count < 20 || paketler.Count < 5) throw new Exception("Seed verileri eksik!");

                // Hatalı parolanın reddedildiğini ve doğru yönetici bilgisiyle giriş yapıldığını doğrular.
                var hataliGiris = AppContextServices.Auth.GirisYap("admin", "yanlis");
                // Yanlış parola ile giriş kabul edildiyse güvenlik hatası fırlatır.
                if (hataliGiris.BasariliMi) throw new Exception("Hatalı parola kabul edildi!");
                var dogruGiris = AppContextServices.Auth.GirisYap("admin", "1234");
                // Doğru yönetici bilgileriyle giriş başarısız olursa test hatası fırlatır.
                if (!dogruGiris.BasariliMi) throw new Exception("Doğru admin girişi başarısız!");
                AppContextServices.AktifKullanici = dogruGiris.Veri;
                Log($"PASS [Auth]: {dogruGiris.Veri.OzetBilgiGetir()}");

                // Farklı paket kategorilerinin polimorfik fiyat stratejileriyle doğru indirim hesapladığını doğrular.
                var stVip = UyelikStratejiFabrikasi.Olustur(PaketKategorisi.Vip);
                var stOgr = UyelikStratejiFabrikasi.Olustur(PaketKategorisi.Ogrenci);
                // VIP veya öğrenci indirim hesabı beklenen tutardan farklıysa hata fırlatır.
                if (stVip.NetTutarHesapla(10000m) != 9000m || stOgr.NetTutarHesapla(1000m) != 800m)
                    throw new Exception("Polimorfik fiyat hesaplama hatası!");
                Log($"PASS [OOP/Polymorphism]: VIP 10000 -> {stVip.NetTutarHesapla(10000m)} TL, Ogrenci 1000 -> {stOgr.NetTutarHesapla(1000m)} TL");

                // Test üyesi ekleyerek üyelik, dondurma, turnike engeli, giriş-çıkış ve BKİ iş kurallarını uçtan uca dener.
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
                // Yeni test üyesi eklenemezse hatayı bildirip testi durdurur.
                if (!yeniUyeRes.BasariliMi) throw new Exception("Üye ekleme başarısız: " + yeniUyeRes.Mesaj);
                var testUyeId = yeniUyeRes.Veri.Id;

                var uyelikRes = AppContextServices.Uyelikler.UyelikBaslat(testUyeId, paketler[0].Id, DateTime.Today, OdemeYontemi.KrediKarti, dogruGiris.Veri.Id, "Test abonelik");
                // Test üyesine üyelik başlatılamazsa hata fırlatır.
                if (!uyelikRes.BasariliMi) throw new Exception("Üyelik başlatma başarısız: " + uyelikRes.Mesaj);

                var dondurRes = AppContextServices.Uyelikler.UyelikDondur(uyelikRes.Veri.Id, 5, "Test dondurma");
                // Üyelik dondurma işlemi başarısız olursa hata fırlatır.
                if (!dondurRes.BasariliMi) throw new Exception("Dondurma başarısız: " + dondurRes.Mesaj);

                var engelliGiris = AppContextServices.GirisCikis.GirisYap(testUyeId);
                // Dondurulmuş üyenin turnike girişi engellenmezse iş kuralı hatası fırlatır.
                if (engelliGiris.BasariliMi) throw new Exception("Dondurulmuş üyenin turnike girişi engellenmeliydi!");

                var aktifRes = AppContextServices.Uyelikler.UyelikAktiflestir(uyelikRes.Veri.Id);
                // Dondurulmuş üyelik tekrar aktifleştirilemezse hata fırlatır.
                if (!aktifRes.BasariliMi) throw new Exception("Aktifleştirme başarısız!");

                var basariliGiris = AppContextServices.GirisCikis.GirisYap(testUyeId);
                // Aktifleştirilen üyenin turnike girişi başarısız olursa hata fırlatır.
                if (!basariliGiris.BasariliMi) throw new Exception("Aktif üye girişi başarısız: " + basariliGiris.Mesaj);

                var cikisRes = AppContextServices.GirisCikis.CikisYap(testUyeId);
                // Üyenin salondan çıkış kaydı tamamlanamazsa hata fırlatır.
                if (!cikisRes.BasariliMi) throw new Exception("Çıkış başarısız!");

                // Örnek vücut ölçümü ekleyerek BKİ hesaplamasının doğruluğunu test eder.
                var olcumRes = AppContextServices.Olcumler.OlcumEkle(new VucutOlcumu
                {
                    UyeId = testUyeId,
                    AntrenorId = antrenorler[0].Id,
                    BoyCm = 180,
                    KiloKg = 81,
                    YagOrani = 16.5,
                    KasKutlesiKg = 37
                });
                // Ölçüm kaydı veya BKİ değeri beklenen sonucu vermezse hata fırlatır.
                if (!olcumRes.BasariliMi || olcumRes.Veri.Bki != 25.0)
                    throw new Exception("Ölçüm / BKİ hesaplama hatası!");

                // Test için geçici oluşturulan üye kaydını veritabanından temizler.
                AppContextServices.Uyeler.Sil(testUyeId);
                Log("PASS [CRUD & İş Kuralları]: Üye -> Üyelik -> Dondurma -> Turnike Engeli -> Aktifleştirme -> Giriş/Çıkış -> BKİ=25.0");

                // ML.NET kayıp tahmini modelini eğitir ve tüm üyeler için risk tahmini üretildiğini doğrular.
                var metrik = AppContextServices.Churn.ModeliEgitVeKaydet();
                var churnler = AppContextServices.Churn.TumUyelerIcinTahminYap();
                // Tahmin sayısı yetersizse veya model doğruluğu eşik değerin altındaysa hata fırlatır.
                if (churnler.Count < 20 || metrik.Dogruluk <= 50)
                    throw new Exception("ML.NET tahmin veya doğruluk yetersiz!");
                Log($"PASS [ML.NET]: Örnek={metrik.EgitimOrnekSayisi}, Doğruluk=%{metrik.Dogruluk:N2}, AUC=%{metrik.Auc:N2}, F1=%{metrik.F1Skoru:N2}, Tahmin={churnler.Count} üye");

                // Yapay zeka koçunun kişisel program ve yönetici soru yanıtı ürettiğini doğrular.
                var ilkUye = uyeler.First();
                var aiProgram = AppContextServices.AiCoach.KisiselProgramUretAsync(ilkUye.Id, AiProgramTipi.KombineProgram, "Test").GetAwaiter().GetResult();
                var aiSoru = AppContextServices.AiCoach.YoneticiSorusuSorAsync("Bu ayki geliri ve riskli üyeleri özetle").GetAwaiter().GetResult();
                // Yapay zeka servislerinden geçerli yanıt dönmezse hata fırlatır.
                if (!aiProgram.BasariliMi || string.IsNullOrWhiteSpace(aiProgram.Icerik) || !aiSoru.BasariliMi)
                    throw new Exception("AI Koç yanıt üretmedi!");
                Log($"PASS [AI Coach]: Sağlayıcı='{aiProgram.SaglayiciAdi}', Program Uzunluğu={aiProgram.Icerik.Length} karakter");

                // Dört farklı resmi XtraReports raporunu PDF olarak kaydedip dosya geçerliliğini doğrular.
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

                // Ana formları ve tüm modül ekranlarını hatasız yükleyip ekran görüntülerini kaydeder.
                EkranGoruntusuAl(new GirisForm(), Path.Combine(ssDir, "01_GirisForm.png"), 780, 480);
                EkranGoruntusuAl(new AnaForm { WindowState = FormWindowState.Normal }, Path.Combine(ssDir, "00_AnaForm_Ribbon.png"), 1366, 820);
                ModulGoruntusuAl(new DashboardModule(), Path.Combine(ssDir, "02_Dashboard.png"));
                ModulGoruntusuAl(new UyelerModule(), Path.Combine(ssDir, "03_Uyeler.png"));
                ModulGoruntusuAl(new UyeliklerModule(), Path.Combine(ssDir, "04_Uyelikler.png"));
                ModulGoruntusuAl(new OdemelerModule(), Path.Combine(ssDir, "05_Odemeler.png"));
                ModulGoruntusuAl(new GirisCikisModule(), Path.Combine(ssDir, "06_GirisCikis.png"));
                ModulGoruntusuAl(new DersTakvimiModule(), Path.Combine(ssDir, "07_DersTakvimi.png"));
                ModulGoruntusuAl(new OlcumlerModule(), Path.Combine(ssDir, "08_Olcumler.png"));
                ModulGoruntusuAl(new YapayZekaModule(), Path.Combine(ssDir, "09_YapayZeka.png"));
                ModulGoruntusuAl(new AyarlarModule(), Path.Combine(ssDir, "10_Ayarlar.png"));
                Log("PASS [DevExpress UI]: Tüm formlar ve 10 modül sıfır çalışma zamanı hatasıyla yüklendi ve ekran görüntüleri alındı.");

                // Başarılı test raporunu diske kaydedip sıfır çıkış kodu döndürür.
                File.WriteAllText(Path.Combine(ciktiKlasoru, "selftest_report.txt"), rapor.ToString(), Encoding.UTF8);
                return 0;
            }
            // Herhangi bir adımda hata çıkarsa ayrıntıyı rapora yazar ve başarısız çıkış kodu döndürür.
            catch (Exception ex)
            {
                Log("FAIL: " + ex);
                File.WriteAllText(Path.Combine(ciktiKlasoru, "selftest_report.txt"), rapor.ToString(), Encoding.UTF8);
                return 1;
            }
        }

        // Verilen raporu PDF olarak dışa aktarır, boyutunu ve %PDF dosya başlığını doğrular.
        private static void PdfKaydetVeDogrula(XtraReport rapor, string yol)
        {
            rapor.ExportToPdf(yol);
            var info = new FileInfo(yol);
            // Oluşan PDF dosyası yoksa veya beklenenden küçükse hata fırlatır.
            if (!info.Exists || info.Length < 1000)
                throw new Exception($"PDF oluşturulamadı veya boş: {yol}");
            var bas = File.ReadAllBytes(yol).Take(4).ToArray();
            // Dosyanın ilk dört baytı standart PDF imzasını taşımıyorsa hata fırlatır.
            if (Encoding.ASCII.GetString(bas) != "%PDF")
                throw new Exception($"Geçersiz PDF başlığı: {yol}");
        }

        // Verilen formu ekran dışında açarak PNG formatında ekran görüntüsünü kaydeder.
        private static void EkranGoruntusuAl(Form form, string yol, int genislik, int yukseklik)
        {
            // Test edilen formun kaynaklarını görüntü alındıktan sonra otomatik olarak serbest bırakır.
            using (form)
            {
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-3000, -3000);
                form.Size = new Size(genislik, yukseklik);
                form.ShowInTaskbar = false;
                form.Show();
                Application.DoEvents();
                // Formun görselini bitmap nesnesine çizdirip PNG dosyası olarak diske kaydeder.
                using (var bmp = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                    bmp.Save(yol, ImageFormat.Png);
                }
                form.Close();
            }
        }

        // Verilen modülü geçici bir pencere içine yerleştirip PNG ekran görüntüsünü kaydeder.
        private static void ModulGoruntusuAl(BaseModuleControl modul, string yol)
        {
            // Modülü barındıracak geçici pencereyi ekran dışında oluşturur ve işlem bitince temizler.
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
                // Modül ekranının görselini bitmap üzerine çizdirip PNG olarak kaydeder.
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
