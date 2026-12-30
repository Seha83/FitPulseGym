using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI.Modules
{
    // Üyelerin turnike giriş ve çıkış işlemlerini anlık olarak yöneten ve geçmiş hareketleri gösteren modüldür.
    public class GirisCikisModule : BaseModuleControl
    {
        // Üst başlık çubuğunda gösterilecek modül başlığını döndürür.
        public override string ModulBasligi => "Turnike Giriş - Çıkış Takibi";

        // Üye arama kutusu, anlık salon sayacı ve iki tablo bileşenini tutar.
        private SearchLookUpEdit _cmbUye;
        private LabelControl _lblAnlikSayac;
        private GridControl _gridIceride, _gridGecmis;
        private GridView _viewIceride, _viewGecmis;

        // Modül açıldığında yerleşim boşluklarını ayarlar, turnike arayüzünü kurar ve verileri yükler.
        public GirisCikisModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Üst hızlı turnike kontrol kartını ve ikiye bölünmüş içeridekiler ile geçmiş tablolarını oluşturur.
        private void ArayuzOlustur()
        {
            // Üye seçimi, giriş-çıkış butonları ve anlık sayaç için üst kart panelini hazırlar.
            var ustKart = new PanelControl { Dock = DockStyle.Top, Height = 72, Padding = new Padding(12) };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };

            // Üye seçim kutusunun açıklama etiketini oluşturur.
            var lbl = new LabelControl { Text = "Üye Seç / Ara (Kod veya Ad):", Padding = new Padding(0, 8, 8, 0) };
            lbl.Appearance.Font = new Font("Segoe UI Semibold", 9.5f);

            // Kod veya isimle hızlı üye araması yapılabilen açılır arama kutusunu oluşturur.
            _cmbUye = new SearchLookUpEdit { Width = 300, Height = 30 };
            _cmbUye.Properties.NullText = "Üye seçin...";
            _cmbUye.Properties.DisplayMember = "Etiket";
            _cmbUye.Properties.ValueMember = "Id";

            // Seçili üyenin salona girişini kaydeden turnike giriş butonunu ekler.
            var btnGiris = UiHelper.StilButon("✔ Giriş Yap (Check-In)", UiHelper.AccentEmerald, 165);
            btnGiris.Click += (s, e) => GirisIslemi();

            // Seçili üyenin salondan çıkışını kaydeden turnike çıkış butonunu ekler.
            var btnCikis = UiHelper.StilButon("↩ Çıkış Yap (Check-Out)", UiHelper.AccentAmber, 175);
            btnCikis.Click += (s, e) => CikisIslemi();

            // Salonda o anda bulunan üye sayısını vurgulayan etiketi hazırlar.
            _lblAnlikSayac = new LabelControl { Text = "Şu An Salonda: 0 üye", Padding = new Padding(18, 7, 0, 0) };
            _lblAnlikSayac.Appearance.Font = new Font("Segoe UI Bold", 11f);
            _lblAnlikSayac.Appearance.ForeColor = UiHelper.AccentPurple;

            flow.Controls.AddRange(new Control[] { lbl, _cmbUye, btnGiris, btnCikis, _lblAnlikSayac });
            ustKart.Controls.Add(flow);

            // Ekranı solda şu an salonda olanlar, sağda son otuz günlük hareketler olacak şekilde böler.
            var split = new SplitContainerControl { Dock = DockStyle.Fill, SplitterPosition = 430 };

            // Sol panelin başlığını oluşturur.
            var lblSol = new LabelControl { Text = "Şu An Salonda Bulunan Üyeler (Çift tıkla çıkış yap)", Dock = DockStyle.Top, Padding = new Padding(4, 6, 4, 6) };
            lblSol.Appearance.Font = new Font("Segoe UI Semibold", 10f);

            // Halen içeride olan üyeleri listeleyen ve çift tıklamayla hızlı çıkış yaptıran tabloyu kurar.
            _gridIceride = new GridControl { Dock = DockStyle.Fill };
            _viewIceride = new GridView(_gridIceride);
            _gridIceride.MainView = _viewIceride;
            UiHelper.GridViewStilUygula(_viewIceride, false, false);
            _viewIceride.OptionsFind.AlwaysVisible = false;
            _viewIceride.DoubleClick += (s, e) =>
            {
                // Çift tıklanan satırdaki üye kimliği geçerliyse çıkış işlemini hemen gerçekleştirir.
                var uyeIdObj = _viewIceride.GetFocusedRowCellValue("UyeId");
                if (uyeIdObj is int uyeId)
                {
                    var res = AppContextServices.GirisCikis.CikisYap(uyeId);
                    // Çıkış başarılıysa bilgi gösterip tabloları yeniler, aksi halde uyarı verir.
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
                    else UiHelper.Uyari(res.Mesaj);
                }
            };

            split.Panel1.Controls.Add(_gridIceride);
            split.Panel1.Controls.Add(lblSol);

            // Sağ panelin başlığını oluşturur.
            var lblSag = new LabelControl { Text = "Son 30 Günlük Giriş - Çıkış Kayıtları", Dock = DockStyle.Top, Padding = new Padding(4, 6, 4, 6) };
            lblSag.Appearance.Font = new Font("Segoe UI Semibold", 10f);

            // Son otuz günün tüm turnike hareketlerini listeleyecek sağ tabloyu oluşturur.
            _gridGecmis = new GridControl { Dock = DockStyle.Fill };
            _viewGecmis = new GridView(_gridGecmis);
            _gridGecmis.MainView = _viewGecmis;
            UiHelper.GridViewStilUygula(_viewGecmis, true, true);

            split.Panel2.Controls.Add(_gridGecmis);
            split.Panel2.Controls.Add(lblSag);

            // Bölünmüş tabloları, ara boşluğu ve üst turnike kartını ekrana yerleştirir.
            Controls.Add(split);
            Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            Controls.Add(ustKart);
        }

        // Seçili üyenin üyelik durumunu kontrol ettirerek turnike giriş kaydı oluşturur.
        private void GirisIslemi()
        {
            // Üye seçilmediyse kullanıcıyı uyarıp işlemi durdurur.
            if (!(_cmbUye.EditValue is int uyeId))
            {
                UiHelper.Uyari("Lütfen giriş yapılacak üyeyi seçin.");
                return;
            }
            // Giriş servisini çağırır ve turnikenin onay veya ret mesajını kullanıcıya gösterir.
            var res = AppContextServices.GirisCikis.GirisYap(uyeId);
            if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj, "Turnike Açıldı"); VerileriYenile(); }
            else UiHelper.Uyari(res.Mesaj, "Giriş Engellendi");
        }

        // Seçili üye için salondan çıkış kaydını işler.
        private void CikisIslemi()
        {
            // Üye seçilmediyse kullanıcıyı uyarıp işlemi sonlandırır.
            if (!(_cmbUye.EditValue is int uyeId))
            {
                UiHelper.Uyari("Lütfen çıkış yapılacak üyeyi seçin.");
                return;
            }
            // Çıkış servisini çağırır ve işlem başarılıysa tabloları yeniler.
            var res = AppContextServices.GirisCikis.CikisYap(uyeId);
            if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj, "Çıkış Kaydedildi"); VerileriYenile(); }
            else UiHelper.Uyari(res.Mesaj);
        }

        // Aktif üye listesini, şu an salonda bulunanları ve son otuz günlük hareketleri yeniler.
        public override void VerileriYenile()
        {
            // Üstteki arama kutusunu aktif üyelerin kod, ad ve telefon bilgileriyle doldurur.
            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir(true)
                .Select(u => new { u.Id, Etiket = $"{u.UyeKodu} — {u.AdSoyad} ({u.Telefon})" })
                .ToList();
            _cmbUye.Properties.DataSource = uyeler;

            // Halen salonda bulunan üyeleri çekip anlık kişi sayacını günceller.
            var iceride = AppContextServices.GirisCikis.SuAnSalondakileriGetir();
            _lblAnlikSayac.Text = $"Şu An Salonda: {iceride.Count} üye";

            // İçerideki üyeleri giriş saati ve içeride kalma süresiyle sol tabloya bağlar.
            _gridIceride.DataSource = iceride.Select(g => new
            {
                g.UyeId,
                Kod = g.Uye?.UyeKodu,
                Uye = g.Uye?.AdSoyad,
                Giris = g.GirisZamani.ToString("HH:mm"),
                SureDk = g.IcerideKalmaDakika
            }).ToList();
            // Teknik üye kimliği sütununu sol tabloda gizler.
            if (_viewIceride.Columns["UyeId"] != null) _viewIceride.Columns["UyeId"].Visible = false;

            // Son otuz günün giriş-çıkış hareketlerini sağdaki geçmiş tablosuna doldurur.
            var gecmis = AppContextServices.GirisCikis.SonKayitlariGetir(30);
            _gridGecmis.DataSource = gecmis.Select(g => new
            {
                Kod = g.Uye?.UyeKodu,
                Uye = g.Uye?.AdSoyad,
                Giris = g.GirisZamani.ToString("dd.MM.yyyy HH:mm"),
                Cikis = g.CikisZamani.HasValue ? g.CikisZamani.Value.ToString("HH:mm") : "İçeride",
                SureDk = g.IcerideKalmaDakika,
                Not = g.TurnikeNotu
            }).ToList();
        }
    }
}
