using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using DevExpress.Images;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using FitPulse.Business.Abstract;
using FitPulse.Business.AI;
using FitPulse.Business.Concrete;
using FitPulse.Business.Utilities;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.Enums;

namespace FitPulse.UI.Infrastructure
{
    // Oturum açan kullanıcıyı ve iş katmanı servislerini uygulama genelinde tek noktadan paylaştığımız sınıf.
    public static class AppContextServices
    {
        public static Personel AktifKullanici { get; set; }

        public static IAuthService Auth { get; } = new AuthService();
        public static IUyeService Uyeler { get; } = new UyeService();
        public static IAntrenorService Antrenorler { get; } = new AntrenorService();
        public static IPaketService Paketler { get; } = new PaketService();
        public static IUyelikService Uyelikler { get; } = new UyelikService();
        public static IOdemeService Odemeler { get; } = new OdemeService();
        public static IGirisCikisService GirisCikis { get; } = new GirisCikisService();
        public static IDersService Dersler { get; } = new DersService();
        public static IOlcumService Olcumler { get; } = new OlcumService();
        public static IDashboardService Dashboard { get; } = new DashboardService(Uyelikler);
        public static IChurnPredictionService Churn { get; } = new MlNetChurnService();
        public static IAiCoachService AiCoach { get; } = new AiCoachService(Dashboard, Churn);

        public static bool YoneticiMi => AktifKullanici?.Rol == KullaniciRolu.Yonetici;
        public static bool ResepsiyonVeyaUstuMu => AktifKullanici != null &&
            (AktifKullanici.Rol == KullaniciRolu.Yonetici || AktifKullanici.Rol == KullaniciRolu.Resepsiyon);
    }

    // OOP - Kalıtım (DevExpress XtraUserControl): Tüm ekran modüllerinin ortak başlık ve yenileme yapısını miras aldığı temel sınıf.
    public abstract class BaseModuleControl : XtraUserControl
    {
        public abstract string ModulBasligi { get; }

        // OOP - Çok Biçimlilik: Her modülün kendi tablo ve verilerini tazelemek için ezdiği ortak yenileme metodu.
        public virtual void VerileriYenile()
        {
        }
    }

    // DevExpress ekranlarında ortak tablo stili, KPI kartı, buton, PDF/Excel aktarma ve mesaj kutusu üreten yardımcı sınıf.
    public static class UiHelper
    {
        public static readonly Color AccentBlue = Color.FromArgb(37, 99, 235);
        public static readonly Color AccentEmerald = Color.FromArgb(16, 185, 129);
        public static readonly Color AccentAmber = Color.FromArgb(245, 158, 11);
        public static readonly Color AccentRose = Color.FromArgb(225, 29, 72);
        public static readonly Color AccentPurple = Color.FromArgb(124, 58, 237);
        public static readonly Color AccentSlate = Color.FromArgb(51, 65, 85);

        // DevExpress GridView: Tüm listelere ortak arama çubuğu, zebra satır ve gruplama stili uyguladığımız metot.
        public static void GridViewStilUygula(GridView view, bool grupPanelGoster = true, bool footerGoster = false)
        {
            if (view == null) return;
            view.OptionsBehavior.Editable = false;
            view.OptionsBehavior.ReadOnly = true;
            view.OptionsSelection.EnableAppearanceFocusedCell = false;
            view.OptionsView.ShowGroupPanel = grupPanelGoster;
            view.OptionsView.ShowFooter = footerGoster;
            view.OptionsView.EnableAppearanceEvenRow = true;
            view.OptionsView.ColumnAutoWidth = true;
            view.OptionsFind.AlwaysVisible = true;
            view.OptionsFind.FindNullPrompt = "Tabloda hızlı ara...";
            view.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
            view.RowHeight = 28;
            view.Appearance.HeaderPanel.Font = new Font("Segoe UI Semibold", 9.5f);
            view.Appearance.Row.Font = new Font("Segoe UI", 9.2f);
        }

        // Dashboard ve özet ekranlarında kullandığımız renkli KPI özet kartını oluşturan metot.
        public static PanelControl KpiKartiOlustur(string baslik, string ilkDeger, string altAciklama, Color vurguRengi, out LabelControl degerLabel, out LabelControl altLabel)
        {
            var kart = new PanelControl
            {
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple,
                Padding = new Padding(12, 10, 12, 10),
                Margin = new Padding(6)
            };

            var serit = new Panel
            {
                Dock = DockStyle.Left,
                Width = 5,
                BackColor = vurguRengi
            };

            var icerik = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 0, 0) };

