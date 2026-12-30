using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraBars.Helpers;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using FitPulse.Business.Utilities;
using FitPulse.Entities.Enums;
using FitPulse.UI.Infrastructure;
using FitPulse.UI.Modules;

namespace FitPulse.UI.Forms
{
    // DevExpress RibbonForm: Tüm modülleri, üst menüyü ve sol navigasyonu barındıran ana uygulama penceresi.
    public class AnaForm : RibbonForm
    {
        public bool OturumKapatildiMi { get; private set; }

        private RibbonControl _ribbon;
        private RibbonStatusBar _statusBar;
        private BarStaticItem _lblDurumKullanici, _lblDurumModul, _lblDurumSaat;
        private AccordionControl _accordion;
        private PanelControl _icerikPanel;
        private AlertControl _alertControl;
        private System.Windows.Forms.Timer _saatTimer;

        private readonly Dictionary<string, BaseModuleControl> _modulOnbellek = new Dictionary<string, BaseModuleControl>();
        private BaseModuleControl _aktifModul;

        // Ana pencereyi tam ekran açıp arayüzü kurduğumuz kurucu metot.
        public AnaForm()
        {
            Text = "FitPulse Gym Manager — Akıllı Spor Salonu Üyelik ve Yönetim Sistemi";
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1180, 720);

            ArayuzOlustur();
            Shown += AnaForm_Shown;
        }

