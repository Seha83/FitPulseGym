using System;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.UserSkins;
using DevExpress.XtraEditors;
using FitPulse.Business.Utilities;
using FitPulse.DataAccess.Context;
using FitPulse.UI.Forms;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI
{
    // Uygulamanın başlangıç noktasını barındıran ana program sınıfıdır.
    internal static class Program
    {
        // Uygulamayı başlatan, tema ve veritabanını hazırlayan ana giriş metodudur.
        [STAThread]
        private static int Main(string[] args)
        {
            // Uygulama çalışırken oluşabilecek beklenmedik hataları yakalamak için hata koruma bloğu başlatır.
            try
            {
                // Uygulamanın tarih, saat ve sayı biçimlerini Türkçe kültürüne göre ayarlar.
                var tr = new CultureInfo("tr-TR");
                Thread.CurrentThread.CurrentCulture = tr;
                Thread.CurrentThread.CurrentUICulture = tr;

                // Windows Forms görsel stillerini ve modern metin çizim ayarlarını etkinleştirir.
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                // DevExpress form temalarını, varsayılan yazı tipini ve ek temaları sisteme kaydeder.
                WindowsFormsSettings.EnableFormSkins();
                WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.5f);
                BonusSkins.Register();

                // Kayıtlı kullanıcı ayarlarını okuyarak tema ve renk paleti adını belirler.
                var ayarlar = AyarYoneticisi.Yukle();
                string tema = string.IsNullOrWhiteSpace(ayarlar.TemaAdi) ? "WXI" : ayarlar.TemaAdi;
                string palet = string.IsNullOrWhiteSpace(ayarlar.PaletAdi) ? "Default" : ayarlar.PaletAdi;

                // Eski tema ayarını kullanan kurulumları otomatik olarak modern WXI temasına yükseltir.
                if (tema == "The Bezier" && string.IsNullOrWhiteSpace(ayarlar.PaletAdi))
                {
                    tema = "WXI";
                    palet = "Default";
                    ayarlar.TemaAdi = tema;
                    ayarlar.PaletAdi = palet;
                    AyarYoneticisi.Kaydet(ayarlar);
                }

                // Seçilen DevExpress tema ve renk paletini tüm uygulama arayüzüne uygular.
                UserLookAndFeel.Default.SetSkinStyle(tema, palet);

                // Komut satırından --selftest parametresi verildiyse otomatik doğrulama testini çalıştırır.
                if (args != null && args.Length > 0 && args[0] == "--selftest")
                {
                    string cikti = args.Length > 1 ? args[1] : System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest");
                    return RuntimeVerifier.Calistir(cikti);
                }

                // Veritabanını hazırlar ve ilk açılışta örnek başlangıç verilerini yükler.
                DatabaseSeeder.BaslatVeTohumla();

                // Oturum kapatıldığında giriş ekranına tekrar dönebilmek için ana çalışma döngüsünü başlatır.
                bool devamEt = true;
                while (devamEt)
                {
                    devamEt = false;
                    // Giriş ekranını diyalog olarak açar ve pencere kaynağını işlem sonunda temizler.
                    using (var giris = new GirisForm())
                    {
                        // Kullanıcı giriş yapmadan ekranı kapatırsa uygulamayı sonlandırır.
                        if (giris.ShowDialog() != DialogResult.OK)
                            break;
                    }

                    // Giriş başarılı olduğunda ana yönetim penceresini açar ve oturum kapatma durumunu kontrol eder.
                    using (var anaForm = new AnaForm())
                    {
                        Application.Run(anaForm);
                        devamEt = anaForm.OturumKapatildiMi;
                    }
                }
                return 0;
            }
            // Başlatma sırasında kritik bir hata oluşursa hatayı loglar ve kullanıcıya bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz("Program.Main", ex);
                UiHelper.Hata("Uygulama başlatılırken kritik hata oluştu:\n" + ex.Message);
                return 1;
            }
        }
    }
}
