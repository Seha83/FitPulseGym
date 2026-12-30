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
    // Uygulamanın üst şerit menüsünü, sol gezinme çubuğunu ve modül ekranlarını yöneten ana pencere sınıfıdır.
    public class AnaForm : RibbonForm
    {
        // Kullanıcının oturumu kapatarak giriş ekranına dönmek isteyip istemediğini tutar.
        public bool OturumKapatildiMi { get; private set; }

        // Ana penceredeki üst menü, durum çubuğu, sol menü, içerik alanı, bildirim ve saat bileşenlerini tutar.
        private RibbonControl _ribbon;
        private RibbonStatusBar _statusBar;
        private BarStaticItem _lblDurumKullanici, _lblDurumModul, _lblDurumSaat;
        private AccordionControl _accordion;
        private PanelControl _icerikPanel;
        private AlertControl _alertControl;
        private System.Windows.Forms.Timer _saatTimer;

        // Açılan modülleri bellekte saklayan önbellek sözlüğünü ve aktif modül referansını tutar.
        private readonly Dictionary<string, BaseModuleControl> _modulOnbellek = new Dictionary<string, BaseModuleControl>();
        private BaseModuleControl _aktifModul;

        // Ana pencere boyutlarını ayarlar, arayüz bileşenlerini kurar ve açılış olayını bağlar.
        public AnaForm()
        {
            Text = "FitPulse Gym Manager — Akıllı Spor Salonu Üyelik ve Yönetim Sistemi";
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1180, 720);

            ArayuzOlustur();
            Shown += AnaForm_Shown;
        }

        // Üst şerit menü, durum çubuğu, sol gezinme menüsü ve içerik panelini oluşturup pencereye yerleştirir.
        private void ArayuzOlustur()
        {
            // Sağ alt köşede gösterilecek akıllı bildirim kontrolünü hazırlar.
            _alertControl = new AlertControl { AutoFormDelay = 6000 };

            // Office2019 görünümlü üst şerit menü kontrolünü oluşturur.
            _ribbon = new RibbonControl
            {
                Dock = DockStyle.Top,
                RibbonStyle = RibbonControlStyle.Office2019,
                ShowApplicationButton = DevExpress.Utils.DefaultBoolean.False,
                ShowSearchItem = true
            };

            // Üst şerit menünün ana yönetim sekmesini tanımlar.
            var pageAna = new RibbonPage("Yönetim Merkezi");

            // Sık kullanılan temel yönetim ekranlarına hızlı erişim butonlarını ekler.
            var grpNav = new RibbonPageGroup("Hızlı Erişim");
            grpNav.ItemLinks.Add(RibbonButon("Dashboard", "svgimages/business objects/bo_dashboard.svg", () => ModulAc("dashboard"), buyuk: true));
            grpNav.ItemLinks.Add(RibbonButon("Üyeler", "svgimages/business objects/bo_customer.svg", () => ModulAc("uyeler"), buyuk: true));
            // Yalnızca resepsiyon ve yönetici rolündeki kullanıcılara üyelik, ödeme ve turnike butonlarını gösterir.
            if (AppContextServices.ResepsiyonVeyaUstuMu)
            {
                grpNav.ItemLinks.Add(RibbonButon("Üyelikler", "svgimages/dashboards/cards.svg", () => ModulAc("uyelikler")));
                grpNav.ItemLinks.Add(RibbonButon("Ödemeler", "svgimages/dashboards/currency.svg", () => ModulAc("odemeler")));
                grpNav.ItemLinks.Add(RibbonButon("Turnike Giriş", "svgimages/business objects/bo_security_permission_navigate.svg", () => ModulAc("giriscikis")));
            }
            pageAna.Groups.Add(grpNav);

            // Ders takvimi, ölçüm, yapay zeka ve PDF rapor butonlarını içeren şerit grubunu oluşturur.
            var grpAkilli = new RibbonPageGroup("Akıllı Modüller ve PDF");
            grpAkilli.ItemLinks.Add(RibbonButon("Ders Takvimi", "svgimages/business objects/bo_scheduler.svg", () => ModulAc("dersler")));
            grpAkilli.ItemLinks.Add(RibbonButon("Ölçüm ve BKİ", "svgimages/business objects/bo_kpi_scorecard.svg", () => ModulAc("olcumler")));
            grpAkilli.ItemLinks.Add(RibbonButon("Yapay Zeka", "svgimages/dashboards/dashboarddesigner.svg", () => ModulAc("yapayzeka"), buyuk: true));
            grpAkilli.ItemLinks.Add(RibbonButon("PDF Raporlar", "svgimages/diagramicons/exporttopdf.svg", () => ModulAc("raporlar"), buyuk: true));
            pageAna.Groups.Add(grpAkilli);

            // Tema seçimi, renk paleti, veri yenileme ve oturum kapatma butonlarını şerit menüye ekler.
            var grpAraclar = new RibbonPageGroup("Görünüm ve Oturum");
            var skinDropDown = new SkinDropDownButtonItem(_ribbon.Manager) { Caption = "Tema Seç" };
            var paletteDropDown = new SkinPaletteDropDownButtonItem(_ribbon.Manager) { Caption = "Renk Paleti" };
            // Kullanıcı tema veya renk paleti değiştirdiğinde yeni tercihi ayar dosyasına kaydeder.
            UserLookAndFeel.Default.StyleChanged += (s, e) => TemaTercihiniKaydet();

            grpAraclar.ItemLinks.Add(skinDropDown);
            grpAraclar.ItemLinks.Add(paletteDropDown);
            grpAraclar.ItemLinks.Add(RibbonButon("Verileri Yenile", "svgimages/dashboards/resetlayoutoptions.svg", () => _aktifModul?.VerileriYenile()));
            grpAraclar.ItemLinks.Add(RibbonButon("Oturumu Kapat", "svgimages/business objects/bo_security_permission_action.svg", () => { OturumKapatildiMi = true; Close(); }));
            pageAna.Groups.Add(grpAraclar);

            // Hazırlanan şerit sayfasını pencerenin ana menüsü olarak atar.
            _ribbon.Pages.Add(pageAna);
            Ribbon = _ribbon;

            // Alt durum çubuğunu oluşturarak aktif kullanıcı, açık modül ve anlık saat bilgisini gösterir.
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

            // Sol taraftaki açılır kapanır modül gezinme menüsünü oluşturur.
            _accordion = new AccordionControl
            {
                Dock = DockStyle.Left,
                Width = 240,
                ScrollBarMode = ScrollBarMode.Auto,
                AllowItemSelection = true
            };
            _accordion.OptionsHamburgerMenu.DisplayMode = AccordionControlDisplayMode.Inline;

            // Sol menüye genel salon yönetimi modüllerini ekler.
            var gGenel = AccordionGrup("GENEL YÖNETİM");
            gGenel.Elements.Add(AccordionOge("Genel Bakış (Dashboard)", "dashboard", "svgimages/business objects/bo_dashboard.svg"));
            gGenel.Elements.Add(AccordionOge("Üye Yönetimi", "uyeler", "svgimages/business objects/bo_customer.svg"));
            // Yetkili kullanıcılar için üyelik, kasa ve turnike menü öğelerini gruba dahil eder.
            if (AppContextServices.ResepsiyonVeyaUstuMu)
            {
                gGenel.Elements.Add(AccordionOge("Üyelikler ve Paketler", "uyelikler", "svgimages/dashboards/cards.svg"));
                gGenel.Elements.Add(AccordionOge("Ödeme ve Kasa", "odemeler", "svgimages/dashboards/currency.svg"));
                gGenel.Elements.Add(AccordionOge("Turnike Giriş-Çıkış", "giriscikis", "svgimages/business objects/bo_security_permission_navigate.svg"));
            }
            _accordion.Elements.Add(gGenel);

            // Sol menüye ders takvimi, antrenör kadrosu ve vücut ölçümü modüllerini ekler.
            var gSpor = AccordionGrup("ANTRENMAN VE GELİŞİM");
            gSpor.Elements.Add(AccordionOge("Grup Dersleri ve Takvim", "dersler", "svgimages/business objects/bo_scheduler.svg"));
            gSpor.Elements.Add(AccordionOge("Antrenör Kadrosu", "antrenorler", "svgimages/business objects/bo_person.svg"));
            gSpor.Elements.Add(AccordionOge("Vücut Ölçüm ve BKİ", "olcumler", "svgimages/business objects/bo_kpi_scorecard.svg"));
            _accordion.Elements.Add(gSpor);

            // Sol menüye yapay zeka, PDF raporlama ve sistem ayarları modüllerini ekler.
            var gAkilli = AccordionGrup("YAPAY ZEKA VE RAPORLAMA");
            gAkilli.Elements.Add(AccordionOge("Yapay Zeka Merkezi", "yapayzeka", "svgimages/dashboards/dashboarddesigner.svg"));
            gAkilli.Elements.Add(AccordionOge("Resmi PDF Raporlar", "raporlar", "svgimages/diagramicons/exporttopdf.svg"));
            gAkilli.Elements.Add(AccordionOge("Sistem ve AI Ayarları", "ayarlar", "svgimages/business objects/bo_mydetails.svg"));
            _accordion.Elements.Add(gAkilli);

            // Sol menüden bir öğeye tıklandığında etiketinde tutulan ilgili modülü ekranda açar.
            _accordion.ElementClick += (s, e) =>
            {
                // Tıklanan menü öğesinin geçerli bir modül anahtarı taşıyıp taşımadığını kontrol eder.
                if (e.Element?.Tag is string anahtar)
                    ModulAc(anahtar);
            };

            // Seçilen modül ekranlarının yerleştirileceği ana orta içerik panelini oluşturur.
            _icerikPanel = new PanelControl
            {
                Dock = DockStyle.Fill,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
            };

            // Tüm ana arayüz bileşenlerini doğru yerleşim sırasıyla pencereye ekler.
            Controls.Add(_icerikPanel);
            Controls.Add(_accordion);
            Controls.Add(_ribbon);
            Controls.Add(_statusBar);

            // Alt durum çubuğundaki tarih ve saat bilgisini her saniye güncelleyen zamanlayıcıyı başlatır.
            _saatTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _saatTimer.Tick += (s, e) => _lblDurumSaat.Caption = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
            _saatTimer.Start();

            // Uygulama açıldığında ilk ekran olarak genel bakış panelini yükler.
            ModulAc("dashboard");
        }

        // Seçili DevExpress tema ve renk paleti adını ayar dosyasına kalıcı olarak yazar.
        private static void TemaTercihiniKaydet()
        {
            var ayar = AyarYoneticisi.Yukle();
            ayar.TemaAdi = UserLookAndFeel.Default.SkinName;
            ayar.PaletAdi = UserLookAndFeel.Default.ActiveSvgPaletteName;
            AyarYoneticisi.Kaydet(ayar);
        }

        // Ana pencere ekranda göründüğünde yaklaşan bitiş ve yüksek riskli üye bildirimini gösterir.
        private void AnaForm_Shown(object sender, EventArgs e)
        {
            // Dashboard özeti ve ML.NET risk verilerini hesaplayarak akıllı bildirim oluşturur.
            try
            {
                var ozet = AppContextServices.Dashboard.OzetGetir();
                var churn = AppContextServices.Churn.TumUyelerIcinTahminYap();
                int kritik = churn.Count(c => c.RiskSeviyesi == ChurnRiskSeviyesi.Kritik || c.RiskSeviyesi == ChurnRiskSeviyesi.Yuksek);

                // Yaklaşan üyelik bitişi veya kritik kayıp riski varsa kullanıcıya uyarı penceresi gösterir.
                if (ozet.YaklasanBitimSayisi > 0 || kritik > 0)
                {
                    _alertControl.Show(this,
                        "FitPulse Akıllı Bildirim",
                        $"• Süresi 10 günde dolacak üyelik: {ozet.YaklasanBitimSayisi}\n" +
                        $"• ML.NET Yüksek/Kritik kayıp riski: {kritik} üye\n" +
                        $"• Şu an salonda: {ozet.SuAnSalondaSayisi} üye");
                }
            }
            // Açılış bildirimi sırasında oluşabilecek hataların ana ekranı engellemesini önler.
            catch { }
        }

        // Üst şerit menü için SVG ikonlu ve tıklama olaylı yeni bir buton oluşturur.
        private BarButtonItem RibbonButon(string baslik, string svgKey, Action tikla, bool buyuk = false)
        {
            var btn = new BarButtonItem(_ribbon.Manager, baslik)
            {
                RibbonStyle = buyuk ? RibbonItemStyles.Large : RibbonItemStyles.SmallWithText
            };
            var svg = UiHelper.SvgIkon(svgKey);
            // İkon bulunduysa butonun boyutuna uygun SVG görselini atar.
            if (svg != null)
            {
                btn.ImageOptions.SvgImage = svg;
                btn.ImageOptions.SvgImageSize = buyuk ? new Size(28, 28) : new Size(16, 16);
            }
            btn.ItemClick += (s, e) => tikla();
            return btn;
        }

        // Sol gezinme menüsü için varsayılan olarak açık duran bir grup başlığı oluşturur.
        private static AccordionControlElement AccordionGrup(string baslik)
        {
            return new AccordionControlElement
            {
                Style = ElementStyle.Group,
                Text = baslik,
                Expanded = true
            };
        }

        // Sol gezinme menüsü için modül anahtarı ve SVG ikonu içeren tıklanabilir bir öğe oluşturur.
        private static AccordionControlElement AccordionOge(string baslik, string anahtar, string svgKey)
        {
            var el = new AccordionControlElement
            {
                Style = ElementStyle.Item,
                Text = baslik,
                Tag = anahtar
            };
            var svg = UiHelper.SvgIkon(svgKey);
            // SVG ikonu mevcutsa menü öğesine 18x18 boyutunda görsel ekler.
            if (svg != null)
            {
                el.ImageOptions.SvgImage = svg;
                el.ImageOptions.SvgImageSize = new Size(18, 18);
            }
            return el;
        }

        // İstenen modülü önbellekten getirir veya ilk kez açılıyorsa oluşturup içerik paneline yerleştirir.
        private void ModulAc(string anahtar)
        {
            // Modül daha önce oluşturulmadıysa anahtara göre yeni örneğini oluşturup önbelleğe ekler.
            if (!_modulOnbellek.TryGetValue(anahtar, out var modul))
            {
                // Verilen modül anahtarına karşılık gelen kullanıcı kontrolünü seçip örnekler.
                switch (anahtar)
                {
                    case "dashboard": modul = new DashboardModule(); break;
                    case "uyeler": modul = new UyelerModule(); break;
                    case "uyelikler": modul = new UyeliklerModule(); break;
                    case "odemeler":
                        var odemeMod = new OdemelerModule();
                        // Ödemeler ekranından makbuz PDF istendiğinde rapor modülüne geçip ilgili makbuzu açar.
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
                        // Yapay zeka ekranından gelişim raporu istendiğinde rapor modülüne geçip üye karnesini açar.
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
            // Modül zaten önbellekte varsa ekrandaki verilerini güncel haliyle yeniler.
            else
            {
                modul.VerileriYenile();
            }

            // Seçilen modülü içerik paneline yerleştirir ve durum çubuğundaki başlığı günceller.
            _aktifModul = modul;
            _icerikPanel.Controls.Clear();
            modul.Dock = DockStyle.Fill;
            _icerikPanel.Controls.Add(modul);
            _lblDurumModul.Caption = $"Aktif Modül: {modul.ModulBasligi}";
        }

        // Pencere kapatılırken saat zamanlayıcısını durdurup bellekten temizler.
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _saatTimer?.Stop();
            _saatTimer?.Dispose();
            base.OnFormClosed(e);
        }
    }
}
