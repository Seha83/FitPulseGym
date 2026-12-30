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
    // Üye aboneliklerini başlatma, dondurma, yenileme, iptal etme ve polimorfik üyelik paketlerini yönetme modülüdür.
    public class UyeliklerModule : BaseModuleControl
    {
        // Üst başlık çubuğunda gösterilecek modül başlığını döndürür.
        public override string ModulBasligi => "Üyelikler & Paket Yönetimi";

        // Üyelik abonelikleri ve üyelik paketleri sekmelerindeki tablo bileşenlerini tutar.
        private GridControl _gridUyelik, _gridPaket;
        private GridView _viewUyelik, _viewPaket;

        // Üyelikler tablosunda gösterilecek her abonelik satırının alanlarını taşıyan yardımcı sınıftır.
        private class UyelikSatir
        {
            // Aboneliğin üye, paket, tarih, net tutar, durum ve dondurma hakkı bilgilerini tutar.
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

        // Modül açıldığında yerleşimi ayarlar, iki sekmeli arayüzü kurar ve abonelik/paket listelerini yükler.
        public UyeliklerModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Üye abonelikleri ve üyelik paketleri sekmelerini, işlem butonlarını ve tabloları oluşturur.
        private void ArayuzOlustur()
        {
            // Abonelikler ve paketler ekranlarını ayrı sekmelerde tutacak sekme kontrolünü kurar.
            var tabs = new XtraTabControl { Dock = DockStyle.Fill };

            // Üyelik başlatma, dondurma, yenileme ve iptal işlemlerinin yapıldığı ilk sekmeyi oluşturur.
            var tabUyelik = new XtraTabPage { Text = "Üye Abonelikleri ve Dondurma" };
            var barUyelik = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46 };

            // Yeni üyelik başlatma, dondurma, aktifleştirme, süre yenileme, iptal ve PDF butonlarını oluşturur.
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

            // Abonelikleri listeleyen ve durumuna göre satır renklerini ayarlayan tabloyu kurar.
            _gridUyelik = new GridControl { Dock = DockStyle.Fill };
            _viewUyelik = new GridView(_gridUyelik);
            _gridUyelik.MainView = _viewUyelik;
            UiHelper.GridViewStilUygula(_viewUyelik, true, true);
            _viewUyelik.RowStyle += (s, e) =>
            {
                // Geçerli veri satırı değilse renklendirme yapmadan çıkar.
                if (e.RowHandle < 0) return;
                // Süresi dolmuş veya iptal edilmiş üyelikleri kırmızı, dondurulmuşları turuncu renkle gösterir.
                var d = _viewUyelik.GetRowCellValue(e.RowHandle, nameof(UyelikSatir.Durum))?.ToString();
                if (d == "SuresiDolmus" || d == "IptalEdildi") e.Appearance.ForeColor = UiHelper.AccentRose;
                else if (d == "Dondurulmus") e.Appearance.ForeColor = UiHelper.AccentAmber;
            };

            tabUyelik.Controls.Add(_gridUyelik);
            tabUyelik.Controls.Add(barUyelik);

            // Polimorfik fiyat politikalarının ve paket tanımlarının yönetildiği ikinci sekmeyi oluşturur.
            var tabPaket = new XtraTabPage { Text = "Üyelik Paketleri (Polimorfik Fiyat Politikası)" };
            var barPaket = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46 };

            // Yalnızca yöneticilerin görebileceği paket ekleme ve paket silme butonlarını oluşturur.
            var btnPaketEkle = UiHelper.StilButon("+ Yeni Paket", UiHelper.AccentEmerald, 120);
            btnPaketEkle.Visible = AppContextServices.YoneticiMi;
            btnPaketEkle.Click += (s, e) => PaketDialogAc();

            var btnPaketSil = UiHelper.StilButon("Paketi Sil", UiHelper.AccentRose, 110);
            btnPaketSil.Visible = AppContextServices.YoneticiMi;
            btnPaketSil.Click += (s, e) => SeciliPaketiSil();

            barPaket.Controls.AddRange(new Control[] { btnPaketEkle, btnPaketSil });

            // Paketleri ve stratejiyle hesaplanan indirimli net fiyatlarını gösterecek tabloyu kurar.
            _gridPaket = new GridControl { Dock = DockStyle.Fill };
            _viewPaket = new GridView(_gridPaket);
            _gridPaket.MainView = _viewPaket;
            UiHelper.GridViewStilUygula(_viewPaket, false, false);

            tabPaket.Controls.Add(_gridPaket);
            tabPaket.Controls.Add(barPaket);

            // Her iki sekmeyi sekme kontrolüne ve modül ekranına ekler.
            tabs.TabPages.Add(tabUyelik);
            tabs.TabPages.Add(tabPaket);
            Controls.Add(tabs);
        }

        // Üyelikler tablosunda o anda seçili olan abonelik satırını döndürür.
        private UyelikSatir SeciliUyelik() => _viewUyelik.GetFocusedRow() as UyelikSatir;

        // Seçilen üye ve paket için polimorfik fiyat stratejisini hesaplayarak yeni üyelik başlatma penceresi açar.
        private void YeniUyelikDialogAc()
        {
            // Aktif üyeleri ve paketleri kontrol eder, biri bile eksikse uyarı verip çıkar.
            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir(true);
            var paketler = AppContextServices.Paketler.TumPaketleriGetir();
            if (!uyeler.Any() || !paketler.Any())
            {
                UiHelper.Uyari("Üyelik başlatmak için en az bir üye ve paket bulunmalıdır.");
                return;
            }

            // Sabit boyutlu yeni üyelik başlatma penceresini açar ve kapanınca bellekten temizler.
            using (var dlg = new XtraForm
            {
                Text = "Yeni Üyelik Başlat (Polimorfik Fiyatlandırma)",
                Size = new Size(500, 390),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false
            })
            {
                // Form alanlarını iki sütun halinde düzenleyen tablo yerleşimini kurar.
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 7, Padding = new Padding(16) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                // Üyelik başlatılacak üyeyi seçmek için açılır listeyi doldurur.
                var cmbUye = new LookUpEdit { Dock = DockStyle.Fill };
                cmbUye.Properties.DataSource = uyeler.Select(u => new { u.Id, Ad = $"{u.UyeKodu} - {u.AdSoyad}" }).ToList();
                cmbUye.Properties.DisplayMember = "Ad";
                cmbUye.Properties.ValueMember = "Id";
                cmbUye.EditValue = uyeler.First().Id;

                // Üyelik paketini seçmek için açılır listeyi doldurur.
                var cmbPaket = new LookUpEdit { Dock = DockStyle.Fill };
                cmbPaket.Properties.DataSource = paketler.Select(p => new { p.Id, Ad = $"{p.PaketAdi} ({p.Kategori} - {p.SureGun} gün)" }).ToList();
                cmbPaket.Properties.DisplayMember = "Ad";
                cmbPaket.Properties.ValueMember = "Id";
                cmbPaket.EditValue = paketler.First().Id;

                // Başlangıç tarihi ve ödeme yöntemi seçim alanlarını oluşturur.
                var dtBaslangic = new DateEdit { Dock = DockStyle.Fill, DateTime = DateTime.Today };
                var cmbOdeme = new ComboBoxEdit { Dock = DockStyle.Fill };
                cmbOdeme.Properties.Items.AddRange(Enum.GetNames(typeof(OdemeYontemi)));
                cmbOdeme.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
                cmbOdeme.SelectedIndex = 1;

                // Seçilen paketin strateji indirimini ve hak özetini canlı gösteren etiketi hazırlar.
                var lblStratejiOzet = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.Vertical };
                lblStratejiOzet.Appearance.ForeColor = UiHelper.AccentBlue;
                lblStratejiOzet.Appearance.Font = new Font("Segoe UI Semibold", 9f);

                // Seçili pakete göre polimorfik fiyat stratejisini çalıştırıp indirimli net tutarı ekrana yazar.
                Action fiyatGuncelle = () =>
                {
                    // Geçerli bir paket seçildiyse ilgili strateji nesnesini fabrikadan üretip net fiyatı hesaplar.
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

                // Ek not kutusunu ve üyeliği tahsilatla birlikte başlatan onay butonunu hazırlar.
                var txtNot = new TextEdit { Dock = DockStyle.Fill };
                var btnOnay = UiHelper.StilButon("Üyeliği Başlat & Tahsil Et", UiHelper.AccentEmerald, 210);
                btnOnay.Click += (s, e) =>
                {
                    // Seçilen ödeme yöntemi ve form bilgileriyle yeni üyelik başlatma servisini çağırır.
                    var yontem = Enum.TryParse(cmbOdeme.Text, out OdemeYontemi oy) ? oy : OdemeYontemi.KrediKarti;
                    var sonuc = AppContextServices.Uyelikler.UyelikBaslat(
                        (int)cmbUye.EditValue, (int)cmbPaket.EditValue, dtBaslangic.DateTime, yontem,
                        AppContextServices.AktifKullanici?.Id, txtNot.Text);
                    // İşlem başarılıysa pencereyi onaylı kapatır, hata oluşursa hata mesajı gösterir.
                    if (sonuc.BasariliMi) { UiHelper.Bilgi(sonuc.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Hata(sonuc.Mesaj);
                };

                // Tüm etiket ve giriş bileşenlerini pencere tablosuna ekler.
                tbl.Controls.Add(new LabelControl { Text = "Üye:" }, 0, 0); tbl.Controls.Add(cmbUye, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Paket:" }, 0, 1); tbl.Controls.Add(cmbPaket, 1, 1);
                tbl.Controls.Add(new LabelControl { Text = "Başlangıç Tarihi:" }, 0, 2); tbl.Controls.Add(dtBaslangic, 1, 2);
                tbl.Controls.Add(new LabelControl { Text = "Ödeme Yöntemi:" }, 0, 3); tbl.Controls.Add(cmbOdeme, 1, 3);
                tbl.Controls.Add(new LabelControl { Text = "Fiyat & Hak Özeti:" }, 0, 4); tbl.Controls.Add(lblStratejiOzet, 1, 4);
                tbl.Controls.Add(new LabelControl { Text = "Not:" }, 0, 5); tbl.Controls.Add(txtNot, 1, 5);
                tbl.Controls.Add(btnOnay, 1, 6);

                dlg.Controls.Add(tbl);
                // Yeni üyelik başlatıldıysa abonelik tablosunu yeniler.
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Seçili aktif üyeliği belirli gün sayısı boyunca dondurmak için pencere açar.
        private void SeciliUyelikDondur()
        {
            // Dondurulacak üyelik seçilmediyse kullanıcıyı uyarır.
            var sec = SeciliUyelik();
            if (sec == null) { UiHelper.Uyari("Lütfen dondurulacak üyeliği seçin."); return; }

            // Dondurma gün sayısı ve nedeni almak için açılır pencere oluşturur.
            using (var dlg = new XtraForm { Text = "Üyelik Dondur", Size = new Size(380, 210), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                // Etiket ve giriş alanlarını iki sütunlu tabloya yerleştirir.
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                // Dondurma gün sayısı, dondurma nedeni ve onay butonunu oluşturur.
                var spnGun = new SpinEdit { Dock = DockStyle.Fill, Value = 10 };
                spnGun.Properties.MinValue = 1; spnGun.Properties.MaxValue = 90; spnGun.Properties.IsFloatValue = false;
                var txtNeden = new TextEdit { Dock = DockStyle.Fill, Text = "Sağlık / Seyahat" };
                var btn = UiHelper.StilButon("Dondurmayı Onayla", UiHelper.AccentAmber, 160);
                btn.Click += (s, e) =>
                {
                    // Üyelik dondurma servisini çağırıp bitiş tarihini uzatır ve sonuca göre pencereyi kapatır.
                    var res = AppContextServices.Uyelikler.UyelikDondur(sec.Id, (int)spnGun.Value, txtNeden.Text);
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                tbl.Controls.Add(new LabelControl { Text = "Dondurma Günü:" }, 0, 0); tbl.Controls.Add(spnGun, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Neden:" }, 0, 1); tbl.Controls.Add(txtNeden, 1, 1);
                tbl.Controls.Add(btn, 1, 2);
                dlg.Controls.Add(tbl);
                // Dondurma işlemi onaylandıysa üyelik tablosunu yeniler.
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Dondurulmuş durumdaki seçili üyeliği yeniden aktif hale getirir.
        private void SeciliUyelikAktiflestir()
        {
            // Aktifleştirilecek üyelik seçilmediyse uyarı gösterir.
            var sec = SeciliUyelik();
            if (sec == null) { UiHelper.Uyari("Lütfen aktifleştirilecek üyeliği seçin."); return; }
            // Aktifleştirme servisini çalıştırır ve işlem başarılıysa listeyi günceller.
            var res = AppContextServices.Uyelikler.UyelikAktiflestir(sec.Id);
            if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
            else UiHelper.Uyari(res.Mesaj);
        }

        // Seçili üyeliğin süresini ek gün ve tahsilat kaydıyla uzatmak için pencere açar.
        private void SeciliUyelikYenile()
        {
            // Yenilenecek üyelik seçilmediyse kullanıcıyı uyarır.
            var sec = SeciliUyelik();
            if (sec == null) { UiHelper.Uyari("Lütfen yenilenecek üyeliği seçin."); return; }

            // Eklenecek gün, tutar ve ödeme yöntemi bilgilerini almak için açılır pencere oluşturur.
            using (var dlg = new XtraForm { Text = "Üyelik Süresi Yenile", Size = new Size(390, 240), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                // Giriş kontrollerini iki sütunlu tablo düzenine yerleştirir.
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                // Eklenecek gün, yenileme ücreti ve ödeme yöntemi giriş kutularını hazırlar.
                var spnGun = new SpinEdit { Dock = DockStyle.Fill, Value = 30 };
                spnGun.Properties.MinValue = 1; spnGun.Properties.MaxValue = 365; spnGun.Properties.IsFloatValue = false;
                var spnTutar = new SpinEdit { Dock = DockStyle.Fill, Value = 1800 };
                spnTutar.Properties.MinValue = 0; spnTutar.Properties.MaxValue = 100000;
                var cmbYontem = new ComboBoxEdit { Dock = DockStyle.Fill };
                cmbYontem.Properties.Items.AddRange(Enum.GetNames(typeof(OdemeYontemi)));
                cmbYontem.SelectedIndex = 1;

                // Yenileme işlemini ve tahsilatını kaydedecek butonu oluşturur.
                var btn = UiHelper.StilButon("Yenile ve Tahsil Et", UiHelper.AccentPurple, 160);
                btn.Click += (s, e) =>
                {
                    // Seçilen ödeme yöntemiyle üyelik yenileme servisini çağırır.
                    var y = Enum.TryParse(cmbYontem.Text, out OdemeYontemi oy) ? oy : OdemeYontemi.KrediKarti;
                    var res = AppContextServices.Uyelikler.UyelikYenile(sec.Id, (int)spnGun.Value, spnTutar.Value, y, AppContextServices.AktifKullanici?.Id);
                    // Yenileme başarılıysa pencereyi olumlu kapatır, değilse uyarı gösterir.
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                tbl.Controls.Add(new LabelControl { Text = "Eklenecek Gün:" }, 0, 0); tbl.Controls.Add(spnGun, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Yenileme Tutarı (₺):" }, 0, 1); tbl.Controls.Add(spnTutar, 1, 1);
                tbl.Controls.Add(new LabelControl { Text = "Ödeme Yöntemi:" }, 0, 2); tbl.Controls.Add(cmbYontem, 1, 2);
                tbl.Controls.Add(btn, 1, 3);
                dlg.Controls.Add(tbl);
                // Süre yenilendiyse abonelik tablosunu günceller.
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Seçili üyeliği kullanıcıdan onay alarak iptal durumuna geçirir.
        private void SeciliUyelikIptal()
        {
            // İptal edilecek üyelik seçilmediyse uyarı gösterir.
            var sec = SeciliUyelik();
            if (sec == null) { UiHelper.Uyari("Lütfen iptal edilecek üyeliği seçin."); return; }
            // İptal işleminden önce kullanıcıdan onay ister.
            if (!UiHelper.OnaySor($"'{sec.UyeAdSoyad}' üyeliği iptal edilsin mi?")) return;
            // Üyelik iptal servisini çalıştırır ve sonuca göre tabloyu yeniler.
            var res = AppContextServices.Uyelikler.UyelikIptalEt(sec.Id, "Kullanıcı talebi");
            if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
            else UiHelper.Hata(res.Mesaj);
        }

        // Yeni bir üyelik paketi ve fiyat kategorisi tanımlamak için açılır pencere gösterir.
        private void PaketDialogAc()
        {
            // Sabit boyutlu yeni paket tanımlama penceresini açar ve kapanınca bellekten temizler.
            using (var dlg = new XtraForm { Text = "Yeni Üyelik Paketi", Size = new Size(440, 340), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                // Etiket ve giriş kutularını iki sütunlu düzene yerleştirir.
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 7, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                // Paket adı, kategori, süre, taban fiyat, maksimum dondurma günü ve açıklama alanlarını oluşturur.
                var txtAd = new TextEdit { Dock = DockStyle.Fill };
                var cmbKat = new ComboBoxEdit { Dock = DockStyle.Fill };
                cmbKat.Properties.Items.AddRange(Enum.GetNames(typeof(PaketKategorisi)));
                cmbKat.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
                cmbKat.SelectedIndex = 0;
                var spnSure = new SpinEdit { Dock = DockStyle.Fill, Value = 30 }; spnSure.Properties.IsFloatValue = false; spnSure.Properties.MinValue = 1; spnSure.Properties.MaxValue = 730;
                var spnFiyat = new SpinEdit { Dock = DockStyle.Fill, Value = 2000 }; spnFiyat.Properties.MinValue = 1; spnFiyat.Properties.MaxValue = 250000;
                var spnDondurma = new SpinEdit { Dock = DockStyle.Fill, Value = 15 }; spnDondurma.Properties.IsFloatValue = false; spnDondurma.Properties.MaxValue = 120;
                var txtAciklama = new TextEdit { Dock = DockStyle.Fill };

                // Girilen paket bilgilerini veritabanına kaydedecek butonu oluşturur.
                var btn = UiHelper.StilButon("Paketi Kaydet", UiHelper.AccentEmerald, 140);
                btn.Click += (s, e) =>
                {
                    // Form değerlerinden yeni üyelik paketi nesnesi oluşturup paket servisine gönderir.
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
                    // Paket kaydedildiyse pencereyi olumlu kapatır, hata varsa uyarır.
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                // Etiketleri, giriş alanlarını ve kaydet butonunu pencere tablosuna ekler.
                tbl.Controls.Add(new LabelControl { Text = "Paket Adı:" }, 0, 0); tbl.Controls.Add(txtAd, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Kategori:" }, 0, 1); tbl.Controls.Add(cmbKat, 1, 1);
                tbl.Controls.Add(new LabelControl { Text = "Süre (Gün):" }, 0, 2); tbl.Controls.Add(spnSure, 1, 2);
                tbl.Controls.Add(new LabelControl { Text = "Taban Fiyat (₺):" }, 0, 3); tbl.Controls.Add(spnFiyat, 1, 3);
                tbl.Controls.Add(new LabelControl { Text = "Max Dondurma:" }, 0, 4); tbl.Controls.Add(spnDondurma, 1, 4);
                tbl.Controls.Add(new LabelControl { Text = "Açıklama:" }, 0, 5); tbl.Controls.Add(txtAciklama, 1, 5);
                tbl.Controls.Add(btn, 1, 6);
                dlg.Controls.Add(tbl);
                // Yeni paket eklendiyse paket listesini günceller.
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Paketler tablosunda seçili olan paketi onay alarak veritabanından siler.
        private void SeciliPaketiSil()
        {
            // Seçili satırdaki paket kimliğini alır, boşsa işlemi durdurur.
            var idObj = _viewPaket.GetFocusedRowCellValue("Id");
            if (idObj == null) return;
            // Paketi silmeden önce kullanıcıdan onay ister.
            if (!UiHelper.OnaySor("Seçili paketi silmek istediğinize emin misiniz?")) return;
            // Paketi servis aracılığıyla siler ve başarılıysa listeleri yeniler.
            var res = AppContextServices.Paketler.Sil((int)idObj);
            if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
            else UiHelper.Uyari(res.Mesaj);
        }

        // Hem abonelik listesini hem de polimorfik fiyat stratejileriyle hesaplanan paket tablosunu yeniler.
        public override void VerileriYenile()
        {
            // Veritabanından tüm üyelik aboneliklerini çekip tablo satır nesnelerine dönüştürür.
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

            // Abonelik tablosunu doldurur, Id sütununu gizler ve net tutar sütununa alt toplam ekler.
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

            // Her paket için kategoriye uygun fiyat stratejisini oluşturup indirimli net fiyatı hesaplar.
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

            // Paket listesini ikinci sekmedeki tabloya bağlar ve teknik Id sütununu gizler.
            _gridPaket.DataSource = paketler;
            if (_viewPaket.Columns["Id"] != null) _viewPaket.Columns["Id"].Visible = false;
        }
    }
}
