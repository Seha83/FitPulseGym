using System;
using System.Drawing;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI.Forms
{
    // Personel kullanıcı adı ve parolası ile rol tabanlı sistem girişi sağlayan form sınıfıdır.
    public class GirisForm : XtraForm
    {
        // Giriş formundaki metin kutuları, giriş butonu ve hata etiketi alanlarını tutar.
        private TextEdit _txtKullaniciAdi;
        private TextEdit _txtParola;
        private SimpleButton _btnGiris;
        private LabelControl _lblHata;

        // Giriş penceresinin başlık ve boyut özelliklerini ayarlayıp arayüzü oluşturur.
        public GirisForm()
        {
            Text = "FitPulse Gym Manager — Sistem Girişi";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            ClientSize = new Size(760, 440);
            ArayuzOlustur();
        }

        // Sol taraftaki marka tanıtım panelini ve sağ taraftaki giriş formunu oluşturur.
        private void ArayuzOlustur()
        {
            // Sol tarafta uygulama logosunu ve temel özelliklerini gösteren koyu renkli marka panelini oluşturur.
            var solPanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = 310,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(28, 42, 24, 24)
            };

            // Marka başlığını, alt başlığı, sistem açıklamasını ve öne çıkan özellik listesini hazırlar.
            var lblMarka = new Label
            {
                Text = "FITPULSE",
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI Black", 26f),
                AutoSize = true,
                Location = new Point(28, 44)
            };

            var lblAlt = new Label
            {
                Text = "GYM MANAGER",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 13f),
                AutoSize = true,
                Location = new Point(31, 92)
            };

            var lblAciklama = new Label
            {
                Text = "Yapay Zeka Destekli\nAkıllı Spor Salonu Üyelik,\nÖdeme, Ders ve Gelişim\nYönetim Sistemi",
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 10.5f),
                AutoSize = true,
                Location = new Point(31, 145)
            };

            var lblOzellikler = new Label
            {
                Text = "• DevExpress 26.2 WXI Modern Arayüz\n• .NET 10 + EF Core 10 (11 Tablo)\n• ML.NET 4 Kayıp Riski Tahmini\n• Gemini / OpenAI AI Koç\n• Resmi XtraReports PDF Çıktıları",
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 9f),
                AutoSize = true,
                Location = new Point(31, 275)
            };

            solPanel.Controls.AddRange(new Control[] { lblMarka, lblAlt, lblAciklama, lblOzellikler });

            // Sağ tarafta kullanıcı giriş alanlarını barındıran ana paneli oluşturur.
            var sagPanel = new PanelControl
            {
                Dock = DockStyle.Fill,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
                Padding = new Padding(40, 36, 40, 24)
            };

            // Giriş formunun karşılama başlığını ve yönlendirme alt yazısını oluşturur.
            var lblBaslik = new LabelControl
            {
                Text = "Hoş Geldiniz",
                Location = new Point(40, 36)
            };
            lblBaslik.Appearance.Font = new Font("Segoe UI Bold", 18f);

            var lblAltBaslik = new LabelControl
            {
                Text = "Devam etmek için personel hesabınızla giriş yapın.",
                Location = new Point(40, 72)
            };
            lblAltBaslik.Appearance.Font = new Font("Segoe UI", 9.5f);
            lblAltBaslik.Appearance.ForeColor = Color.Gray;

            // Kullanıcı adı etiketini ve metin giriş kutusunu yapılandırır.
            var lblKAdi = new LabelControl { Text = "Kullanıcı Adı", Location = new Point(40, 118) };
            lblKAdi.Appearance.Font = new Font("Segoe UI Semibold", 9.5f);

            _txtKullaniciAdi = new TextEdit
            {
                Location = new Point(40, 140),
                Size = new Size(360, 30),
                Text = "admin"
            };
            _txtKullaniciAdi.Properties.NullValuePrompt = "Kullanıcı adınızı girin...";
            _txtKullaniciAdi.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);

            // Parola etiketini ve karakterleri gizleyen parola giriş kutusunu yapılandırır.
            var lblParola = new LabelControl { Text = "Parola", Location = new Point(40, 186) };
            lblParola.Appearance.Font = new Font("Segoe UI Semibold", 9.5f);

            _txtParola = new TextEdit
            {
                Location = new Point(40, 208),
                Size = new Size(360, 30),
                Text = "1234"
            };
            _txtParola.Properties.UseSystemPasswordChar = true;
            _txtParola.Properties.NullValuePrompt = "Parolanızı girin...";
            _txtParola.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);

            // Hatalı giriş durumlarında kırmızı uyarı mesajı gösterecek etiketi oluşturur.
            _lblHata = new LabelControl
            {
                Text = string.Empty,
                Location = new Point(40, 248),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 360
            };
            _lblHata.Appearance.ForeColor = UiHelper.AccentRose;
            _lblHata.Appearance.Font = new Font("Segoe UI Semibold", 9f);

            // Kimlik doğrulama işlemini tetikleyen ana giriş butonunu oluşturup tıklama olayını bağlar.
            _btnGiris = UiHelper.StilButon("Sisteme Giriş Yap", UiHelper.AccentBlue, 360);
            _btnGiris.Height = 38;
            _btnGiris.Location = new Point(40, 278);
            _btnGiris.Click += (s, e) => GirisIslemiYap();

            // Test ve sunum kolaylığı için farklı rolleri tek tıkla dolduran hızlı demo butonlarını ekler.
            var lblDemo = new LabelControl
            {
                Text = "Hızlı Demo Hesapları (Parola: 1234):",
                Location = new Point(40, 336)
            };
            lblDemo.Appearance.Font = new Font("Segoe UI", 8.5f);
            lblDemo.Appearance.ForeColor = Color.Gray;

            var btnAdmin = UiHelper.StilButon("Yönetici", null, 112);
            btnAdmin.Location = new Point(40, 360);
            btnAdmin.Click += (s, e) => { _txtKullaniciAdi.Text = "admin"; _txtParola.Text = "1234"; };

            var btnResepsiyon = UiHelper.StilButon("Resepsiyon", null, 116);
            btnResepsiyon.Location = new Point(160, 360);
            btnResepsiyon.Click += (s, e) => { _txtKullaniciAdi.Text = "resepsiyon"; _txtParola.Text = "1234"; };

            var btnAntrenor = UiHelper.StilButon("Antrenör", null, 116);
            btnAntrenor.Location = new Point(284, 360);
            btnAntrenor.Click += (s, e) => { _txtKullaniciAdi.Text = "antrenor"; _txtParola.Text = "1234"; };

            // Oluşturulan tüm kontrolleri panellere ekler ve Enter tuşunu giriş butonuna bağlar.
            sagPanel.Controls.AddRange(new Control[]
            {
                lblBaslik, lblAltBaslik, lblKAdi, _txtKullaniciAdi,
                lblParola, _txtParola, _lblHata, _btnGiris,
                lblDemo, btnAdmin, btnResepsiyon, btnAntrenor
            });

            Controls.Add(sagPanel);
            Controls.Add(solPanel);

            AcceptButton = _btnGiris;
        }

        // Girilen kullanıcı adı ve parolayı doğrulayarak başarılı girişte oturumu başlatır.
        private void GirisIslemiYap()
        {
            _lblHata.Text = string.Empty;
            var sonuc = AppContextServices.Auth.GirisYap(_txtKullaniciAdi.Text, _txtParola.Text);
            // Giriş başarısızsa hata mesajını gösterir ve parola kutusuna tekrar odaklanır.
            if (!sonuc.BasariliMi)
            {
                _lblHata.Text = sonuc.Mesaj;
                _txtParola.SelectAll();
                _txtParola.Focus();
                return;
            }

            // Doğrulanan personeli aktif oturum kullanıcısı olarak kaydeder ve formu onaylayarak kapatır.
            AppContextServices.AktifKullanici = sonuc.Veri;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
