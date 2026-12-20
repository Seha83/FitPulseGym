using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using FitPulse.Business.Utilities;
using FitPulse.Entities.Enums;
using FitPulse.UI.Infrastructure;
using FitPulse.UI.Modules;

namespace FitPulse.UI.Forms
{
    /// <summary>
    /// FitPulse Gym Manager Ana Uygulama Kabuğu (DevExpress RibbonForm + AccordionControl + SkinGallery + AlertControl).
    /// </summary>
    public class AnaForm : RibbonForm
    {
        public bool OturumKapatildiMi { get; private set; }

        private RibbonControl _ribbon;
        private RibbonStatusBar _statusBar;
        private BarStaticItem _lblDurumKullanici, _lblDurumModul, _lblDurumSaat;
        private AccordionControl _accordion;
        private PanelControl _icerikPanel;
        private AlertControl _alertControl;
        private Timer _saatTimer;

        private readonly Dictionary<string, BaseModuleControl> _modulOnbellek = new Dictionary<string, BaseModuleControl>();
        private BaseModuleControl _aktifModul;

        public AnaForm()
        {
            Text = "FitPulse Gym Manager — Akıllı Spor Salonu Üyelik ve Yönetim Sistemi";
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1180, 720);

            ArayuzOlustur();
            Shown += AnaForm_Shown;
        }