        // Üst Ribbon menüyü, alt durum çubuğunu, sol menüyü ve orta içerik alanını kurduğumuz metot.
        private void ArayuzOlustur()
        {
            _alertControl = new AlertControl { AutoFormDelay = 6000 };

            // DevExpress RibbonControl: Üstteki şerit menü ve canlı tema değiştirici burada.
            _ribbon = new RibbonControl
            {
                Dock = DockStyle.Top,
                RibbonStyle = RibbonControlStyle.Office2019,
                ShowApplicationButton = DevExpress.Utils.DefaultBoolean.False,
                ShowSearchItem = true
            };

            var pageAna = new RibbonPage("Yönetim Merkezi");

            var grpNav = new RibbonPageGroup("Hızlı Erişim");
            grpNav.ItemLinks.Add(RibbonButon("Dashboard", "svgimages/business objects/bo_dashboard.svg", () => ModulAc("dashboard"), buyuk: true));
            grpNav.ItemLinks.Add(RibbonButon("Üyeler", "svgimages/business objects/bo_customer.svg", () => ModulAc("uyeler"), buyuk: true));
            if (AppContextServices.ResepsiyonVeyaUstuMu)
            {
                grpNav.ItemLinks.Add(RibbonButon("Üyelikler", "svgimages/dashboards/cards.svg", () => ModulAc("uyelikler")));
                grpNav.ItemLinks.Add(RibbonButon("Ödemeler", "svgimages/dashboards/currency.svg", () => ModulAc("odemeler")));
                grpNav.ItemLinks.Add(RibbonButon("Turnike Giriş", "svgimages/business objects/bo_security_permission_navigate.svg", () => ModulAc("giriscikis")));
            }
            pageAna.Groups.Add(grpNav);

            var grpAkilli = new RibbonPageGroup("Akıllı Modüller ve PDF");
            grpAkilli.ItemLinks.Add(RibbonButon("Ders Takvimi", "svgimages/business objects/bo_scheduler.svg", () => ModulAc("dersler")));
            grpAkilli.ItemLinks.Add(RibbonButon("Ölçüm ve BKİ", "svgimages/business objects/bo_kpi_scorecard.svg", () => ModulAc("olcumler")));
            grpAkilli.ItemLinks.Add(RibbonButon("Yapay Zeka", "svgimages/dashboards/dashboarddesigner.svg", () => ModulAc("yapayzeka"), buyuk: true));
            grpAkilli.ItemLinks.Add(RibbonButon("PDF Raporlar", "svgimages/diagramicons/exporttopdf.svg", () => ModulAc("raporlar"), buyuk: true));
            pageAna.Groups.Add(grpAkilli);

            var grpAraclar = new RibbonPageGroup("Görünüm ve Oturum");
            var skinDropDown = new SkinDropDownButtonItem(_ribbon.Manager) { Caption = "Tema Seç" };
            var paletteDropDown = new SkinPaletteDropDownButtonItem(_ribbon.Manager) { Caption = "Renk Paleti" };
            UserLookAndFeel.Default.StyleChanged += (s, e) => TemaTercihiniKaydet();

            grpAraclar.ItemLinks.Add(skinDropDown);
            grpAraclar.ItemLinks.Add(paletteDropDown);
            grpAraclar.ItemLinks.Add(RibbonButon("Verileri Yenile", "svgimages/dashboards/resetlayoutoptions.svg", () => _aktifModul?.VerileriYenile()));
            grpAraclar.ItemLinks.Add(RibbonButon("Oturumu Kapat", "svgimages/business objects/bo_security_permission_action.svg", () => { OturumKapatildiMi = true; Close(); }));
            pageAna.Groups.Add(grpAraclar);

            _ribbon.Pages.Add(pageAna);
            Ribbon = _ribbon;

            // DevExpress RibbonStatusBar: Altta aktif kullanıcıyı, açık modülü ve canlı saati gösterdiğimiz durum çubuğu.
            _statusBar = new RibbonStatusBar(_ribbon) { Dock = DockStyle.Bottom };
            var u = AppContextServices.AktifKullanici;
            _lblDurumKullanici = new BarStaticItem { Caption = $"Kullanıcı: {u?.AdSoyad} ({u?.RolBilgisiGetir()})" };
            _lblDurumModul = new BarStaticItem { Caption = "Aktif Modül: Genel Bakış" };
            _lblDurumSaat = new BarStaticItem { Caption = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"), Alignment = BarItemLinkAlignment.Right };
            _ribbon.Items.AddRange(new BarItem[] { _lblDurumKullanici, _lblDurumModul, _lblDurumSaat });
            _statusBar.ItemLinks.Add(_lblDurumKullanici);
            _statusBar.ItemLinks.Add(_lblDurumModul);
            _statusBar.ItemLinks.Add(_lblDurumSaat);
            StatusBar = _statusBar;

            // DevExpress AccordionControl: Sol tarafta SVG ikonlu modül navigasyon menüsünü oluşturduğumuz kısım.
            _accordion = new AccordionControl
            {
                Dock = DockStyle.Left,
                Width = 240,
                ScrollBarMode = ScrollBarMode.Auto,
                AllowItemSelection = true
            };
            _accordion.OptionsHamburgerMenu.DisplayMode = AccordionControlDisplayMode.Inline;

            var gGenel = AccordionGrup("GENEL YÖNETİM");
            gGenel.Elements.Add(AccordionOge("Genel Bakış (Dashboard)", "dashboard", "svgimages/business objects/bo_dashboard.svg"));
            gGenel.Elements.Add(AccordionOge("Üye Yönetimi", "uyeler", "svgimages/business objects/bo_customer.svg"));
            if (AppContextServices.ResepsiyonVeyaUstuMu)
            {
                gGenel.Elements.Add(AccordionOge("Üyelikler ve Paketler", "uyelikler", "svgimages/dashboards/cards.svg"));
                gGenel.Elements.Add(AccordionOge("Ödeme ve Kasa", "odemeler", "svgimages/dashboards/currency.svg"));
                gGenel.Elements.Add(AccordionOge("Turnike Giriş-Çıkış", "giriscikis", "svgimages/business objects/bo_security_permission_navigate.svg"));
            }
            _accordion.Elements.Add(gGenel);

            var gSpor = AccordionGrup("ANTRENMAN VE GELİŞİM");
            gSpor.Elements.Add(AccordionOge("Grup Dersleri ve Takvim", "dersler", "svgimages/business objects/bo_scheduler.svg"));
            gSpor.Elements.Add(AccordionOge("Antrenör Kadrosu", "antrenorler", "svgimages/business objects/bo_person.svg"));
            gSpor.Elements.Add(AccordionOge("Vücut Ölçüm ve BKİ", "olcumler", "svgimages/business objects/bo_kpi_scorecard.svg"));
            _accordion.Elements.Add(gSpor);

            var gAkilli = AccordionGrup("YAPAY ZEKA VE RAPORLAMA");
            gAkilli.Elements.Add(AccordionOge("Yapay Zeka Merkezi", "yapayzeka", "svgimages/dashboards/dashboarddesigner.svg"));
            gAkilli.Elements.Add(AccordionOge("Resmi PDF Raporlar", "raporlar", "svgimages/diagramicons/exporttopdf.svg"));
            gAkilli.Elements.Add(AccordionOge("Sistem ve AI Ayarları", "ayarlar", "svgimages/business objects/bo_mydetails.svg"));
            _accordion.Elements.Add(gAkilli);

            _accordion.ElementClick += (s, e) =>
            {
                if (e.Element?.Tag is string anahtar)
                    ModulAc(anahtar);
            };

            // Seçilen modül ekranlarını yerleştirdiğimiz orta içerik paneli ve canlı saat sayacı.
            _icerikPanel = new PanelControl
            {
                Dock = DockStyle.Fill,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
            };

            Controls.Add(_icerikPanel);
            Controls.Add(_accordion);
            Controls.Add(_ribbon);
            Controls.Add(_statusBar);

            _saatTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _saatTimer.Tick += (s, e) => _lblDurumSaat.Caption = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
            _saatTimer.Start();

            ModulAc("dashboard");
        }

        // Kullanıcının seçtiği DevExpress tema ve renk paletini ayar dosyasına kaydettiğimiz metot.
        private static void TemaTercihiniKaydet()
        {
            var ayar = AyarYoneticisi.Yukle();
            ayar.TemaAdi = UserLookAndFeel.Default.SkinName;
            ayar.PaletAdi = UserLookAndFeel.Default.ActiveSvgPaletteName;
            AyarYoneticisi.Kaydet(ayar);
        }

        // DevExpress AlertControl: Uygulama açılınca yaklaşan bitişleri ve ML.NET risk uyarısını bildirim olarak gösterdiğimiz yer.
        private void AnaForm_Shown(object sender, EventArgs e)
        {
            try
            {
                var ozet = AppContextServices.Dashboard.OzetGetir();
                var churn = AppContextServices.Churn.TumUyelerIcinTahminYap();
                int kritik = churn.Count(c => c.RiskSeviyesi == ChurnRiskSeviyesi.Kritik || c.RiskSeviyesi == ChurnRiskSeviyesi.Yuksek);

                if (ozet.YaklasanBitimSayisi > 0 || kritik > 0)
                {
                    _alertControl.Show(this,
                        "FitPulse Akıllı Bildirim",
                        $"• Süresi 10 günde dolacak üyelik: {ozet.YaklasanBitimSayisi}\n" +
                        $"• ML.NET Yüksek/Kritik kayıp riski: {kritik} üye\n" +
                        $"• Şu an salonda: {ozet.SuAnSalondaSayisi} üye");
                }
            }
            catch { }
        }

        // Üst Ribbon menüye SVG ikonlu buton eklediğimiz yardımcı metot.
        private BarButtonItem RibbonButon(string baslik, string svgKey, Action tikla, bool buyuk = false)
        {
            var btn = new BarButtonItem(_ribbon.Manager, baslik)
            {
                RibbonStyle = buyuk ? RibbonItemStyles.Large : RibbonItemStyles.SmallWithText
            };
            var svg = UiHelper.SvgIkon(svgKey);
            if (svg != null)
            {
                btn.ImageOptions.SvgImage = svg;
                btn.ImageOptions.SvgImageSize = buyuk ? new Size(28, 28) : new Size(16, 16);
            }
            btn.ItemClick += (s, e) => tikla();
            return btn;
        }

        // Sol menüdeki grup başlıklarını oluşturduğumuz yardımcı metot.
        private static AccordionControlElement AccordionGrup(string baslik)
        {
            return new AccordionControlElement
            {
                Style = ElementStyle.Group,
                Text = baslik,
                Expanded = true
            };
        }

        // Sol menüye tıklanabilir SVG ikonlu modül öğesi eklediğimiz yardımcı metot.
        private static AccordionControlElement AccordionOge(string baslik, string anahtar, string svgKey)
        {
            var el = new AccordionControlElement
            {
                Style = ElementStyle.Item,
                Text = baslik,
                Tag = anahtar
            };
            var svg = UiHelper.SvgIkon(svgKey);
            if (svg != null)
            {
                el.ImageOptions.SvgImage = svg;
                el.ImageOptions.SvgImageSize = new Size(18, 18);
            }
            return el;
        }

        // Tıklanan modülü ilk seferde üretip önbellekte tuttuğumuz ve orta içerik panelinde gösterdiğimiz metot.
        private void ModulAc(string anahtar)
        {
            if (!_modulOnbellek.TryGetValue(anahtar, out var modul))
            {
                switch (anahtar)
                {
                    case "dashboard": modul = new DashboardModule(); break;
                    case "uyeler": modul = new UyelerModule(); break;
                    case "uyelikler": modul = new UyeliklerModule(); break;
                    case "odemeler":
                        var odemeMod = new OdemelerModule();
                        odemeMod.MakbuzPdfIstendi += odemeId =>
                        {
                            ModulAc("raporlar");
                            (_aktifModul as RaporlarModule)?.OdemeMakbuzuPdfGoster(odemeId);
                        };
                        modul = odemeMod;
                        break;
                    case "giriscikis": modul = new GirisCikisModule(); break;
                    case "dersler": modul = new DersTakvimiModule(); break;
                    case "antrenorler": modul = new AntrenorlerModule(); break;
                    case "olcumler": modul = new OlcumlerModule(); break;
                    case "yapayzeka":
                        var aiMod = new YapayZekaModule();
                        aiMod.UyeAiRaporIstendi += uyeId =>
                        {
                            ModulAc("raporlar");
                            (_aktifModul as RaporlarModule)?.GelisimVeAiPdfGoster(uyeId);
                        };
                        modul = aiMod;
                        break;
                    case "raporlar":
                        var rMod = new RaporlarModule();
                        rMod.AylikFinansPdfGoster();
                        modul = rMod;
                        break;
                    case "ayarlar": modul = new AyarlarModule(); break;
                    default: modul = new DashboardModule(); break;
                }
                _modulOnbellek[anahtar] = modul;
            }
            else
            {
                modul.VerileriYenile();
            }

            _aktifModul = modul;
            _icerikPanel.Controls.Clear();
            modul.Dock = DockStyle.Fill;
            _icerikPanel.Controls.Add(modul);
            _lblDurumModul.Caption = $"Aktif Modül: {modul.ModulBasligi}";
        }

        // Ana pencere kapanırken saat sayacını durdurup kaynakları temizlediğimiz yer.
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _saatTimer?.Stop();
            _saatTimer?.Dispose();
            base.OnFormClosed(e);
        }
    }
}
