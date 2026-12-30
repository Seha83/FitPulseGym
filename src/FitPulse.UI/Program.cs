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
    // Uygulamanın başlangıç noktası: temayı, veritabanını ve giriş ekranını sırayla ayağa kaldırdığımız sınıf.
    internal static class Program
    {
        // Program açıldığında Türkçe ayarlarını, DevExpress WXI temasını ve oturum döngüsünü başlattığımız ana metot.
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                var tr = new CultureInfo("tr-TR");
                Thread.CurrentThread.CurrentCulture = tr;
                Thread.CurrentThread.CurrentUICulture = tr;

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                // DevExpress WXI temasını ve varsayılan yazı tipini ayarladığımız kısım.
                WindowsFormsSettings.EnableFormSkins();
                WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.5f);
                BonusSkins.Register();

                var ayarlar = AyarYoneticisi.Yukle();
                string tema = string.IsNullOrWhiteSpace(ayarlar.TemaAdi) ? "WXI" : ayarlar.TemaAdi;
                string palet = string.IsNullOrWhiteSpace(ayarlar.PaletAdi) ? "Default" : ayarlar.PaletAdi;

                if (tema == "The Bezier" && string.IsNullOrWhiteSpace(ayarlar.PaletAdi))
                {
                    tema = "WXI";
                    palet = "Default";
                    ayarlar.TemaAdi = tema;
                    ayarlar.PaletAdi = palet;
                    AyarYoneticisi.Kaydet(ayarlar);
                }

                UserLookAndFeel.Default.SetSkinStyle(tema, palet);

                if (args != null && args.Length > 0 && args[0] == "--selftest")
                {
                    string cikti = args.Length > 1 ? args[1] : System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest");
                    return RuntimeVerifier.Calistir(cikti);
                }

                // Veritabanını hazırlayıp demo verileri yüklediğimiz ve giriş -> ana ekran döngüsünü başlattığımız blok.
                DatabaseSeeder.BaslatVeTohumla();

                bool devamEt = true;
                while (devamEt)
                {
                    devamEt = false;
                    using (var giris = new GirisForm())
                    {
                        if (giris.ShowDialog() != DialogResult.OK)
                            break;
                    }

                    using (var anaForm = new AnaForm())
                    {
                        Application.Run(anaForm);
                        devamEt = anaForm.OturumKapatildiMi;
                    }
                }
                return 0;
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz("Program.Main", ex);
                UiHelper.Hata("Uygulama başlatılırken kritik hata oluştu:\n" + ex.Message);
                return 1;
            }
        }
    }
}