        private void ArayuzOlustur()
        {
            _alertControl = new AlertControl { AutoFormDelay = 6000 };

            // 1. DevExpress RibbonControl
            _ribbon = new RibbonControl
            {
                Dock = DockStyle.Top,
                ShowApplicationButton = DevExpress.Utils.DefaultBoolean.False
            };

            var pageAna = new RibbonPage("Yönetim Merkezi");

            var grpNav = new RibbonPageGroup("Hızlı Erişim");
            grpNav.ItemLinks.Add(RibbonButon("Dashboard", () => ModulAc("dashboard")));
            grpNav.ItemLinks.Add(RibbonButon("Üyeler", () => ModulAc("uyeler")));
            if (AppContextServices.ResepsiyonVeyaUstuMu)
            {
                grpNav.ItemLinks.Add(RibbonButon("Üyelikler", () => ModulAc("uyelikler")));
                grpNav.ItemLinks.Add(RibbonButon("Ödemeler", () => ModulAc("odemeler")));
                grpNav.ItemLinks.Add(RibbonButon("Turnike Giriş", () => ModulAc("giriscikis")));
            }
            pageAna.Groups.Add(grpNav);

            var grpAkilli = new RibbonPageGroup("Akıllı Modüller ve PDF");
            grpAkilli.ItemLinks.Add(RibbonButon("Ders Takvimi", () => ModulAc("dersler")));
            grpAkilli.ItemLinks.Add(RibbonButon("Ölçüm ve BKİ", () => ModulAc("olcumler")));
            grpAkilli.ItemLinks.Add(RibbonButon("Yapay Zeka (ML.NET + AI)", () => ModulAc("yapayzeka")));
            grpAkilli.ItemLinks.Add(RibbonButon("PDF Raporlar", () => ModulAc("raporlar")));
            pageAna.Groups.Add(grpAkilli);

            var grpAraclar = new RibbonPageGroup("Görünüm ve Oturum");
            var skinGallery = new SkinRibbonGalleryBarItem(_ribbon.Manager) { Caption = "Tema" };
            DevExpress.XtraBars.Helpers.SkinHelper.InitSkinGallery(skinGallery, true);
            skinGallery.GalleryItemClick += (s, e) =>
            {
                var ayar = AyarYoneticisi.Yukle();
                ayar.TemaAdi = UserLookAndFeel.Default.SkinName;
                AyarYoneticisi.Kaydet(ayar);
            };
            grpAraclar.ItemLinks.Add(skinGallery);
            grpAraclar.ItemLinks.Add(RibbonButon("Verileri Yenile", () => _aktifModul?.VerileriYenile()));
            grpAraclar.ItemLinks.Add(RibbonButon("Oturumu Kapat", () => { OturumKapatildiMi = true; Close(); }));
            pageAna.Groups.Add(grpAraclar);

            _ribbon.Pages.Add(pageAna);
            Ribbon = _ribbon;

            // 2. Durum Çubuğu (RibbonStatusBar)
            _statusBar = new RibbonStatusBar(_ribbon) { Dock = DockStyle.Bottom };
            var u = AppContextServices.AktifKullanici;
            _lblDurumKullanici = new BarStaticItem { Caption = $"👤 {u?.AdSoyad} ({u?.RolBilgisiGetir()})" };
            _lblDurumModul = new BarStaticItem { Caption = "Modül: Dashboard" };
            _lblDurumSaat = new BarStaticItem { Caption = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"), Alignment = BarItemLinkAlignment.Right };
            _ribbon.Items.AddRange(new BarItem[] { _lblDurumKullanici, _lblDurumModul, _lblDurumSaat });
            _statusBar.ItemLinks.Add(_lblDurumKullanici);
            _statusBar.ItemLinks.Add(_lblDurumModul);
            _statusBar.ItemLinks.Add(_lblDurumSaat);
            StatusBar = _statusBar;

            // 3. Sol Navigasyon (AccordionControl)
            _accordion = new AccordionControl
            {
                Dock = DockStyle.Left,
                Width = 235,
                ScrollBarMode = ScrollBarMode.Auto,
                AllowItemSelection = true
            };

            var gGenel = AccordionGrup("GENEL YÖNETİM");
            gGenel.Elements.Add(AccordionOge("📊 Genel Bakış (Dashboard)", "dashboard"));
            gGenel.Elements.Add(AccordionOge("👥 Üye Yönetimi", "uyeler"));
            if (AppContextServices.ResepsiyonVeyaUstuMu)
            {
                gGenel.Elements.Add(AccordionOge("🪪 Üyelikler & Paketler", "uyelikler"));
                gGenel.Elements.Add(AccordionOge("💳 Ödeme & Kasa", "odemeler"));
                gGenel.Elements.Add(AccordionOge("🚪 Turnike Giriş-Çıkış", "giriscikis"));
            }
            _accordion.Elements.Add(gGenel);

            var gSpor = AccordionGrup("ANTRENMAN & GELİŞİM");
            gSpor.Elements.Add(AccordionOge("📅 Grup Dersleri & Takvim", "dersler"));
            gSpor.Elements.Add(AccordionOge("🏋️ Antrenör Kadrosu", "antrenorler"));
            gSpor.Elements.Add(AccordionOge("📏 Vücut Ölçüm & BKİ", "olcumler"));
            _accordion.Elements.Add(gSpor);

            var gAkilli = AccordionGrup("YAPAY ZEKA & RAPORLAMA");
            gAkilli.Elements.Add(AccordionOge("🤖 Yapay Zeka Merkezi", "yapayzeka"));
            gAkilli.Elements.Add(AccordionOge("📄 Resmi PDF Raporlar", "raporlar"));
            gAkilli.Elements.Add(AccordionOge("⚙️ Sistem & AI Ayarları", "ayarlar"));
            _accordion.Elements.Add(gAkilli);

            _accordion.ElementClick += (s, e) =>
            {
                if (e.Element?.Tag is string anahtar)
                    ModulAc(anahtar);
            };

            // 4. Ana İçerik Paneli
            _icerikPanel = new PanelControl
            {
                Dock = DockStyle.Fill,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
            };

            Controls.Add(_icerikPanel);
            Controls.Add(_accordion);
            Controls.Add(_ribbon);
            Controls.Add(_statusBar);

            // Saat zamanlayıcı
            _saatTimer = new Timer { Interval = 1000 };
            _saatTimer.Tick += (s, e) => _lblDurumSaat.Caption = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
            _saatTimer.Start();

            ModulAc("dashboard");
        }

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

        private BarButtonItem RibbonButon(string baslik, Action tikla)
        {
            var btn = new BarButtonItem(_ribbon.Manager, baslik);
            btn.ItemClick += (s, e) => tikla();
            return btn;
        }

        private static AccordionControlElement AccordionGrup(string baslik)
        {
            return new AccordionControlElement
            {
                Style = ElementStyle.Group,
                Text = baslik,
                Expanded = true
            };
        }

        private static AccordionControlElement AccordionOge(string baslik, string anahtar)
        {
            return new AccordionControlElement
            {
                Style = ElementStyle.Item,
                Text = baslik,
                Tag = anahtar
            };
        }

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

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _saatTimer?.Stop();
            _saatTimer?.Dispose();
            base.OnFormClosed(e);
        }
    }
}