            var lblBaslik = new LabelControl
            {
                Text = baslik,
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.Vertical
            };
            lblBaslik.Appearance.Font = new Font("Segoe UI Semibold", 9f);
            lblBaslik.Appearance.ForeColor = Color.Gray;

            degerLabel = new LabelControl
            {
                Text = ilkDeger,
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Padding = new Padding(0, 4, 0, 2)
            };
            degerLabel.Appearance.Font = new Font("Segoe UI Bold", 18f);
            degerLabel.Appearance.ForeColor = vurguRengi;

            altLabel = new LabelControl
            {
                Text = altAciklama,
                Dock = DockStyle.Bottom,
                AutoSizeMode = LabelAutoSizeMode.Vertical
            };
            altLabel.Appearance.Font = new Font("Segoe UI", 8.5f);
            altLabel.Appearance.ForeColor = Color.DimGray;

            icerik.Controls.Add(altLabel);
            icerik.Controls.Add(degerLabel);
            icerik.Controls.Add(lblBaslik);
            kart.Controls.Add(icerik);
            kart.Controls.Add(serit);
            return kart;
        }

        // DevExpress SimpleButton: Uygulama genelinde tek tip renkli ve modern buton ürettiğimiz metot.
        public static SimpleButton StilButon(string metin, Color? arkaPlan = null, int genislik = 130)
        {
            var btn = new SimpleButton
            {
                Text = metin,
                Width = genislik,
                Height = 32,
                Margin = new Padding(4)
            };
            btn.Appearance.Font = new Font("Segoe UI Semibold", 9f);
            if (arkaPlan.HasValue)
            {
                btn.LookAndFeel.UseDefaultLookAndFeel = false;
                btn.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
                btn.Appearance.BackColor = arkaPlan.Value;
                btn.Appearance.ForeColor = Color.White;
                btn.Appearance.Options.UseBackColor = true;
                btn.Appearance.Options.UseForeColor = true;
            }
            return btn;
        }

        // DevExpress GridControl: Ekrandaki tabloyu tek tıkla PDF dosyasına aktardığımız kısım.
        public static void GridPdfDisaAktar(GridControl grid, string varsayilanAd)
        {
            try
            {
                using (var sfd = new SaveFileDialog
                {
                    Filter = "PDF Belgesi (*.pdf)|*.pdf",
                    FileName = $"{varsayilanAd}_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
                })
                {
                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        grid.ExportToPdf(sfd.FileName);
                        Bilgi($"PDF başarıyla kaydedildi:\n{sfd.FileName}");
                    }
                }
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz("GridExportPdf", ex);
                Hata("PDF dışa aktarılırken hata oluştu: " + ex.Message);
            }
        }

        // DevExpress GridControl: Ekrandaki tabloyu tek tıkla Excel (.xlsx) dosyasına aktardığımız kısım.
        public static void GridExcelDisaAktar(GridControl grid, string varsayilanAd)
        {
            try
            {
                using (var sfd = new SaveFileDialog
                {
                    Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
                    FileName = $"{varsayilanAd}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
                })
                {
                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        grid.ExportToXlsx(sfd.FileName);
                        Bilgi($"Excel dosyası başarıyla kaydedildi:\n{sfd.FileName}");
                    }
                }
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz("GridExportExcel", ex);
                Hata("Excel dışa aktarılırken hata oluştu: " + ex.Message);
            }
        }

        public static void Bilgi(string mesaj, string baslik = "FitPulse Gym Manager")
        {
            XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void Uyari(string mesaj, string baslik = "Uyarı")
        {
            XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static void Hata(string mesaj, string baslik = "Hata")
        {
            XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public static bool OnaySor(string mesaj, string baslik = "Onay")
        {
            return XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        // Veritabanında byte dizisi olarak tutulan üye fotoğrafını ekranda göstermek için resme çevirdiğimiz metot.
        public static Image ByteDizisindenResim(byte[] data)
        {
            if (data == null || data.Length == 0) return null;
            try
            {
                using (var ms = new MemoryStream(data))
                    return Image.FromStream(ms);
            }
            catch
            {
                return null;
            }
        }

        public static byte[] ResimdenByteDizisi(string dosyaYolu)
        {
            if (string.IsNullOrWhiteSpace(dosyaYolu) || !File.Exists(dosyaYolu)) return null;
            return File.ReadAllBytes(dosyaYolu);
        }

        // DevExpress SVG ikon deposundan menü ve buton ikonlarını çektiğimiz yardımcı metot.
        public static SvgImage SvgIkon(string key)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(key)) return null;
                return ImageResourceCache.Default.GetSvgImage(key)
                    ?? ImageResourceCache.Default.GetSvgImage(key.Replace(" ", "%20"));
            }
            catch
            {
                return null;
            }
        }
    }
}
