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
    // Oturum açan kullanıcı bilgisini ve tüm iş katmanı servis örneklerini tek noktadan sunan statik sınıftır.
    public static class AppContextServices
    {
        // Sisteme giriş yapmış olan aktif personel bilgisini tutar.
        public static Personel AktifKullanici { get; set; }

        // Uygulama genelinde kullanılan tüm iş katmanı, ML.NET ve yapay zeka servis örneklerini sağlar.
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

        // Aktif kullanıcının yönetici yetkisine sahip olup olmadığını kontrol eder.
        public static bool YoneticiMi => AktifKullanici?.Rol == KullaniciRolu.Yonetici;

        // Aktif kullanıcının resepsiyon veya yönetici rolünde olup olmadığını kontrol eder.
        public static bool ResepsiyonVeyaUstuMu => AktifKullanici != null &&
            (AktifKullanici.Rol == KullaniciRolu.Yonetici || AktifKullanici.Rol == KullaniciRolu.Resepsiyon);
    }

    // Uygulamadaki tüm ekran modüllerinin ortak yapısını tanımlayan soyut temel kullanıcı kontrolüdür.
    public abstract class BaseModuleControl : XtraUserControl
    {
        // Her alt modülün durum çubuğunda gösterilecek kendi başlığını döndürmesini zorunlu kılar.
        public abstract string ModulBasligi { get; }

        // Alt modüllerin ekrandaki verileri tazelemek için üzerine yazabileceği sanal yenileme metodudur.
        public virtual void VerileriYenile()
        {
        }
    }

    // Arayüz bileşenleri için ortak renk paleti, tablo stili, dışa aktarma ve mesaj yardımcıları sunar.
    public static class UiHelper
    {
        // Uygulama genelinde tutarlı görünüm sağlamak için kullanılan standart vurgu renkleridir.
        public static readonly Color AccentBlue = Color.FromArgb(37, 99, 235);
        public static readonly Color AccentEmerald = Color.FromArgb(16, 185, 129);
        public static readonly Color AccentAmber = Color.FromArgb(245, 158, 11);
        public static readonly Color AccentRose = Color.FromArgb(225, 29, 72);
        public static readonly Color AccentPurple = Color.FromArgb(124, 58, 237);
        public static readonly Color AccentSlate = Color.FromArgb(51, 65, 85);

        // DevExpress tablo görünümlerini salt okunur, arama çubuklu ve standart yazı tipli hale getirir.
        public static void GridViewStilUygula(GridView view, bool grupPanelGoster = true, bool footerGoster = false)
        {
            // Tablo görünümü boş geldiyse hata oluşmaması için metottan çıkar.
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

        // Dashboard ve özet ekranlarında kullanılmak üzere renk şeritli bir KPI bilgi kartı oluşturur.
        public static PanelControl KpiKartiOlustur(string baslik, string ilkDeger, string altAciklama, Color vurguRengi, out LabelControl degerLabel, out LabelControl altLabel)
        {
            // Kartın dış çerçevesini, sol vurgu şeridini ve iç yerleşim panelini oluşturur.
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

            // Kartın üst başlık, ana sayısal değer ve alt açıklama etiketlerini biçimlendirir.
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

            // Etiketleri ve renk şeridini karta yerleştirip hazır bileşeni döndürür.
            icerik.Controls.Add(altLabel);
            icerik.Controls.Add(degerLabel);
            icerik.Controls.Add(lblBaslik);
            kart.Controls.Add(icerik);
            kart.Controls.Add(serit);
            return kart;
        }

        // Standart boyutta ve isteğe bağlı özel arka plan rengine sahip bir DevExpress butonu oluşturur.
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
            // Özel arka plan rengi verildiyse düz stil uygulayarak beyaz yazılı renkli buton oluşturur.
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

        // Verilen tablodaki verileri kullanıcının seçtiği konuma PDF dosyası olarak dışa aktarır.
        public static void GridPdfDisaAktar(GridControl grid, string varsayilanAd)
        {
            // Dosya kaydetme penceresini açarak tabloyu PDF biçiminde diske yazar.
            try
            {
                // PDF dosyası için kayıt yolu seçme penceresini oluşturur ve işlem sonunda temizler.
                using (var sfd = new SaveFileDialog
                {
                    Filter = "PDF Belgesi (*.pdf)|*.pdf",
                    FileName = $"{varsayilanAd}_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
                })
                {
                    // Kullanıcı dosya yolunu onayladıysa tabloyu PDF olarak dışa aktarır ve bilgi verir.
                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        grid.ExportToPdf(sfd.FileName);
                        Bilgi($"PDF başarıyla kaydedildi:\n{sfd.FileName}");
                    }
                }
            }
            // PDF oluşturma sırasında hata oluşursa hatayı loglar ve kullanıcıya bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz("GridExportPdf", ex);
                Hata("PDF dışa aktarılırken hata oluştu: " + ex.Message);
            }
        }

        // Verilen tablodaki verileri kullanıcının seçtiği konuma Excel dosyası olarak dışa aktarır.
        public static void GridExcelDisaAktar(GridControl grid, string varsayilanAd)
        {
            // Dosya kaydetme penceresini açarak tabloyu XLSX biçiminde diske yazar.
            try
            {
                // Excel dosyası için kayıt yolu seçme penceresini oluşturur ve işlem sonunda temizler.
                using (var sfd = new SaveFileDialog
                {
                    Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
                    FileName = $"{varsayilanAd}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
                })
                {
                    // Kullanıcı dosya yolunu onayladıysa tabloyu Excel olarak dışa aktarır ve bilgi verir.
                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        grid.ExportToXlsx(sfd.FileName);
                        Bilgi($"Excel dosyası başarıyla kaydedildi:\n{sfd.FileName}");
                    }
                }
            }
            // Excel oluşturma sırasında hata oluşursa hatayı loglar ve kullanıcıya bildirir.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz("GridExportExcel", ex);
                Hata("Excel dışa aktarılırken hata oluştu: " + ex.Message);
            }
        }

        // Kullanıcıya bilgi simgesi içeren standart bir mesaj penceresi gösterir.
        public static void Bilgi(string mesaj, string baslik = "FitPulse Gym Manager")
        {
            XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // Kullanıcıya uyarı simgesi içeren dikkat mesajı penceresi gösterir.
        public static void Uyari(string mesaj, string baslik = "Uyarı")
        {
            XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // Kullanıcıya hata simgesi içeren hata mesajı penceresi gösterir.
        public static void Hata(string mesaj, string baslik = "Hata")
        {
            XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        // Kullanıcıya Evet/Hayır sorusu sorar ve Evet seçildiyse true döndürür.
        public static bool OnaySor(string mesaj, string baslik = "Onay")
        {
            return XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        // Veritabanından gelen bayt dizisini ekranda gösterilebilir bir Image nesnesine dönüştürür.
        public static Image ByteDizisindenResim(byte[] data)
        {
            // Görsel verisi boşsa null döndürerek işlemi sonlandırır.
            if (data == null || data.Length == 0) return null;
            // Bellek akışı kullanarak bayt dizisinden resim nesnesi oluşturur.
            try
            {
                // Bayt dizisini geçici bellek akışına okuyup görsel olarak döndürür.
                using (var ms = new MemoryStream(data))
                    return Image.FromStream(ms);
            }
            // Bozuk veya desteklenmeyen görsel verisinde uygulamanın çökmesini önlemek için null döndürür.
            catch
            {
                return null;
            }
        }

        // Diskteki bir görsel dosyasını veritabanında saklanabilecek bayt dizisine okur.
        public static byte[] ResimdenByteDizisi(string dosyaYolu)
        {
            // Dosya yolu geçersizse veya dosya bulunamıyorsa null döndürür.
            if (string.IsNullOrWhiteSpace(dosyaYolu) || !File.Exists(dosyaYolu)) return null;
            return File.ReadAllBytes(dosyaYolu);
        }

        // DevExpress kaynak önbelleğinden verilen anahtara karşılık gelen SVG vektör ikonunu getirir.
        public static SvgImage SvgIkon(string key)
        {
            // İkon anahtarını önbellekte arar ve boşluk içeren adlar için kodlanmış halini de dener.
            try
            {
                // İkon anahtarı boşsa arama yapmadan null döndürür.
                if (string.IsNullOrWhiteSpace(key)) return null;
                return ImageResourceCache.Default.GetSvgImage(key)
                    ?? ImageResourceCache.Default.GetSvgImage(key.Replace(" ", "%20"));
            }
            // İkon yüklenirken hata oluşursa null döndürerek arayüzün çalışmaya devam etmesini sağlar.
            catch
            {
                return null;
            }
        }
    }
}
