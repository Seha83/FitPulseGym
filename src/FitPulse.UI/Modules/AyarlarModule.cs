using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using FitPulse.Business.Utilities;
using FitPulse.DataAccess.Context;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.DTOs;
using FitPulse.Entities.Enums;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI.Modules
{
    // Yapay zeka API anahtarlarını, DevExpress temasını, veritabanı yedeğini ve personelleri yönettiğimiz ekran.
    public class AyarlarModule : BaseModuleControl
    {
        public override string ModulBasligi => "Sistem, Yapay Zeka ve Veritabanı Ayarları";

        private ComboBoxEdit _cmbSaglayici, _cmbTema, _cmbPalet;
        private TextEdit _txtGeminiKey, _txtGeminiModel, _txtOpenAiKey, _txtOpenAiModel;
        private LabelControl _lblDbYolu;
        private GridControl _gridPersonel;
        private GridView _viewPersonel;

        public AyarlarModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // DevExpress XtraTabControl ile ayarları üç ayrı sekmeye ayırdığımız bölüm.
        private void ArayuzOlustur()
        {
            var tabs = new XtraTabControl { Dock = DockStyle.Fill };

            // 1. Sekme: Gemini/OpenAI bağlantı ayarlarını ve DevExpress tema seçimini yaptığımız kısım.
            var tabAi = new XtraTabPage { Text = "Yapay Zeka API ve Görünüm" };
            var tbl = new TableLayoutPanel { Dock = DockStyle.Top, Height = 395, ColumnCount = 2, RowCount = 9, Padding = new Padding(18) };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _cmbSaglayici = new ComboBoxEdit { Dock = DockStyle.Fill };
            _cmbSaglayici.Properties.Items.AddRange(Enum.GetNames(typeof(AiSaglayiciTipi)));
            _cmbSaglayici.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

            _txtGeminiKey = new TextEdit { Dock = DockStyle.Fill };
            _txtGeminiKey.Properties.UseSystemPasswordChar = true;
            _txtGeminiKey.Properties.NullValuePrompt = "Google AI Studio API Anahtarı (yalnızca yerel saklanır)...";

            _txtGeminiModel = new TextEdit { Dock = DockStyle.Fill, Text = "gemini-2.0-flash" };

            _txtOpenAiKey = new TextEdit { Dock = DockStyle.Fill };
            _txtOpenAiKey.Properties.UseSystemPasswordChar = true;
            _txtOpenAiKey.Properties.NullValuePrompt = "OpenAI API Anahtarı (yalnızca yerel saklanır)...";

            _txtOpenAiModel = new TextEdit { Dock = DockStyle.Fill, Text = "gpt-4o-mini" };

            _cmbTema = new ComboBoxEdit { Dock = DockStyle.Fill };
            _cmbTema.Properties.Items.AddRange(new[]
            {
                "WXI", "WXI Compact", "Office 2019 Colorful", "Office 2019 Black",
                "Office 2019 Dark Gray", "Basic", "The Bezier", "Visual Studio 2013 Dark"
            });
            _cmbTema.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

            _cmbPalet = new ComboBoxEdit { Dock = DockStyle.Fill };
            _cmbPalet.Properties.Items.AddRange(new[]
            {
                "Default", "Darkness", "Freshness", "Clearness", "Sharpness", "Calmness"
            });
            _cmbPalet.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill };
            var btnKaydet = UiHelper.StilButon("Ayarları Kaydet ve Uygula", UiHelper.AccentEmerald, 195);
            btnKaydet.Click += (s, e) => AyarlariKaydet();

            var btnTest = UiHelper.StilButon("AI Bağlantısını Test Et", UiHelper.AccentBlue, 175);
            btnTest.Click += async (s, e) =>
            {
                btnTest.Enabled = false;
                try
                {
                    var sonuc = await AppContextServices.AiCoach.BaglantiTestiAsync(EkrandanAyarlariOku());
                    if (sonuc.BasariliMi) UiHelper.Bilgi(sonuc.Mesaj, "AI Bağlantı Testi");
                    else UiHelper.Uyari(sonuc.Mesaj, "AI Bağlantı Testi");
                }
                finally { btnTest.Enabled = true; }
            };
            flow.Controls.AddRange(new Control[] { btnKaydet, btnTest });

            var lblGuvenlik = new LabelControl
            {
                Text = $"Güvenlik: API anahtarları yalnızca bu bilgisayarda ({AppPaths.AiSettingsFilePath}) saklanır ve GitHub'a yüklenmez.",
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Dock = DockStyle.Fill
            };
            lblGuvenlik.Appearance.ForeColor = UiHelper.AccentEmerald;

            tbl.Controls.Add(new LabelControl { Text = "Aktif AI Sağlayıcı:" }, 0, 0); tbl.Controls.Add(_cmbSaglayici, 1, 0);
            tbl.Controls.Add(new LabelControl { Text = "Google Gemini API Key:" }, 0, 1); tbl.Controls.Add(_txtGeminiKey, 1, 1);
            tbl.Controls.Add(new LabelControl { Text = "Gemini Model Adı:" }, 0, 2); tbl.Controls.Add(_txtGeminiModel, 1, 2);
            tbl.Controls.Add(new LabelControl { Text = "OpenAI API Key:" }, 0, 3); tbl.Controls.Add(_txtOpenAiKey, 1, 3);
            tbl.Controls.Add(new LabelControl { Text = "OpenAI Model Adı:" }, 0, 4); tbl.Controls.Add(_txtOpenAiModel, 1, 4);
            tbl.Controls.Add(new LabelControl { Text = "DevExpress 26.2 Teması:" }, 0, 5); tbl.Controls.Add(_cmbTema, 1, 5);
            tbl.Controls.Add(new LabelControl { Text = "WXI Renk Paleti:" }, 0, 6); tbl.Controls.Add(_cmbPalet, 1, 6);
            tbl.Controls.Add(flow, 1, 7);
            tbl.Controls.Add(lblGuvenlik, 0, 8); tbl.SetColumnSpan(lblGuvenlik, 2);

            tabAi.Controls.Add(tbl);
            tabs.TabPages.Add(tabAi);

            // 2. Sekme: SQLite veritabanını yedeklediğimiz, geri yüklediğimiz ve demo verileri sıfırladığımız blok.
            var tabDb = new XtraTabPage { Text = "Veritabanı Yedekleme ve Demo Veri" };
            var pnlDb = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(18) };

            _lblDbYolu = new LabelControl { Text = $"Aktif SQLite Dosyası: {AppPaths.DatabaseFilePath}" };
            _lblDbYolu.Appearance.Font = new Font("Segoe UI Semibold", 9.5f);

            var btnYedek = UiHelper.StilButon("SQLite Yedeği Al (.db)", UiHelper.AccentBlue, 220);
            btnYedek.Click += (s, e) =>
            {
                using (var sfd = new SaveFileDialog { Filter = "SQLite Veritabanı (*.db)|*.db", FileName = $"fitpulse_yedek_{DateTime.Now:yyyyMMdd_HHmm}.db" })
                {
                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        VeritabaniYedekYoneticisi.YedekAl(sfd.FileName);
                        UiHelper.Bilgi("Veritabanı başarıyla yedeklendi:\n" + sfd.FileName);
                    }
                }
            };

            var btnGeriYukle = UiHelper.StilButon("Yedekten Geri Yükle", UiHelper.AccentAmber, 220);
            btnGeriYukle.Visible = AppContextServices.YoneticiMi;
            btnGeriYukle.Click += (s, e) =>
            {
                using (var ofd = new OpenFileDialog { Filter = "SQLite Veritabanı (*.db)|*.db" })
                {
                    if (ofd.ShowDialog() == DialogResult.OK && UiHelper.OnaySor("Mevcut veritabanı seçili yedekle değiştirilecek. Devam edilsin mi?"))
                    {
                        VeritabaniYedekYoneticisi.YedektenGeriYukle(ofd.FileName);
                        UiHelper.Bilgi("Yedek geri yüklendi. Veriler yenilenecektir.");
                    }
                }
            };

            var btnDemoSifirla = UiHelper.StilButon("Demo Verilerini Sıfırla & Yeniden Yükle", UiHelper.AccentRose, 280);
            btnDemoSifirla.Visible = AppContextServices.YoneticiMi;
            btnDemoSifirla.Click += (s, e) =>
            {
                if (!UiHelper.OnaySor("Tüm veritabanı silinip başlangıç demo verileri yeniden yüklenecek. Emin misiniz?")) return;
                DatabaseSeeder.BaslatVeTohumla(zorlaSifirla: true);
                AppContextServices.Churn.ModeliEgitVeKaydet();
                UiHelper.Bilgi("Demo veritabanı ve ML.NET modeli sıfırlandı.");
                VerileriYenile();
            };

            pnlDb.Controls.AddRange(new Control[] { _lblDbYolu, btnYedek, btnGeriYukle, btnDemoSifirla });
            tabDb.Controls.Add(pnlDb);
            tabs.TabPages.Add(tabDb);

            // 3. Sekme (DevExpress GridControl): Sadece yöneticinin görebildiği personel hesapları yönetimi.
            if (AppContextServices.YoneticiMi)
            {
                var tabPersonel = new XtraTabPage { Text = "Personel ve Rol Yönetimi" };
                var barP = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46 };
                var btnPEkle = UiHelper.StilButon("+ Yeni Personel", UiHelper.AccentEmerald, 135);
                btnPEkle.Click += (s, e) => PersonelEkleDialog();
                var btnPSil = UiHelper.StilButon("Seçili Hesabı Sil", UiHelper.AccentRose, 135);
                btnPSil.Click += (s, e) =>
                {
                    var idObj = _viewPersonel.GetFocusedRowCellValue("Id");
                    if (!(idObj is int id)) return;
                    if (!UiHelper.OnaySor("Seçili personel hesabı silinsin mi?")) return;
                    var res = AppContextServices.Auth.PersonelSil(id);
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
                    else UiHelper.Uyari(res.Mesaj);
                };
                barP.Controls.AddRange(new Control[] { btnPEkle, btnPSil });

                _gridPersonel = new GridControl { Dock = DockStyle.Fill };
                _viewPersonel = new GridView(_gridPersonel);
                _gridPersonel.MainView = _viewPersonel;
                UiHelper.GridViewStilUygula(_viewPersonel, false, false);

                tabPersonel.Controls.Add(_gridPersonel);
                tabPersonel.Controls.Add(barP);
                tabs.TabPages.Add(tabPersonel);
            }

            Controls.Add(tabs);
        }

        // Formdaki yapay zeka ve tema seçimlerini ayar nesnesine topladığımız metot.
        private AiAyarlariDto EkrandanAyarlariOku()
        {
            return new AiAyarlariDto
            {
                AktifSaglayici = Enum.TryParse(_cmbSaglayici.Text, out AiSaglayiciTipi t) ? t : AiSaglayiciTipi.YerelAkilliMotor,
                GeminiApiKey = _txtGeminiKey.Text.Trim(),
                GeminiModel = _txtGeminiModel.Text.Trim(),
                OpenAiApiKey = _txtOpenAiKey.Text.Trim(),
                OpenAiModel = _txtOpenAiModel.Text.Trim(),
                TemaAdi = string.IsNullOrWhiteSpace(_cmbTema.Text) ? "WXI" : _cmbTema.Text,
                PaletAdi = string.IsNullOrWhiteSpace(_cmbPalet.Text) ? "Default" : _cmbPalet.Text
            };
        }

        // Ayarları yerel dosyaya kaydedip seçilen DevExpress temasını anında uyguladığımız yer.
        private void AyarlariKaydet()
        {
            var ayar = EkrandanAyarlariOku();
            AyarYoneticisi.Kaydet(ayar);
            UserLookAndFeel.Default.SetSkinStyle(ayar.TemaAdi, ayar.PaletAdi);
            UiHelper.Bilgi("Ayarlar ve görünüm teması kaydedildi.");
        }

        // Yeni yönetici, resepsiyon veya antrenör hesabı oluşturduğumuz pencere.
        private void PersonelEkleDialog()
        {
            using (var dlg = new XtraForm { Text = "Yeni Personel Hesabı", Size = new Size(420, 320), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                var txtAd = new TextEdit { Dock = DockStyle.Fill };
                var txtSoyad = new TextEdit { Dock = DockStyle.Fill };
                var txtKAdi = new TextEdit { Dock = DockStyle.Fill };
                var txtParola = new TextEdit { Dock = DockStyle.Fill }; txtParola.Properties.UseSystemPasswordChar = true;
                var cmbRol = new ComboBoxEdit { Dock = DockStyle.Fill };
                cmbRol.Properties.Items.AddRange(Enum.GetNames(typeof(KullaniciRolu)));
                cmbRol.SelectedIndex = 1;

                var btn = UiHelper.StilButon("Hesap Oluştur", UiHelper.AccentEmerald, 140);
                btn.Click += (s, e) =>
                {
                    var res = AppContextServices.Auth.PersonelEkle(new Personel
                    {
                        Ad = txtAd.Text,
                        Soyad = txtSoyad.Text,
                        KullaniciAdi = txtKAdi.Text,
                        Rol = Enum.TryParse(cmbRol.Text, out KullaniciRolu r) ? r : KullaniciRolu.Resepsiyon,
                        GorevTanimi = cmbRol.Text
                    }, txtParola.Text);
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                tbl.Controls.Add(new LabelControl { Text = "Ad *:" }, 0, 0); tbl.Controls.Add(txtAd, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Soyad *:" }, 0, 1); tbl.Controls.Add(txtSoyad, 1, 1);
                tbl.Controls.Add(new LabelControl { Text = "Kullanıcı Adı *:" }, 0, 2); tbl.Controls.Add(txtKAdi, 1, 2);
                tbl.Controls.Add(new LabelControl { Text = "Parola *:" }, 0, 3); tbl.Controls.Add(txtParola, 1, 3);
                tbl.Controls.Add(new LabelControl { Text = "Rol:" }, 0, 4); tbl.Controls.Add(cmbRol, 1, 4);
                tbl.Controls.Add(btn, 1, 5);
                dlg.Controls.Add(tbl);
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Kayıtlı ayarları form alanlarına ve personel listesini tabloya doldurduğumuz kısım.
        public override void VerileriYenile()
        {
            var ayar = AyarYoneticisi.Yukle();
            _cmbSaglayici.SelectedItem = ayar.AktifSaglayici.ToString();
            _txtGeminiKey.Text = ayar.GeminiApiKey;
            _txtGeminiModel.Text = ayar.GeminiModel;
            _txtOpenAiKey.Text = ayar.OpenAiApiKey;
            _txtOpenAiModel.Text = ayar.OpenAiModel;
            _cmbTema.SelectedItem = string.IsNullOrWhiteSpace(ayar.TemaAdi) ? "WXI" : ayar.TemaAdi;
            _cmbPalet.SelectedItem = string.IsNullOrWhiteSpace(ayar.PaletAdi) ? "Default" : ayar.PaletAdi;

            if (_gridPersonel != null)
            {
                _gridPersonel.DataSource = AppContextServices.Auth.TumPersonelleriGetir().Select(p => new
                {
                    p.Id,
                    p.KullaniciAdi,
                    AdSoyad = p.AdSoyad,
                    Rol = p.RolBilgisiGetir(),
                    p.Telefon,
                    p.Eposta
                }).ToList();
                if (_viewPersonel.Columns["Id"] != null) _viewPersonel.Columns["Id"].Visible = false;
            }
        }
    }
}
