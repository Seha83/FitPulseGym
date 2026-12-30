using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using FitPulse.Entities.Enums;
using FitPulse.UI.Forms;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI.Modules
{
    // Salon üyelerini listelediğimiz, aradığımız, profil açtığımız ve hızlı turnike girişi yaptığımız ekran.
    public class UyelerModule : BaseModuleControl
    {
        public override string ModulBasligi => "Üye Yönetimi";

        private GridControl _grid;
        private GridView _view;

        // Üye tablosundaki her bir satırda gösterilen özet bilgileri tutan yardımcı sınıf.
        private class UyeSatir
        {
            public int Id { get; set; }
            public string UyeKodu { get; set; }
            public string AdSoyad { get; set; }
            public string TcKimlikNo { get; set; }
            public string Telefon { get; set; }
            public string Hedef { get; set; }
            public string AktifPaket { get; set; }
            public string UyelikDurumu { get; set; }
            public int KalanGun { get; set; }
            public bool AktifMi { get; set; }
        }

        public UyelerModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Üye işlem butonlarını ve ana üye listesi tablosunu kurduğumuz bölüm.
        private void ArayuzOlustur()
        {
            // Yetkiye göre görünen üye ekleme, düzenleme, hızlı giriş ve PDF/Excel aktarma barı.
            var ustBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 46,
                FlowDirection = FlowDirection.LeftToRight
            };

            bool duzenlemeYetkisi = AppContextServices.ResepsiyonVeyaUstuMu;

            var btnEkle = UiHelper.StilButon("+ Yeni Üye", UiHelper.AccentEmerald, 120);
            btnEkle.Visible = duzenlemeYetkisi;
            btnEkle.Click += (s, e) => { using (var f = new UyeDetayForm()) if (f.ShowDialog() == DialogResult.OK) VerileriYenile(); };

            var btnDetay = UiHelper.StilButon("Profili Aç / Düzenle", UiHelper.AccentBlue, 150);
            btnDetay.Click += (s, e) => SeciliUyeyiAc();

            var btnSil = UiHelper.StilButon("Seçili Üyeyi Sil", UiHelper.AccentRose, 130);
            btnSil.Visible = AppContextServices.YoneticiMi;
            btnSil.Click += (s, e) => SeciliUyeyiSil();

            var btnGiris = UiHelper.StilButon("Hızlı Turnike Giriş", UiHelper.AccentPurple, 145);
            btnGiris.Visible = duzenlemeYetkisi;
            btnGiris.Click += (s, e) => HizliTurnikeGiris();

            var btnPdf = UiHelper.StilButon("PDF Dışa Aktar", null, 125);
            btnPdf.Click += (s, e) => UiHelper.GridPdfDisaAktar(_grid, "FitPulse_Uyeler");

            var btnExcel = UiHelper.StilButon("Excel Aktar", null, 115);
            btnExcel.Click += (s, e) => UiHelper.GridExcelDisaAktar(_grid, "FitPulse_Uyeler");

            var btnYenile = UiHelper.StilButon("Yenile", null, 90);
            btnYenile.Click += (s, e) => VerileriYenile();

            ustBar.Controls.AddRange(new Control[] { btnEkle, btnDetay, btnSil, btnGiris, btnPdf, btnExcel, btnYenile });

            // DevExpress GridControl: Üyeleri tabloda listelediğimiz, grupladığımız ve dışa aktardığımız bölüm.
            _grid = new GridControl { Dock = DockStyle.Fill };
            _view = new GridView(_grid);
            _grid.MainView = _view;
            UiHelper.GridViewStilUygula(_view, grupPanelGoster: true, footerGoster: true);
            _view.DoubleClick += (s, e) => SeciliUyeyiAc();
            _view.RowStyle += View_RowStyle;

            Controls.Add(_grid);
            Controls.Add(ustBar);
        }

        // Süresi dolmuş üyeleri kırmızı, dondurulmuş üyeleri sarı renkle vurguladığımız satır renklendirme olayı.
        private void View_RowStyle(object sender, RowStyleEventArgs e)
        {
            if (e.RowHandle < 0) return;
            var durum = _view.GetRowCellValue(e.RowHandle, nameof(UyeSatir.UyelikDurumu))?.ToString();
            if (durum == "Süresi Dolmuş")
                e.Appearance.ForeColor = UiHelper.AccentRose;
            else if (durum == "Dondurulmuş")
                e.Appearance.ForeColor = UiHelper.AccentAmber;
        }

        private UyeSatir SeciliSatir() => _view.GetFocusedRow() as UyeSatir;

        // Seçilen üyenin detaylı profil ve düzenleme penceresini açtığımız metot.
        private void SeciliUyeyiAc()
        {
            var satir = SeciliSatir();
            if (satir == null) { UiHelper.Uyari("Lütfen listeden bir üye seçin."); return; }
            using (var f = new UyeDetayForm(satir.Id, saltOkunur: !AppContextServices.ResepsiyonVeyaUstuMu))
            {
                if (f.ShowDialog() == DialogResult.OK)
                    VerileriYenile();
            }
        }

        // Yöneticinin seçili üyeyi onay alarak veritabanından sildiği kısım.
        private void SeciliUyeyiSil()
        {
            var satir = SeciliSatir();
            if (satir == null) { UiHelper.Uyari("Lütfen silinecek üyeyi seçin."); return; }
            if (!UiHelper.OnaySor($"'{satir.AdSoyad}' adlı üye ve tüm ilişkili geçmişi kalıcı olarak silinecek. Onaylıyor musunuz?"))
                return;

            var sonuc = AppContextServices.Uyeler.Sil(satir.Id);
            if (sonuc.BasariliMi) { UiHelper.Bilgi(sonuc.Mesaj); VerileriYenile(); }
            else UiHelper.Hata(sonuc.Mesaj);
        }

        // Seçili üye için doğrudan üye listesinden turnike giriş kontrolü başlattığımız metot.
        private void HizliTurnikeGiris()
        {
            var satir = SeciliSatir();
            if (satir == null) { UiHelper.Uyari("Lütfen giriş yapılacak üyeyi seçin."); return; }
            var sonuc = AppContextServices.GirisCikis.GirisYap(satir.Id, "Üye ekranından hızlı giriş");
            if (sonuc.BasariliMi) UiHelper.Bilgi(sonuc.Mesaj, "Turnike Onaylandı");
            else UiHelper.Uyari(sonuc.Mesaj, "Turnike Girişi Reddedildi");
        }

        // Süresi dolan üyelikleri güncelleyip tüm üyeleri son paket durumlarıyla tabloya doldurduğumuz kısım.
        public override void VerileriYenile()
        {
            AppContextServices.Uyelikler.SuresiDolanlariGuncelle();
            var liste = AppContextServices.Uyeler.TumUyeleriGetir().Select(u =>
            {
                var sonUyelik = u.Uyelikler.OrderByDescending(x => x.BitisTarihi).FirstOrDefault();
                string durumMetin = "Üyelik Yok";
                if (sonUyelik != null)
                {
                    switch (sonUyelik.Durum)
                    {
                        case UyelikDurumu.Aktif: durumMetin = "Aktif"; break;
                        case UyelikDurumu.Dondurulmus: durumMetin = "Dondurulmuş"; break;
                        case UyelikDurumu.SuresiDolmus: durumMetin = "Süresi Dolmuş"; break;
                        default: durumMetin = "İptal"; break;
                    }
                }
                return new UyeSatir
                {
                    Id = u.Id,
                    UyeKodu = u.UyeKodu,
                    AdSoyad = u.AdSoyad,
                    TcKimlikNo = u.TcKimlikNo,
                    Telefon = u.Telefon,
                    Hedef = u.Hedef.ToString(),
                    AktifPaket = sonUyelik?.Paket?.PaketAdi ?? "-",
                    UyelikDurumu = durumMetin,
                    KalanGun = sonUyelik?.KalanGun ?? 0,
                    AktifMi = u.AktifMi
                };
            }).ToList();

            _grid.DataSource = liste;
            if (_view.Columns[nameof(UyeSatir.Id)] != null)
                _view.Columns[nameof(UyeSatir.Id)].Visible = false;
            if (_view.Columns[nameof(UyeSatir.AdSoyad)] != null)
            {
                _view.Columns[nameof(UyeSatir.AdSoyad)].SummaryItem.SummaryType = DevExpress.Data.SummaryItemType.Count;
                _view.Columns[nameof(UyeSatir.AdSoyad)].SummaryItem.DisplayFormat = "Toplam: {0} üye";
            }
        }
    }
}
