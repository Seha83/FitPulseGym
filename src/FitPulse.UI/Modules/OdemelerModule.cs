using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.Enums;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI.Modules
{
    // Tahsilatları listeleyen, tarih ve ödeme yöntemine göre filtreleyen ve makbuz üretimi başlatan modüldür.
    public class OdemelerModule : BaseModuleControl
    {
        // Üst başlık çubuğunda gösterilecek modül başlığını döndürür.
        public override string ModulBasligi => "Ödeme & Kasa Yönetimi";

        // Seçili ödeme için PDF makbuz ekranını açmak üzere ana forma bildirilen olaydır.
        public event Action<int> MakbuzPdfIstendi;

        // Ödeme tablosu ile tarih ve ödeme yöntemi filtre bileşenlerini tutar.
        private GridControl _grid;
        private GridView _view;
        private DateEdit _dtBaslangic, _dtBitis;
        private ComboBoxEdit _cmbYontem;

        // Modül açıldığında yerleşimi ayarlar, ödeme ekranını kurar ve kasa listesini yükler.
        public OdemelerModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Üst işlem ve filtreleme çubuğu ile alt kısımdaki ödeme tablosunu ekrana yerleştirir.
        private void ArayuzOlustur()
        {
            // Tahsilat butonları ve tarih/yöntem filtreleri için üst çubuğu oluşturur.
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 4, 0, 0) };

            // Yeni ödeme ekleme penceresini açan butonu oluşturur.
            var btnEkle = UiHelper.StilButon("+ Yeni Tahsilat", UiHelper.AccentEmerald, 130);
            btnEkle.Click += (s, e) => YeniOdemeDialog();

            // Seçili ödeme satırı için PDF makbuz oluşturma olayını tetikleyen butonu ekler.
            var btnMakbuz = UiHelper.StilButon("PDF Makbuz Al", UiHelper.AccentBlue, 125);
            btnMakbuz.Click += (s, e) =>
            {
                // Tablodan seçili ödemenin kimliğini alır, geçerliyse makbuz olayını çağırır.
                var id = _view.GetFocusedRowCellValue("Id");
                if (id is int odemeId) MakbuzPdfIstendi?.Invoke(odemeId);
                else UiHelper.Uyari("Lütfen makbuz kesilecek ödemeyi seçin.");
            };

            // Yalnızca yöneticilerin görebileceği ödeme kaydı silme butonunu oluşturur.
            var btnSil = UiHelper.StilButon("Sil", UiHelper.AccentRose, 70);
            btnSil.Visible = AppContextServices.YoneticiMi;
            btnSil.Click += (s, e) => SeciliOdemeSil();

            // Varsayılan olarak son altı ayı kapsayan başlangıç-bitiş tarih kutularını ve yöntem filtresini hazırlar.
            _dtBaslangic = new DateEdit { Width = 115, DateTime = DateTime.Today.AddMonths(-6) };
            _dtBitis = new DateEdit { Width = 115, DateTime = DateTime.Today };
            _cmbYontem = new ComboBoxEdit { Width = 125 };
            _cmbYontem.Properties.Items.Add("Tümü");
            _cmbYontem.Properties.Items.AddRange(Enum.GetNames(typeof(OdemeYontemi)));
            _cmbYontem.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            _cmbYontem.SelectedIndex = 0;

            // Seçilen filtrelere göre ödeme tablosunu güncelleyen filtrele butonunu ekler.
            var btnFiltre = UiHelper.StilButon("Filtrele", UiHelper.AccentSlate, 85);
            btnFiltre.Click += (s, e) => VerileriYenile();

            // Listelenen ödemeleri Excel dosyasına aktaran butonu oluşturur.
            var btnExcel = UiHelper.StilButon("Excel", null, 75);
            btnExcel.Click += (s, e) => UiHelper.GridExcelDisaAktar(_grid, "FitPulse_Odemeler");

            // Tüm buton, etiket ve filtre kutularını üst çubuğa yerleştirir.
            bar.Controls.AddRange(new Control[]
            {
                btnEkle, btnMakbuz, btnSil,
                new LabelControl { Text = "  Başlangıç:", Padding = new Padding(6, 9, 2, 0) }, _dtBaslangic,
                new LabelControl { Text = " Bitiş:", Padding = new Padding(4, 9, 2, 0) }, _dtBitis,
                new LabelControl { Text = " Yöntem:", Padding = new Padding(4, 9, 2, 0) }, _cmbYontem,
                btnFiltre, btnExcel
            });

            // Ödeme kayıtlarını gruplama ve alt toplam destekli DevExpress tablosuyla kurar.
            _grid = new GridControl { Dock = DockStyle.Fill };
            _view = new GridView(_grid);
            _grid.MainView = _view;
            UiHelper.GridViewStilUygula(_view, true, true);

            // Tabloyu ve üst çubuğu modül ekranına ekler.
            Controls.Add(_grid);
            Controls.Add(bar);
        }

        // Üye adına manuel tahsilat veya ek hizmet ödemesi kaydetmek için açılır pencere gösterir.
        private void YeniOdemeDialog()
        {
            // Ödeme kaydetmeden önce sistemde aktif üye bulunup bulunmadığını kontrol eder.
            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir(true);
            if (!uyeler.Any()) { UiHelper.Uyari("Önce bir üye eklemelisiniz."); return; }

            // Sabit boyutlu yeni tahsilat penceresini açar ve kapanınca bellekten temizler.
            using (var dlg = new XtraForm { Text = "Yeni Ödeme / Tahsilat Kaydı", Size = new Size(430, 300), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                // Form alanlarını iki sütuna hizalayan tablo yerleşimini oluşturur.
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                // Ödeme yapan üyeyi seçmek için açılır listeyi doldurur.
                var cmbUye = new LookUpEdit { Dock = DockStyle.Fill };
                cmbUye.Properties.DataSource = uyeler.Select(u => new { u.Id, Ad = $"{u.UyeKodu} - {u.AdSoyad}" }).ToList();
                cmbUye.Properties.DisplayMember = "Ad";
                cmbUye.Properties.ValueMember = "Id";
                cmbUye.EditValue = uyeler.First().Id;

                // Tahsilat tutarını, ödeme yöntemini ve açıklamayı alacak giriş alanlarını oluşturur.
                var spnTutar = new SpinEdit { Dock = DockStyle.Fill, Value = 1500 };
                spnTutar.Properties.MinValue = 1; spnTutar.Properties.MaxValue = 250000;

                var cmbYontem = new ComboBoxEdit { Dock = DockStyle.Fill };
                cmbYontem.Properties.Items.AddRange(Enum.GetNames(typeof(OdemeYontemi)));
                cmbYontem.SelectedIndex = 1;

                var txtAciklama = new TextEdit { Dock = DockStyle.Fill, Text = "PT / Ek Hizmet Tahsilatı" };

                // Girilen ödeme bilgilerini veritabanına kaydedecek onay butonunu hazırlar.
                var btn = UiHelper.StilButon("Tahsilatı Kaydet", UiHelper.AccentEmerald, 150);
                btn.Click += (s, e) =>
                {
                    // Seçilen ödeme yöntemini okuyup yeni ödeme nesnesini servise gönderir.
                    var y = Enum.TryParse(cmbYontem.Text, out OdemeYontemi oy) ? oy : OdemeYontemi.Nakit;
                    var res = AppContextServices.Odemeler.OdemeEkle(new Odeme
                    {
                        UyeId = (int)cmbUye.EditValue,
                        PersonelId = AppContextServices.AktifKullanici?.Id,
                        Tutar = spnTutar.Value,
                        OdemeYontemi = y,
                        OdemeTarihi = DateTime.Now,
                        Aciklama = txtAciklama.Text
                    });
                    // Tahsilat kaydedildiyse pencereyi onaylı kapatır, hata varsa uyarı verir.
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                // Etiketleri, giriş kutularını ve kaydet butonunu pencere tablosuna ekler.
                tbl.Controls.Add(new LabelControl { Text = "Üye:" }, 0, 0); tbl.Controls.Add(cmbUye, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Tutar (₺):" }, 0, 1); tbl.Controls.Add(spnTutar, 1, 1);
                tbl.Controls.Add(new LabelControl { Text = "Ödeme Yöntemi:" }, 0, 2); tbl.Controls.Add(cmbYontem, 1, 2);
                tbl.Controls.Add(new LabelControl { Text = "Açıklama:" }, 0, 3); tbl.Controls.Add(txtAciklama, 1, 3);
                tbl.Controls.Add(btn, 1, 4);
                dlg.Controls.Add(tbl);
                // Yeni tahsilat eklendiyse ana ödeme tablosunu günceller.
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Tabloda seçili olan ödeme kaydını onay aldıktan sonra veritabanından siler.
        private void SeciliOdemeSil()
        {
            // Seçili satırın ödeme kimliğini alır, geçerli değilse çıkar.
            var id = _view.GetFocusedRowCellValue("Id");
            if (!(id is int odemeId)) return;
            // Ödeme silme işlemi için kullanıcıdan onay ister.
            if (!UiHelper.OnaySor("Seçili ödeme kaydı silinsin mi?")) return;
            // Seçili ödemeyi servis üzerinden siler ve sonuca göre listeyi yeniler.
            var res = AppContextServices.Odemeler.OdemeSil(odemeId);
            if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
            else UiHelper.Hata(res.Mesaj);
        }

        // Tarih aralığı ve ödeme yöntemi filtresine göre tahsilat listesini yeniler ve toplam tutarı hesaplar.
        public override void VerileriYenile()
        {
            // Kullanıcı "Tümü" dışında bir ödeme yöntemi seçtiyse enum değerine dönüştürür.
            OdemeYontemi? yontem = null;
            if (_cmbYontem.SelectedIndex > 0 && Enum.TryParse(_cmbYontem.Text, out OdemeYontemi parsed))
                yontem = parsed;

            // Filtrelere uyan ödemeleri veritabanından çekip tablo sütunlarına uygun şekilde biçimlendirir.
            var liste = AppContextServices.Odemeler
                .TumOdemeleriGetir(_dtBaslangic.DateTime, _dtBitis.DateTime, yontem)
                .Select(o => new
                {
                    o.Id,
                    o.MakbuzNo,
                    Tarih = o.OdemeTarihi.ToString("dd.MM.yyyy HH:mm"),
                    Uye = o.Uye?.AdSoyad,
                    Paket = o.Uyelik?.Paket?.PaketAdi ?? "-",
                    Tutar = o.Tutar,
                    Yontem = o.OdemeYontemi.ToString(),
                    Personel = o.Personel?.AdSoyad ?? "-",
                    o.Aciklama
                }).ToList();

            // Ödeme listesini tabloya bağlar ve teknik Id sütununu gizler.
            _grid.DataSource = liste;
            if (_view.Columns["Id"] != null) _view.Columns["Id"].Visible = false;
            // Tutar sütununa para biçimi ile tablo alt toplamı ekler.
            if (_view.Columns["Tutar"] != null)
            {
                _view.Columns["Tutar"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
                _view.Columns["Tutar"].DisplayFormat.FormatString = "N2";
                _view.Columns["Tutar"].SummaryItem.SummaryType = DevExpress.Data.SummaryItemType.Sum;
                _view.Columns["Tutar"].SummaryItem.DisplayFormat = "Toplam: {0:N2} ₺";
            }
        }
    }
}
