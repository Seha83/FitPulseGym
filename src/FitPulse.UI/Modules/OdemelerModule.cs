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
    // Tahsilatları kaydettiğimiz, filtrelediğimiz ve PDF makbuz kestiğimiz kasa yönetim ekranı.
    public class OdemelerModule : BaseModuleControl
    {
        public override string ModulBasligi => "Ödeme & Kasa Yönetimi";

        public event Action<int> MakbuzPdfIstendi;

        private GridControl _grid;
        private GridView _view;
        private DateEdit _dtBaslangic, _dtBitis;
        private ComboBoxEdit _cmbYontem;

        public OdemelerModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Ödeme işlem butonlarını, tarih/yöntem filtrelerini ve kasa tablosunu oluşturduğumuz bölüm.
        private void ArayuzOlustur()
        {
            // Yeni tahsilat, PDF makbuz, tarih-yöntem filtresi ve Excel aktarma butonlarını koyduğumuz üst bar.
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 4, 0, 0) };

            var btnEkle = UiHelper.StilButon("+ Yeni Tahsilat", UiHelper.AccentEmerald, 130);
            btnEkle.Click += (s, e) => YeniOdemeDialog();

            var btnMakbuz = UiHelper.StilButon("PDF Makbuz Al", UiHelper.AccentBlue, 125);
            btnMakbuz.Click += (s, e) =>
            {
                var id = _view.GetFocusedRowCellValue("Id");
                if (id is int odemeId) MakbuzPdfIstendi?.Invoke(odemeId);
                else UiHelper.Uyari("Lütfen makbuz kesilecek ödemeyi seçin.");
            };

            var btnSil = UiHelper.StilButon("Sil", UiHelper.AccentRose, 70);
            btnSil.Visible = AppContextServices.YoneticiMi;
            btnSil.Click += (s, e) => SeciliOdemeSil();

            _dtBaslangic = new DateEdit { Width = 115, DateTime = DateTime.Today.AddMonths(-6) };
            _dtBitis = new DateEdit { Width = 115, DateTime = DateTime.Today };
            _cmbYontem = new ComboBoxEdit { Width = 125 };
            _cmbYontem.Properties.Items.Add("Tümü");
            _cmbYontem.Properties.Items.AddRange(Enum.GetNames(typeof(OdemeYontemi)));
            _cmbYontem.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            _cmbYontem.SelectedIndex = 0;

            var btnFiltre = UiHelper.StilButon("Filtrele", UiHelper.AccentSlate, 85);
            btnFiltre.Click += (s, e) => VerileriYenile();

            var btnExcel = UiHelper.StilButon("Excel", null, 75);
            btnExcel.Click += (s, e) => UiHelper.GridExcelDisaAktar(_grid, "FitPulse_Odemeler");

            bar.Controls.AddRange(new Control[]
            {
                btnEkle, btnMakbuz, btnSil,
                new LabelControl { Text = "  Başlangıç:", Padding = new Padding(6, 9, 2, 0) }, _dtBaslangic,
                new LabelControl { Text = " Bitiş:", Padding = new Padding(4, 9, 2, 0) }, _dtBitis,
                new LabelControl { Text = " Yöntem:", Padding = new Padding(4, 9, 2, 0) }, _cmbYontem,
                btnFiltre, btnExcel
            });

            // DevExpress GridControl: Tüm ödemeleri ve kasa alt toplamını listelediğimiz tablo.
            _grid = new GridControl { Dock = DockStyle.Fill };
            _view = new GridView(_grid);
            _grid.MainView = _view;
            UiHelper.GridViewStilUygula(_view, true, true);

            Controls.Add(_grid);
            Controls.Add(bar);
        }

        // Üye seçip tutar ve ödeme yöntemiyle yeni tahsilat kaydı eklediğimiz pencere.
        private void YeniOdemeDialog()
        {
            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir(true);
            if (!uyeler.Any()) { UiHelper.Uyari("Önce bir üye eklemelisiniz."); return; }

            using (var dlg = new XtraForm { Text = "Yeni Ödeme / Tahsilat Kaydı", Size = new Size(430, 300), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                var cmbUye = new LookUpEdit { Dock = DockStyle.Fill };
                cmbUye.Properties.DataSource = uyeler.Select(u => new { u.Id, Ad = $"{u.UyeKodu} - {u.AdSoyad}" }).ToList();
                cmbUye.Properties.DisplayMember = "Ad";
                cmbUye.Properties.ValueMember = "Id";
                cmbUye.EditValue = uyeler.First().Id;

                var spnTutar = new SpinEdit { Dock = DockStyle.Fill, Value = 1500 };
                spnTutar.Properties.MinValue = 1; spnTutar.Properties.MaxValue = 250000;

                var cmbYontem = new ComboBoxEdit { Dock = DockStyle.Fill };
                cmbYontem.Properties.Items.AddRange(Enum.GetNames(typeof(OdemeYontemi)));
                cmbYontem.SelectedIndex = 1;

                var txtAciklama = new TextEdit { Dock = DockStyle.Fill, Text = "PT / Ek Hizmet Tahsilatı" };

                var btn = UiHelper.StilButon("Tahsilatı Kaydet", UiHelper.AccentEmerald, 150);
                btn.Click += (s, e) =>
                {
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
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                tbl.Controls.Add(new LabelControl { Text = "Üye:" }, 0, 0); tbl.Controls.Add(cmbUye, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Tutar (₺):" }, 0, 1); tbl.Controls.Add(spnTutar, 1, 1);
                tbl.Controls.Add(new LabelControl { Text = "Ödeme Yöntemi:" }, 0, 2); tbl.Controls.Add(cmbYontem, 1, 2);
                tbl.Controls.Add(new LabelControl { Text = "Açıklama:" }, 0, 3); tbl.Controls.Add(txtAciklama, 1, 3);
                tbl.Controls.Add(btn, 1, 4);
                dlg.Controls.Add(tbl);
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Yalnızca yöneticinin seçili ödeme kaydını onay alarak sildiği metot.
        private void SeciliOdemeSil()
        {
            var id = _view.GetFocusedRowCellValue("Id");
            if (!(id is int odemeId)) return;
            if (!UiHelper.OnaySor("Seçili ödeme kaydı silinsin mi?")) return;
            var res = AppContextServices.Odemeler.OdemeSil(odemeId);
            if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
            else UiHelper.Hata(res.Mesaj);
        }

        // Seçili tarih aralığı ve ödeme yöntemine göre tahsilatları getirip toplam tutarı hesapladığımız kısım.
        public override void VerileriYenile()
        {
            OdemeYontemi? yontem = null;
            if (_cmbYontem.SelectedIndex > 0 && Enum.TryParse(_cmbYontem.Text, out OdemeYontemi parsed))
                yontem = parsed;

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

            _grid.DataSource = liste;
            if (_view.Columns["Id"] != null) _view.Columns["Id"].Visible = false;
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
