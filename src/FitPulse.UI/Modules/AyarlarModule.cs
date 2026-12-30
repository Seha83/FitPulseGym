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
    // Yapay zeka API ayarlarını, görünüm temasını, veritabanı yedeğini ve personel hesaplarını yöneten modüldür.
    public class AyarlarModule : BaseModuleControl
    {
        // Üst başlık çubuğunda gösterilecek modül başlığını döndürür.
        public override string ModulBasligi => "Sistem, Yapay Zeka ve Veritabanı Ayarları";

        // Ayar giriş kutuları, veritabanı bilgi etiketi ve personel tablosu bileşenlerini tutar.
        private ComboBoxEdit _cmbSaglayici, _cmbTema, _cmbPalet;
        private TextEdit _txtGeminiKey, _txtGeminiModel, _txtOpenAiKey, _txtOpenAiModel;
        private LabelControl _lblDbYolu;
        private GridControl _gridPersonel;
        private GridView _viewPersonel;

        // Modül açıldığında yerleşimi ayarlar, sekmeli arayüzü kurar ve mevcut ayarları yükler.
        public AyarlarModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Yapay zeka, veritabanı yedekleme ve personel yönetimi sekmelerini ekrana yerleştirir.
        private void ArayuzOlustur()
        {
            // Ayar kategorilerini ayrı sekmelerde göstermek için sekme kontrolünü oluşturur.
            var tabs = new XtraTabControl { Dock = DockStyle.Fill };

            // Yapay zeka API ve görünüm teması ayarlarının yer aldığı ilk sekmeyi oluşturur.
            var tabAi = new XtraTabPage { Text = "Yapay Zeka API ve Görünüm" };
            var tbl = new TableLayoutPanel { Dock = DockStyle.Top, Height = 395, ColumnCount = 2, RowCount = 9, Padding = new Padding(18) };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            // Kullanılacak yapay zeka sağlayıcısını seçmek için açılır listeyi doldurur.
            _cmbSaglayici = new ComboBoxEdit { Dock = DockStyle.Fill };
            _cmbSaglayici.Properties.Items.AddRange(Enum.GetNames(typeof(AiSaglayiciTipi)));
            _cmbSaglayici.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

            // Google Gemini API anahtarı ve model adı için giriş alanlarını oluşturur.
            _txtGeminiKey = new TextEdit { Dock = DockStyle.Fill };
            _txtGeminiKey.Properties.UseSystemPasswordChar = true;
            _txtGeminiKey.Properties.NullValuePrompt = "Google AI Studio API Anahtarı (yalnızca yerel saklanır)...";

            _txtGeminiModel = new TextEdit { Dock = DockStyle.Fill, Text = "gemini-2.0-flash" };

            // OpenAI API anahtarı ve model adı için giriş alanlarını oluşturur.
            _txtOpenAiKey = new TextEdit { Dock = DockStyle.Fill };
            _txtOpenAiKey.Properties.UseSystemPasswordChar = true;
            _txtOpenAiKey.Properties.NullValuePrompt = "OpenAI API Anahtarı (yalnızca yerel saklanır)...";

            _txtOpenAiModel = new TextEdit { Dock = DockStyle.Fill, Text = "gpt-4o-mini" };

            // DevExpress arayüz temasını seçmek için tema listesini doldurur.
            _cmbTema = new ComboBoxEdit { Dock = DockStyle.Fill };
            _cmbTema.Properties.Items.AddRange(new[]
            {
                "WXI", "WXI Compact", "Office 2019 Colorful", "Office 2019 Black",
                "Office 2019 Dark Gray", "Basic", "The Bezier", "Visual Studio 2013 Dark"
            });
            _cmbTema.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

            // Seçili temaya uygulanacak renk paleti seçeneklerini doldurur.
            _cmbPalet = new ComboBoxEdit { Dock = DockStyle.Fill };
            _cmbPalet.Properties.Items.AddRange(new[]
            {
                "Default", "Darkness", "Freshness", "Clearness", "Sharpness", "Calmness"
            });
            _cmbPalet.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

            // Ayarları kaydetme ve yapay zeka bağlantısını test etme butonlarını hazırlar.
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill };
            var btnKaydet = UiHelper.StilButon("Ayarları Kaydet ve Uygula", UiHelper.AccentEmerald, 195);
            btnKaydet.Click += (s, e) => AyarlariKaydet();

            // Girilen API bilgileriyle yapay zeka servisini asenkron olarak sınayan test butonunu oluşturur.
            var btnTest = UiHelper.StilButon("AI Bağlantısını Test Et", UiHelper.AccentBlue, 175);
            btnTest.Click += async (s, e) =>
            {
                // Test sırasında tekrar tıklamayı önlemek için butonu devre dışı bırakır.
                btnTest.Enabled = false;
                // Yapay zeka bağlantısını test eder ve işlem bitince butonu tekrar etkinleştirir.
                try
                {
                    var sonuc = await AppContextServices.AiCoach.BaglantiTestiAsync(EkrandanAyarlariOku());
                    // Bağlantı başarılıysa bilgi, başarısızsa uyarı mesajı gösterir.
                    if (sonuc.BasariliMi) UiHelper.Bilgi(sonuc.Mesaj, "AI Bağlantı Testi");
                    else UiHelper.Uyari(sonuc.Mesaj, "AI Bağlantı Testi");
                }
                finally { btnTest.Enabled = true; }
            };
            flow.Controls.AddRange(new Control[] { btnKaydet, btnTest });

            // API anahtarlarının yalnızca yerel bilgisayarda saklandığını belirten güvenlik notunu oluşturur.
            var lblGuvenlik = new LabelControl
            {
                Text = $"Güvenlik: API anahtarları yalnızca bu bilgisayarda ({AppPaths.AiSettingsFilePath}) saklanır ve GitHub'a yüklenmez.",
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Dock = DockStyle.Fill
            };
            lblGuvenlik.Appearance.ForeColor = UiHelper.AccentEmerald;

            // Hazırlanan tüm etiket ve giriş kontrollerini ilk sekmedeki tabloya yerleştirir.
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

            // SQLite veritabanı yedekleme, geri yükleme ve demo veri sıfırlama sekmesini oluşturur.
            var tabDb = new XtraTabPage { Text = "Veritabanı Yedekleme ve Demo Veri" };
            var pnlDb = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(18) };

            // Aktif veritabanı dosyasının bilgisayardaki yolunu ekranda gösterir.
            _lblDbYolu = new LabelControl { Text = $"Aktif SQLite Dosyası: {AppPaths.DatabaseFilePath}" };
            _lblDbYolu.Appearance.Font = new Font("Segoe UI Semibold", 9.5f);

            // Veritabanının kopyasını kullanıcının seçeceği konuma kaydeden yedek alma butonunu oluşturur.
            var btnYedek = UiHelper.StilButon("SQLite Yedeği Al (.db)", UiHelper.AccentBlue, 220);
            btnYedek.Click += (s, e) =>
            {
                // Kullanıcıya hedef dosya seçtirmek için kaydetme penceresi açar.
                using (var sfd = new SaveFileDialog { Filter = "SQLite Veritabanı (*.db)|*.db", FileName = $"fitpulse_yedek_{DateTime.Now:yyyyMMdd_HHmm}.db" })
                {
                    // Kullanıcı bir dosya yolu onayladıysa yedeği oluşturup bilgi mesajı verir.
                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        VeritabaniYedekYoneticisi.YedekAl(sfd.FileName);
                        UiHelper.Bilgi("Veritabanı başarıyla yedeklendi:\n" + sfd.FileName);
                    }
                }
            };

            // Yalnızca yöneticilerin kullanabileceği yedekten geri yükleme butonunu oluşturur.
            var btnGeriYukle = UiHelper.StilButon("Yedekten Geri Yükle", UiHelper.AccentAmber, 220);
            btnGeriYukle.Visible = AppContextServices.YoneticiMi;
            btnGeriYukle.Click += (s, e) =>
            {
                // Geri yüklenecek veritabanı yedeğini seçmek için dosya açma penceresi gösterir.
                using (var ofd = new OpenFileDialog { Filter = "SQLite Veritabanı (*.db)|*.db" })
                {
                    // Dosya seçilip kullanıcı onay verdiğinde mevcut veritabanını yedekle değiştirir.
                    if (ofd.ShowDialog() == DialogResult.OK && UiHelper.OnaySor("Mevcut veritabanı seçili yedekle değiştirilecek. Devam edilsin mi?"))
                    {
                        VeritabaniYedekYoneticisi.YedektenGeriYukle(ofd.FileName);
                        UiHelper.Bilgi("Yedek geri yüklendi. Veriler yenilenecektir.");
                    }
                }
            };

            // Yalnızca yöneticilerin görebileceği demo verilerini sıfırlama butonunu oluşturur.
            var btnDemoSifirla = UiHelper.StilButon("Demo Verilerini Sıfırla & Yeniden Yükle", UiHelper.AccentRose, 280);
            btnDemoSifirla.Visible = AppContextServices.YoneticiMi;
            btnDemoSifirla.Click += (s, e) =>
            {
                // Tüm verileri sıfırlamadan önce kullanıcıdan kesin onay ister.
                if (!UiHelper.OnaySor("Tüm veritabanı silinip başlangıç demo verileri yeniden yüklenecek. Emin misiniz?")) return;
                // Veritabanını baştan oluşturup örnek verileri yükler ve ML.NET modelini yeniden eğitir.
                DatabaseSeeder.BaslatVeTohumla(zorlaSifirla: true);
                AppContextServices.Churn.ModeliEgitVeKaydet();
                UiHelper.Bilgi("Demo veritabanı ve ML.NET modeli sıfırlandı.");
                VerileriYenile();
            };

            // Veritabanı araçlarını ikinci sekmeye ekler.
            pnlDb.Controls.AddRange(new Control[] { _lblDbYolu, btnYedek, btnGeriYukle, btnDemoSifirla });
            tabDb.Controls.Add(pnlDb);
            tabs.TabPages.Add(tabDb);

            // Giriş yapan kullanıcı yöneticiyse personel hesapları yönetim sekmesini oluşturur.
            if (AppContextServices.YoneticiMi)
            {
                // Personel ekleme ve silme butonlarını içeren araç çubuğunu hazırlar.
                var tabPersonel = new XtraTabPage { Text = "Personel ve Rol Yönetimi" };
                var barP = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46 };
                var btnPEkle = UiHelper.StilButon("+ Yeni Personel", UiHelper.AccentEmerald, 135);
                btnPEkle.Click += (s, e) => PersonelEkleDialog();
                var btnPSil = UiHelper.StilButon("Seçili Hesabı Sil", UiHelper.AccentRose, 135);
                btnPSil.Click += (s, e) =>
                {
                    // Tabloda seçili personelin kimliğini kontrol eder, yoksa işlemi durdurur.
                    var idObj = _viewPersonel.GetFocusedRowCellValue("Id");
                    if (!(idObj is int id)) return;
                    // Personel hesabını silmeden önce kullanıcıdan onay alır.
                    if (!UiHelper.OnaySor("Seçili personel hesabı silinsin mi?")) return;
                    // Seçili personeli sistemden siler ve sonuca göre kullanıcıyı bilgilendirir.
                    var res = AppContextServices.Auth.PersonelSil(id);
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
                    else UiHelper.Uyari(res.Mesaj);
                };
                barP.Controls.AddRange(new Control[] { btnPEkle, btnPSil });

                // Personel hesaplarını listeleyecek tabloyu oluşturur ve sekme içine yerleştirir.
                _gridPersonel = new GridControl { Dock = DockStyle.Fill };
                _viewPersonel = new GridView(_gridPersonel);
                _gridPersonel.MainView = _viewPersonel;
                UiHelper.GridViewStilUygula(_viewPersonel, false, false);

                tabPersonel.Controls.Add(_gridPersonel);
                tabPersonel.Controls.Add(barP);
                tabs.TabPages.Add(tabPersonel);
            }

            // Tüm sekmeleri barındıran kontrolü modül ekranına ekler.
            Controls.Add(tabs);
        }

        // Ekrandaki kutulardan yapay zeka ve tema ayarlarını okuyup DTO nesnesi olarak döndürür.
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

        // Okunan ayarları yerel dosyaya kaydeder ve seçilen DevExpress temasını anında uygular.
        private void AyarlariKaydet()
        {
            var ayar = EkrandanAyarlariOku();
            AyarYoneticisi.Kaydet(ayar);
            UserLookAndFeel.Default.SetSkinStyle(ayar.TemaAdi, ayar.PaletAdi);
            UiHelper.Bilgi("Ayarlar ve görünüm teması kaydedildi.");
        }

        // Yeni personel hesabı oluşturmak için bilgi giriş penceresi açar.
        private void PersonelEkleDialog()
        {
            // Sabit boyutlu personel ekleme penceresini oluşturur ve kapanınca temizler.
            using (var dlg = new XtraForm { Text = "Yeni Personel Hesabı", Size = new Size(420, 320), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                // Form alanlarını iki sütunlu düzene yerleştiren tabloyu oluşturur.
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                // Personel ad, soyad, kullanıcı adı, parola ve rol seçim alanlarını tanımlar.
                var txtAd = new TextEdit { Dock = DockStyle.Fill };
                var txtSoyad = new TextEdit { Dock = DockStyle.Fill };
                var txtKAdi = new TextEdit { Dock = DockStyle.Fill };
                var txtParola = new TextEdit { Dock = DockStyle.Fill }; txtParola.Properties.UseSystemPasswordChar = true;
                var cmbRol = new ComboBoxEdit { Dock = DockStyle.Fill };
                cmbRol.Properties.Items.AddRange(Enum.GetNames(typeof(KullaniciRolu)));
                cmbRol.SelectedIndex = 1;

                // Yeni personel hesabını yetki servisi üzerinden kaydedecek butonu hazırlar.
                var btn = UiHelper.StilButon("Hesap Oluştur", UiHelper.AccentEmerald, 140);
                btn.Click += (s, e) =>
                {
                    // Formdaki bilgilerle personel nesnesini oluşturup parolasıyla birlikte kaydeder.
                    var res = AppContextServices.Auth.PersonelEkle(new Personel
                    {
                        Ad = txtAd.Text,
                        Soyad = txtSoyad.Text,
                        KullaniciAdi = txtKAdi.Text,
                        Rol = Enum.TryParse(cmbRol.Text, out KullaniciRolu r) ? r : KullaniciRolu.Resepsiyon,
                        GorevTanimi = cmbRol.Text
                    }, txtParola.Text);
                    // Hesap açıldıysa pencereyi onaylı kapatır, hata varsa uyarı gösterir.
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                // Etiketleri, giriş alanlarını ve onay butonunu pencere tablosuna yerleştirir.
                tbl.Controls.Add(new LabelControl { Text = "Ad *:" }, 0, 0); tbl.Controls.Add(txtAd, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Soyad *:" }, 0, 1); tbl.Controls.Add(txtSoyad, 1, 1);
                tbl.Controls.Add(new LabelControl { Text = "Kullanıcı Adı *:" }, 0, 2); tbl.Controls.Add(txtKAdi, 1, 2);
                tbl.Controls.Add(new LabelControl { Text = "Parola *:" }, 0, 3); tbl.Controls.Add(txtParola, 1, 3);
                tbl.Controls.Add(new LabelControl { Text = "Rol:" }, 0, 4); tbl.Controls.Add(cmbRol, 1, 4);
                tbl.Controls.Add(btn, 1, 5);
                dlg.Controls.Add(tbl);
                // Yeni personel eklendiyse personel listesini günceller.
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Kayıtlı sistem ayarlarını forma doldurur ve yönetici ekranındaki personel tablosunu günceller.
        public override void VerileriYenile()
        {
            // Yerel ayar dosyasından mevcut yapay zeka ve tema bilgilerini yükleyip kutulara yazar.
            var ayar = AyarYoneticisi.Yukle();
            _cmbSaglayici.SelectedItem = ayar.AktifSaglayici.ToString();
            _txtGeminiKey.Text = ayar.GeminiApiKey;
            _txtGeminiModel.Text = ayar.GeminiModel;
            _txtOpenAiKey.Text = ayar.OpenAiApiKey;
            _txtOpenAiModel.Text = ayar.OpenAiModel;
            _cmbTema.SelectedItem = string.IsNullOrWhiteSpace(ayar.TemaAdi) ? "WXI" : ayar.TemaAdi;
            _cmbPalet.SelectedItem = string.IsNullOrWhiteSpace(ayar.PaletAdi) ? "Default" : ayar.PaletAdi;

            // Personel tablosu oluşturulduysa veritabanındaki tüm personelleri listeleyip Id sütununu gizler.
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
