using System;
using System.Globalization;
using System.Net;
using System.Threading;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.UserSkins;
using FitPulse.Business.Utilities;
using FitPulse.DataAccess.Context;
using FitPulse.UI.Forms;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                var tr = new CultureInfo("tr-TR");
                Thread.CurrentThread.CurrentCulture = tr;
                Thread.CurrentThread.CurrentUICulture = tr;

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                BonusSkins.Register();
                SkinManager.EnableFormSkins();

                var ayarlar = AyarYoneticisi.Yukle();
                UserLookAndFeel.Default.SetSkinStyle(
                    string.IsNullOrWhiteSpace(ayarlar.TemaAdi) ? "The Bezier" : ayarlar.TemaAdi);

                if (args != null && args.Length > 0 && args[0] == "--selftest")
                {
                    string cikti = args.Length > 1 ? args[1] : System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest");
                    return RuntimeVerifier.Calistir(cikti);
                }

                // Veritabanını hazırla ve ilk açılışta örnek verileri yükle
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
