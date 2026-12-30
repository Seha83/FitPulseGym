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
    // Üyelerin salona turnike giriş-çıkışlarını (Check-In / Check-Out) takip ettiğimiz ekran.
    public class GirisCikisModule : BaseModuleControl
    {
        public override string ModulBasligi => "Turnike Giriş - Çıkış Takibi";

        private SearchLookUpEdit _cmbUye;
        private LabelControl _lblAnlikSayac;
        private GridControl _gridIceride, _gridGecmis;
        private GridView _viewIceride, _viewGecmis;

        public GirisCikisModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Hızlı turnike giriş barını ve içerideki/geçmiş kayıt tablolarını kurduğumuz bölüm.
        private void ArayuzOlustur()
        {
            // DevExpress SearchLookUpEdit: Üye arayıp tek tıkla giriş veya çıkış yaptığımız üst panel.
            var ustKart = new PanelControl { Dock = DockStyle.Top, Height = 72, Padding = new Padding(12) };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };

            var lbl = new LabelControl { Text = "Üye Seç / Ara (Kod veya Ad):", Padding = new Padding(0, 8, 8, 0) };
            lbl.Appearance.Font = new Font("Segoe UI Semibold", 9.5f);

            _cmbUye = new SearchLookUpEdit { Width = 300, Height = 30 };
            _cmbUye.Properties.NullText = "Üye seçin...";
            _cmbUye.Properties.DisplayMember = "Etiket";
            _cmbUye.Properties.ValueMember = "Id";

            var btnGiris = UiHelper.StilButon("✔ Giriş Yap (Check-In)", UiHelper.AccentEmerald, 165);
            btnGiris.Click += (s, e) => GirisIslemi();

            var btnCikis = UiHelper.StilButon("↩ Çıkış Yap (Check-Out)", UiHelper.AccentAmber, 175);
            btnCikis.Click += (s, e) => CikisIslemi();

            _lblAnlikSayac = new LabelControl { Text = "Şu An Salonda: 0 üye", Padding = new Padding(18, 7, 0, 0) };
            _lblAnlikSayac.Appearance.Font = new Font("Segoe UI Bold", 11f);
            _lblAnlikSayac.Appearance.ForeColor = UiHelper.AccentPurple;

            flow.Controls.AddRange(new Control[] { lbl, _cmbUye, btnGiris, btnCikis, _lblAnlikSayac });
            ustKart.Controls.Add(flow);

            // DevExpress GridControl: Solda şu an salonda olanları, sağda son 30 günlük giriş-çıkış geçmişini gösterdiğimiz bölüm.
            var split = new SplitContainerControl { Dock = DockStyle.Fill, SplitterPosition = 430 };

            var lblSol = new LabelControl { Text = "Şu An Salonda Bulunan Üyeler (Çift tıkla çıkış yap)", Dock = DockStyle.Top, Padding = new Padding(4, 6, 4, 6) };
            lblSol.Appearance.Font = new Font("Segoe UI Semibold", 10f);

            _gridIceride = new GridControl { Dock = DockStyle.Fill };
            _viewIceride = new GridView(_gridIceride);
            _gridIceride.MainView = _viewIceride;
            UiHelper.GridViewStilUygula(_viewIceride, false, false);
            _viewIceride.OptionsFind.AlwaysVisible = false;
            _viewIceride.DoubleClick += (s, e) =>
            {
                var uyeIdObj = _viewIceride.GetFocusedRowCellValue("UyeId");
                if (uyeIdObj is int uyeId)
                {
                    var res = AppContextServices.GirisCikis.CikisYap(uyeId);
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
                    else UiHelper.Uyari(res.Mesaj);
                }
            };

            split.Panel1.Controls.Add(_gridIceride);
            split.Panel1.Controls.Add(lblSol);

            var lblSag = new LabelControl { Text = "Son 30 Günlük Giriş - Çıkış Kayıtları", Dock = DockStyle.Top, Padding = new Padding(4, 6, 4, 6) };
            lblSag.Appearance.Font = new Font("Segoe UI Semibold", 10f);

            _gridGecmis = new GridControl { Dock = DockStyle.Fill };
            _viewGecmis = new GridView(_gridGecmis);
            _gridGecmis.MainView = _viewGecmis;
            UiHelper.GridViewStilUygula(_viewGecmis, true, true);

            split.Panel2.Controls.Add(_gridGecmis);
            split.Panel2.Controls.Add(lblSag);

            Controls.Add(split);
            Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            Controls.Add(ustKart);
        }

        // Turnike girişinde aktif üyelik kontrolü yapıp süresi dolmuş veya dondurulmuş üyeyi engellediğimiz kısım.
        private void GirisIslemi()
        {
            if (!(_cmbUye.EditValue is int uyeId))
            {
                UiHelper.Uyari("Lütfen giriş yapılacak üyeyi seçin.");
                return;
            }
            var res = AppContextServices.GirisCikis.GirisYap(uyeId);
            if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj, "Turnike Açıldı"); VerileriYenile(); }
            else UiHelper.Uyari(res.Mesaj, "Giriş Engellendi");
        }

        // Seçili üyenin salondan çıkışını kaydedip içeride kalma süresini kapattığımız metot.
        private void CikisIslemi()
        {
            if (!(_cmbUye.EditValue is int uyeId))
            {
                UiHelper.Uyari("Lütfen çıkış yapılacak üyeyi seçin.");
                return;
            }
            var res = AppContextServices.GirisCikis.CikisYap(uyeId);
            if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj, "Çıkış Kaydedildi"); VerileriYenile(); }
            else UiHelper.Uyari(res.Mesaj);
        }

        // Üye arama kutusunu, anlık salon sayacını ve iki hareket tablosunu güncellediğimiz yer.
        public override void VerileriYenile()
        {
            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir(true)
                .Select(u => new { u.Id, Etiket = $"{u.UyeKodu} — {u.AdSoyad} ({u.Telefon})" })
                .ToList();
            _cmbUye.Properties.DataSource = uyeler;

            var iceride = AppContextServices.GirisCikis.SuAnSalondakileriGetir();
            _lblAnlikSayac.Text = $"Şu An Salonda: {iceride.Count} üye";

            _gridIceride.DataSource = iceride.Select(g => new
            {
                g.UyeId,
                Kod = g.Uye?.UyeKodu,
                Uye = g.Uye?.AdSoyad,
                Giris = g.GirisZamani.ToString("HH:mm"),
                SureDk = g.IcerideKalmaDakika
            }).ToList();
            if (_viewIceride.Columns["UyeId"] != null) _viewIceride.Columns["UyeId"].Visible = false;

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
