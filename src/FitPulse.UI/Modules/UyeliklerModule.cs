using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using FitPulse.Business.Strategies;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.Enums;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI.Modules
{
    // Üyelik aboneliklerini, dondurma/yenileme işlemlerini ve polimorfik fiyatlı paketleri yönettiğimiz ekran.
    public class UyeliklerModule : BaseModuleControl
    {
        public override string ModulBasligi => "Üyelikler & Paket Yönetimi";

        private GridControl _gridUyelik, _gridPaket;
        private GridView _viewUyelik, _viewPaket;

        // Abonelik tablosunda gösterilen üyelik satırlarını temsil eden yardımcı sınıf.
        private class UyelikSatir
        {
            public int Id { get; set; }
            public string UyeKodu { get; set; }
            public string UyeAdSoyad { get; set; }
            public string PaketAdi { get; set; }
            public string Kategori { get; set; }
            public string Baslangic { get; set; }
            public string Bitis { get; set; }
            public int KalanGun { get; set; }
            public decimal NetTutar { get; set; }
            public decimal IndirimYuzde { get; set; }
            public string Durum { get; set; }
            public string DondurmaHakki { get; set; }
        }

        public UyeliklerModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // DevExpress XtraTabControl ile abonelikleri ve paket tarifelerini iki sekmede kurduğumuz bölüm.
        private void ArayuzOlustur()
        {
            var tabs = new XtraTabControl { Dock = DockStyle.Fill };

            // 1. Sekme (DevExpress GridControl): Üye aboneliklerini listelediğimiz, dondurduğumuz ve yenilediğimiz blok.
            var tabUyelik = new XtraTabPage { Text = "Üye Abonelikleri ve Dondurma" };
            var barUyelik = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46 };

            var btnBaslat = UiHelper.StilButon("+ Yeni Üyelik Başlat", UiHelper.AccentEmerald, 155);
            btnBaslat.Click += (s, e) => YeniUyelikDialogAc();

            var btnDondur = UiHelper.StilButon("Dondur", UiHelper.AccentAmber, 100);
            btnDondur.Click += (s, e) => SeciliUyelikDondur();

            var btnAktif = UiHelper.StilButon("Aktifleştir", UiHelper.AccentBlue, 110);
            btnAktif.Click += (s, e) => SeciliUyelikAktiflestir();

            var btnYenile = UiHelper.StilButon("Süre Yenile", UiHelper.AccentPurple, 115);
            btnYenile.Click += (s, e) => SeciliUyelikYenile();

            var btnIptal = UiHelper.StilButon("İptal Et", UiHelper.AccentRose, 95);
            btnIptal.Click += (s, e) => SeciliUyelikIptal();

            var btnPdf = UiHelper.StilButon("PDF Aktar", null, 100);
            btnPdf.Click += (s, e) => UiHelper.GridPdfDisaAktar(_gridUyelik, "FitPulse_Uyelikler");

            barUyelik.Controls.AddRange(new Control[] { btnBaslat, btnDondur, btnAktif, btnYenile, btnIptal, btnPdf });

            _gridUyelik = new GridControl { Dock = DockStyle.Fill };
            _viewUyelik = new GridView(_gridUyelik);
            _gridUyelik.MainView = _viewUyelik;
            UiHelper.GridViewStilUygula(_viewUyelik, true, true);
            _viewUyelik.RowStyle += (s, e) =>
            {
                if (e.RowHandle < 0) return;
                var d = _viewUyelik.GetRowCellValue(e.RowHandle, nameof(UyelikSatir.Durum))?.ToString();
                if (d == "SuresiDolmus" || d == "IptalEdildi") e.Appearance.ForeColor = UiHelper.AccentRose;
                else if (d == "Dondurulmus") e.Appearance.ForeColor = UiHelper.AccentAmber;
            };

            tabUyelik.Controls.Add(_gridUyelik);
            tabUyelik.Controls.Add(barUyelik);

            // 2. Sekme (DevExpress GridControl): VIP, Öğrenci ve Kurumsal paketleri listelediğimiz bölüm.
            var tabPaket = new XtraTabPage { Text = "Üyelik Paketleri (Polimorfik Fiyat Politikası)" };
            var barPaket = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46 };

            var btnPaketEkle = UiHelper.StilButon("+ Yeni Paket", UiHelper.AccentEmerald, 120);
            btnPaketEkle.Visible = AppContextServices.YoneticiMi;
            btnPaketEkle.Click += (s, e) => PaketDialogAc();

            var btnPaketSil = UiHelper.StilButon("Paketi Sil", UiHelper.AccentRose, 110);
            btnPaketSil.Visible = AppContextServices.YoneticiMi;
            btnPaketSil.Click += (s, e) => SeciliPaketiSil();

            barPaket.Controls.AddRange(new Control[] { btnPaketEkle, btnPaketSil });

            _gridPaket = new GridControl { Dock = DockStyle.Fill };
            _viewPaket = new GridView(_gridPaket);
            _gridPaket.MainView = _viewPaket;
            UiHelper.GridViewStilUygula(_viewPaket, false, false);

            tabPaket.Controls.Add(_gridPaket);
            tabPaket.Controls.Add(barPaket);

            tabs.TabPages.Add(tabUyelik);
            tabs.TabPages.Add(tabPaket);
            Controls.Add(tabs);
        }

        private UyelikSatir SeciliUyelik() => _viewUyelik.GetFocusedRow() as UyelikSatir;

        // OOP - Çok Biçimlilik: Seçilen paketin stratejisine göre indirimi canlı hesaplayıp yeni üyelik başlattığımız pencere.
        private void YeniUyelikDialogAc()
        {
            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir(true);
            var paketler = AppContextServices.Paketler.TumPaketleriGetir();
            if (!uyeler.Any() || !paketler.Any())
            {
                UiHelper.Uyari("Üyelik başlatmak için en az bir üye ve paket bulunmalıdır.");
                return;
            }

            using (var dlg = new XtraForm
            {
                Text = "Yeni Üyelik Başlat (Polimorfik Fiyatlandırma)",
                Size = new Size(500, 390),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false
            })
            {
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 7, Padding = new Padding(16) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                var cmbUye = new LookUpEdit { Dock = DockStyle.Fill };
                cmbUye.Properties.DataSource = uyeler.Select(u => new { u.Id, Ad = $"{u.UyeKodu} - {u.AdSoyad}" }).ToList();
                cmbUye.Properties.DisplayMember = "Ad";
                cmbUye.Properties.ValueMember = "Id";
                cmbUye.EditValue = uyeler.First().Id;

                var cmbPaket = new LookUpEdit { Dock = DockStyle.Fill };
                cmbPaket.Properties.DataSource = paketler.Select(p => new { p.Id, Ad = $"{p.PaketAdi} ({p.Kategori} - {p.SureGun} gün)" }).ToList();
                cmbPaket.Properties.DisplayMember = "Ad";
                cmbPaket.Properties.ValueMember = "Id";
                cmbPaket.EditValue = paketler.First().Id;

                var dtBaslangic = new DateEdit { Dock = DockStyle.Fill, DateTime = DateTime.Today };
                var cmbOdeme = new ComboBoxEdit { Dock = DockStyle.Fill };
                cmbOdeme.Properties.Items.AddRange(Enum.GetNames(typeof(OdemeYontemi)));
                cmbOdeme.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
                cmbOdeme.SelectedIndex = 1;

                var lblStratejiOzet = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.Vertical };
                lblStratejiOzet.Appearance.ForeColor = UiHelper.AccentBlue;
                lblStratejiOzet.Appearance.Font = new Font("Segoe UI Semibold", 9f);

                Action fiyatGuncelle = () =>
                {
                    if (cmbPaket.EditValue is int pid)
                    {
                        var p = paketler.FirstOrDefault(x => x.Id == pid);
                        if (p != null)
                        {
                            var st = UyelikStratejiFabrikasi.Olustur(p.Kategori);
                            decimal net = st.NetTutarHesapla(p.TabanFiyat);
                            lblStratejiOzet.Text = $"{st.StratejiAdi}\nTaban: {p.TabanFiyat:N2} ₺ | İndirim: %{st.IndirimOraniGetir() * 100:N0} | Net: {net:N2} ₺\n{st.HaklarOzetiGetir()}";
                        }
                    }
                };
                cmbPaket.EditValueChanged += (s, e) => fiyatGuncelle();
                fiyatGuncelle();

                var txtNot = new TextEdit { Dock = DockStyle.Fill };
                var btnOnay = UiHelper.StilButon("Üyeliği Başlat & Tahsil Et", UiHelper.AccentEmerald, 210);
                btnOnay.Click += (s, e) =>
                {
                    var yontem = Enum.TryParse(cmbOdeme.Text, out OdemeYontemi oy) ? oy : OdemeYontemi.KrediKarti;
                    var sonuc = AppContextServices.Uyelikler.UyelikBaslat(
                        (int)cmbUye.EditValue, (int)cmbPaket.EditValue, dtBaslangic.DateTime, yontem,
                        AppContextServices.AktifKullanici?.Id, txtNot.Text);
                    if (sonuc.BasariliMi) { UiHelper.Bilgi(sonuc.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Hata(sonuc.Mesaj);
                };

                tbl.Controls.Add(new LabelControl { Text = "Üye:" }, 0, 0); tbl.Controls.Add(cmbUye, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Paket:" }, 0, 1); tbl.Controls.Add(cmbPaket, 1, 1);
                tbl.Controls.Add(new LabelControl { Text = "Başlangıç Tarihi:" }, 0, 2); tbl.Controls.Add(dtBaslangic, 1, 2);
                tbl.Controls.Add(new LabelControl { Text = "Ödeme Yöntemi:" }, 0, 3); tbl.Controls.Add(cmbOdeme, 1, 3);
                tbl.Controls.Add(new LabelControl { Text = "Fiyat & Hak Özeti:" }, 0, 4); tbl.Controls.Add(lblStratejiOzet, 1, 4);
                tbl.Controls.Add(new LabelControl { Text = "Not:" }, 0, 5); tbl.Controls.Add(txtNot, 1, 5);
                tbl.Controls.Add(btnOnay, 1, 6);

                dlg.Controls.Add(tbl);
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Seçili üyeliği belirtilen gün kadar dondurup bitiş tarihini otomatik uzattığımız pencere.
        private void SeciliUyelikDondur()
        {
            var sec = SeciliUyelik();
            if (sec == null) { UiHelper.Uyari("Lütfen dondurulacak üyeliği seçin."); return; }

            using (var dlg = new XtraForm { Text = "Üyelik Dondur", Size = new Size(380, 210), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                var spnGun = new SpinEdit { Dock = DockStyle.Fill, Value = 10 };
                spnGun.Properties.MinValue = 1; spnGun.Properties.MaxValue = 90; spnGun.Properties.IsFloatValue = false;
                var txtNeden = new TextEdit { Dock = DockStyle.Fill, Text = "Sağlık / Seyahat" };
                var btn = UiHelper.StilButon("Dondurmayı Onayla", UiHelper.AccentAmber, 160);
                btn.Click += (s, e) =>
                {
                    var res = AppContextServices.Uyelikler.UyelikDondur(sec.Id, (int)spnGun.Value, txtNeden.Text);
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                tbl.Controls.Add(new LabelControl { Text = "Dondurma Günü:" }, 0, 0); tbl.Controls.Add(spnGun, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Neden:" }, 0, 1); tbl.Controls.Add(txtNeden, 1, 1);
                tbl.Controls.Add(btn, 1, 2);
                dlg.Controls.Add(tbl);
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Dondurulmuş durumdaki üyeliği tekrar aktif hale getirdiğimiz metot.
        private void SeciliUyelikAktiflestir()
        {
            var sec = SeciliUyelik();
            if (sec == null) { UiHelper.Uyari("Lütfen aktifleştirilecek üyeliği seçin."); return; }
            var res = AppContextServices.Uyelikler.UyelikAktiflestir(sec.Id);
            if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
            else UiHelper.Uyari(res.Mesaj);
        }

        // Mevcut üyeliğin süresini uzatıp yenileme tahsilatını kaydettiğimiz pencere.
        private void SeciliUyelikYenile()
        {
            var sec = SeciliUyelik();
            if (sec == null) { UiHelper.Uyari("Lütfen yenilenecek üyeliği seçin."); return; }

            using (var dlg = new XtraForm { Text = "Üyelik Süresi Yenile", Size = new Size(390, 240), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                var spnGun = new SpinEdit { Dock = DockStyle.Fill, Value = 30 };
                spnGun.Properties.MinValue = 1; spnGun.Properties.MaxValue = 365; spnGun.Properties.IsFloatValue = false;
                var spnTutar = new SpinEdit { Dock = DockStyle.Fill, Value = 1800 };
                spnTutar.Properties.MinValue = 0; spnTutar.Properties.MaxValue = 100000;
                var cmbYontem = new ComboBoxEdit { Dock = DockStyle.Fill };
                cmbYontem.Properties.Items.AddRange(Enum.GetNames(typeof(OdemeYontemi)));
                cmbYontem.SelectedIndex = 1;

                var btn = UiHelper.StilButon("Yenile ve Tahsil Et", UiHelper.AccentPurple, 160);
                btn.Click += (s, e) =>
                {
                    var y = Enum.TryParse(cmbYontem.Text, out OdemeYontemi oy) ? oy : OdemeYontemi.KrediKarti;
                    var res = AppContextServices.Uyelikler.UyelikYenile(sec.Id, (int)spnGun.Value, spnTutar.Value, y, AppContextServices.AktifKullanici?.Id);
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                tbl.Controls.Add(new LabelControl { Text = "Eklenecek Gün:" }, 0, 0); tbl.Controls.Add(spnGun, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Yenileme Tutarı (₺):" }, 0, 1); tbl.Controls.Add(spnTutar, 1, 1);
                tbl.Controls.Add(new LabelControl { Text = "Ödeme Yöntemi:" }, 0, 2); tbl.Controls.Add(cmbYontem, 1, 2);
                tbl.Controls.Add(btn, 1, 3);
                dlg.Controls.Add(tbl);
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Seçili üyeliği onay alarak iptal ettiğimiz metot.
        private void SeciliUyelikIptal()
        {
            var sec = SeciliUyelik();
            if (sec == null) { UiHelper.Uyari("Lütfen iptal edilecek üyeliği seçin."); return; }
            if (!UiHelper.OnaySor($"'{sec.UyeAdSoyad}' üyeliği iptal edilsin mi?")) return;
            var res = AppContextServices.Uyelikler.UyelikIptalEt(sec.Id, "Kullanıcı talebi");
            if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
            else UiHelper.Hata(res.Mesaj);
        }

        // Yöneticinin yeni üyelik paketi ve dondurma hakkı tanımladığı pencere.
        private void PaketDialogAc()
        {
            using (var dlg = new XtraForm { Text = "Yeni Üyelik Paketi", Size = new Size(440, 340), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 7, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                var txtAd = new TextEdit { Dock = DockStyle.Fill };
                var cmbKat = new ComboBoxEdit { Dock = DockStyle.Fill };
                cmbKat.Properties.Items.AddRange(Enum.GetNames(typeof(PaketKategorisi)));
                cmbKat.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
                cmbKat.SelectedIndex = 0;
                var spnSure = new SpinEdit { Dock = DockStyle.Fill, Value = 30 }; spnSure.Properties.IsFloatValue = false; spnSure.Properties.MinValue = 1; spnSure.Properties.MaxValue = 730;
                var spnFiyat = new SpinEdit { Dock = DockStyle.Fill, Value = 2000 }; spnFiyat.Properties.MinValue = 1; spnFiyat.Properties.MaxValue = 250000;
                var spnDondurma = new SpinEdit { Dock = DockStyle.Fill, Value = 15 }; spnDondurma.Properties.IsFloatValue = false; spnDondurma.Properties.MaxValue = 120;
                var txtAciklama = new TextEdit { Dock = DockStyle.Fill };

                var btn = UiHelper.StilButon("Paketi Kaydet", UiHelper.AccentEmerald, 140);
                btn.Click += (s, e) =>
                {
                    var paket = new UyelikPaketi
                    {
                        PaketAdi = txtAd.Text,
                        Kategori = Enum.TryParse(cmbKat.Text, out PaketKategorisi k) ? k : PaketKategorisi.Standart,
                        SureGun = (int)spnSure.Value,
                        TabanFiyat = spnFiyat.Value,
                        MaxDondurmaGunu = (int)spnDondurma.Value,
                        Aciklama = txtAciklama.Text
                    };
                    var res = AppContextServices.Paketler.Ekle(paket);
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                tbl.Controls.Add(new LabelControl { Text = "Paket Adı:" }, 0, 0); tbl.Controls.Add(txtAd, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Kategori:" }, 0, 1); tbl.Controls.Add(cmbKat, 1, 1);
                tbl.Controls.Add(new LabelControl { Text = "Süre (Gün):" }, 0, 2); tbl.Controls.Add(spnSure, 1, 2);
                tbl.Controls.Add(new LabelControl { Text = "Taban Fiyat (₺):" }, 0, 3); tbl.Controls.Add(spnFiyat, 1, 3);
                tbl.Controls.Add(new LabelControl { Text = "Max Dondurma:" }, 0, 4); tbl.Controls.Add(spnDondurma, 1, 4);
                tbl.Controls.Add(new LabelControl { Text = "Açıklama:" }, 0, 5); tbl.Controls.Add(txtAciklama, 1, 5);
                tbl.Controls.Add(btn, 1, 6);
                dlg.Controls.Add(tbl);
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Seçili üyelik paketini onay alarak sildiğimiz metot.
        private void SeciliPaketiSil()
        {
            var idObj = _viewPaket.GetFocusedRowCellValue("Id");
            if (idObj == null) return;
            if (!UiHelper.OnaySor("Seçili paketi silmek istediğinize emin misiniz?")) return;
            var res = AppContextServices.Paketler.Sil((int)idObj);
            if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
            else UiHelper.Uyari(res.Mesaj);
        }

        // Abonelikleri toplam gelir özetiyle ve paketleri polimorfik net fiyatlarıyla iki tabloya yüklediğimiz kısım.
        public override void VerileriYenile()
        {
            var uyelikler = AppContextServices.Uyelikler.TumUyelikleriGetir().Select(u => new UyelikSatir
            {
                Id = u.Id,
                UyeKodu = u.Uye?.UyeKodu,
                UyeAdSoyad = u.Uye?.AdSoyad,
                PaketAdi = u.Paket?.PaketAdi,
                Kategori = u.Paket?.Kategori.ToString(),
                Baslangic = u.BaslangicTarihi.ToString("dd.MM.yyyy"),
                Bitis = u.BitisTarihi.ToString("dd.MM.yyyy"),
                KalanGun = u.KalanGun,
                NetTutar = u.NetTutar,
                IndirimYuzde = u.UygulananIndirimOrani,
                Durum = u.Durum.ToString(),
                DondurmaHakki = $"{u.KullanilanDondurmaGunu}/{u.MaxDondurmaGunu} gün"
            }).ToList();

            _gridUyelik.DataSource = uyelikler;
            if (_viewUyelik.Columns[nameof(UyelikSatir.Id)] != null)
                _viewUyelik.Columns[nameof(UyelikSatir.Id)].Visible = false;
            if (_viewUyelik.Columns[nameof(UyelikSatir.NetTutar)] != null)
            {
                _viewUyelik.Columns[nameof(UyelikSatir.NetTutar)].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                _viewUyelik.Columns[nameof(UyelikSatir.NetTutar)].DisplayFormat.FormatString = "N2";
                _viewUyelik.Columns[nameof(UyelikSatir.NetTutar)].SummaryItem.SummaryType = DevExpress.Data.SummaryItemType.Sum;
                _viewUyelik.Columns[nameof(UyelikSatir.NetTutar)].SummaryItem.DisplayFormat = "Toplam: {0:N2} ₺";
            }

            var paketler = AppContextServices.Paketler.TumPaketleriGetir().Select(p =>
            {
                var st = UyelikStratejiFabrikasi.Olustur(p.Kategori);
                return new
                {
                    p.Id,
                    p.PaketAdi,
                    Kategori = p.Kategori.ToString(),
                    p.SureGun,
                    TabanFiyat = p.TabanFiyat,
                    PolimorfikNetFiyat = st.NetTutarHesapla(p.TabanFiyat),
                    IndirimYuzde = st.IndirimOraniGetir() * 100m,
                    p.MaxDondurmaGunu,
                    p.PtSeansHakki,
                    Politika = st.StratejiAdi
                };
            }).ToList();

            _gridPaket.DataSource = paketler;
            if (_viewPaket.Columns["Id"] != null) _viewPaket.Columns["Id"].Visible = false;
        }
    }
}
