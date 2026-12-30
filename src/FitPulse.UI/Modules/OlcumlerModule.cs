using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using FitPulse.Entities.Concrete;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI.Modules
{
    // Üyelerin vücut ölçümlerini, BKİ/BMR değerlerini ve kilo-yağ gelişim grafiğini takip ettiğimiz ekran.
    public class OlcumlerModule : BaseModuleControl
    {
        public override string ModulBasligi => "Vücut Ölçüm & BKİ Gelişim Takibi";

        private LookUpEdit _cmbUyeFiltre;
        private GridControl _grid;
        private GridView _view;
        private ChartControl _chart;

        public OlcumlerModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Üye filtre çubuğunu, gelişim grafiğini ve ölçüm geçmişi tablosunu kurduğumuz bölüm.
        private void ArayuzOlustur()
        {
            // Yeni ölçüm ekleme, silme ve DevExpress LookUpEdit üye filtresi barı.
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48 };

            var btnEkle = UiHelper.StilButon("+ Yeni Ölçüm Ekle", UiHelper.AccentEmerald, 145);
            btnEkle.Click += (s, e) => YeniOlcumDialog();

            var btnSil = UiHelper.StilButon("Seçili Ölçümü Sil", UiHelper.AccentRose, 135);
            btnSil.Click += (s, e) =>
            {
                var idObj = _view.GetFocusedRowCellValue("Id");
                if (!(idObj is int id)) return;
                if (!UiHelper.OnaySor("Seçili ölçüm kaydı silinsin mi?")) return;
                var res = AppContextServices.Olcumler.OlcumSil(id);
                if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
                else UiHelper.Hata(res.Mesaj);
            };

            _cmbUyeFiltre = new LookUpEdit { Width = 240, Height = 30 };
            _cmbUyeFiltre.Properties.NullText = "Üye seç (Gelişim grafiği)...";
            _cmbUyeFiltre.Properties.DisplayMember = "Ad";
            _cmbUyeFiltre.Properties.ValueMember = "Id";
            _cmbUyeFiltre.EditValueChanged += (s, e) => ListeVeGrafigiGuncelle();

            var btnTumu = UiHelper.StilButon("Tüm Üyeler", null, 100);
            btnTumu.Click += (s, e) => { _cmbUyeFiltre.EditValue = null; ListeVeGrafigiGuncelle(); };

            bar.Controls.AddRange(new Control[]
            {
                btnEkle, btnSil,
                new LabelControl { Text = "   Üye Filtresi:", Padding = new Padding(8, 9, 4, 0) },
                _cmbUyeFiltre, btnTumu
            });

            var split = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 260 };

            // DevExpress ChartControl: Seçili üyenin kilo ve yağ oranı değişimini çizgi grafikle gösterdiğimiz alan.
            _chart = new ChartControl { Dock = DockStyle.Fill };
            _chart.Titles.Add(new ChartTitle { Text = "Üye Kilo (kg) ve Yağ Oranı (%) Gelişim Grafiği", Font = new Font("Segoe UI Semibold", 11f) });
            split.Panel1.Controls.Add(_chart);

            // DevExpress GridControl: Vücut ölçümlerini, BKİ kategorisini ve BMR değerlerini listelediğimiz tablo.
            _grid = new GridControl { Dock = DockStyle.Fill };
            _view = new GridView(_grid);
            _grid.MainView = _view;
            UiHelper.GridViewStilUygula(_view, true, false);
            split.Panel2.Controls.Add(_grid);

            Controls.Add(split);
            Controls.Add(bar);
        }

        // Boy, kilo ve vücut değerlerini alıp BKİ ile BMR'yi otomatik hesaplayarak kaydettiğimiz pencere.
        private void YeniOlcumDialog()
        {
            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir(true);
            var antrenorler = AppContextServices.Antrenorler.TumunuGetir();
            if (!uyeler.Any()) { UiHelper.Uyari("Önce üye kaydı oluşturmalısınız."); return; }

            using (var dlg = new XtraForm { Text = "Yeni Vücut Ölçümü (Otomatik BKİ & BMR)", Size = new Size(460, 420), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 9, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                var cmbUye = new LookUpEdit { Dock = DockStyle.Fill };
                cmbUye.Properties.DataSource = uyeler.Select(u => new { u.Id, Ad = $"{u.UyeKodu} - {u.AdSoyad}" }).ToList();
                cmbUye.Properties.DisplayMember = "Ad"; cmbUye.Properties.ValueMember = "Id";
                cmbUye.EditValue = _cmbUyeFiltre.EditValue ?? uyeler.First().Id;

                var cmbAnt = new LookUpEdit { Dock = DockStyle.Fill };
                cmbAnt.Properties.DataSource = antrenorler.Select(a => new { a.Id, Ad = a.AdSoyad }).ToList();
                cmbAnt.Properties.DisplayMember = "Ad"; cmbAnt.Properties.ValueMember = "Id";
                if (antrenorler.Any()) cmbAnt.EditValue = antrenorler.First().Id;

                var spnBoy = new SpinEdit { Dock = DockStyle.Fill, Value = 175 }; spnBoy.Properties.MinValue = 110; spnBoy.Properties.MaxValue = 230;
                var spnKilo = new SpinEdit { Dock = DockStyle.Fill, Value = 76 }; spnKilo.Properties.MinValue = 30; spnKilo.Properties.MaxValue = 250;
                var spnYag = new SpinEdit { Dock = DockStyle.Fill, Value = 18 }; spnYag.Properties.MinValue = 3; spnYag.Properties.MaxValue = 60;
                var spnKas = new SpinEdit { Dock = DockStyle.Fill, Value = 34 }; spnKas.Properties.MinValue = 10; spnKas.Properties.MaxValue = 120;
                var spnBel = new SpinEdit { Dock = DockStyle.Fill, Value = 84 }; spnBel.Properties.MinValue = 40; spnBel.Properties.MaxValue = 200;
                var txtNot = new TextEdit { Dock = DockStyle.Fill, Text = "Periyodik ölçüm" };

                var btn = UiHelper.StilButon("Hesapla ve Kaydet", UiHelper.AccentEmerald, 160);
                btn.Click += (s, e) =>
                {
                    var res = AppContextServices.Olcumler.OlcumEkle(new VucutOlcumu
                    {
                        UyeId = (int)cmbUye.EditValue,
                        AntrenorId = cmbAnt.EditValue as int?,
                        OlcumTarihi = DateTime.Today,
                        BoyCm = (double)spnBoy.Value,
                        KiloKg = (double)spnKilo.Value,
                        YagOrani = (double)spnYag.Value,
                        KasKutlesiKg = (double)spnKas.Value,
                        BelCm = (double)spnBel.Value,
                        GogusCm = 95,
                        KolCm = 34,
                        Notlar = txtNot.Text
                    });
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                tbl.Controls.Add(new LabelControl { Text = "Üye:" }, 0, 0); tbl.Controls.Add(cmbUye, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Ölçen Antrenör:" }, 0, 1); tbl.Controls.Add(cmbAnt, 1, 1);
                tbl.Controls.Add(new LabelControl { Text = "Boy (cm):" }, 0, 2); tbl.Controls.Add(spnBoy, 1, 2);
                tbl.Controls.Add(new LabelControl { Text = "Kilo (kg):" }, 0, 3); tbl.Controls.Add(spnKilo, 1, 3);
                tbl.Controls.Add(new LabelControl { Text = "Yağ Oranı (%):" }, 0, 4); tbl.Controls.Add(spnYag, 1, 4);
                tbl.Controls.Add(new LabelControl { Text = "Kas Kütlesi (kg):" }, 0, 5); tbl.Controls.Add(spnKas, 1, 5);
                tbl.Controls.Add(new LabelControl { Text = "Bel Çevresi (cm):" }, 0, 6); tbl.Controls.Add(spnBel, 1, 6);
                tbl.Controls.Add(new LabelControl { Text = "Notlar:" }, 0, 7); tbl.Controls.Add(txtNot, 1, 7);
                tbl.Controls.Add(btn, 1, 8);
                dlg.Controls.Add(tbl);
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Üye filtresini doldurup varsayılan üyenin ölçüm ve grafiğini ekrana getirdiğimiz metot.
        public override void VerileriYenile()
        {
            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir()
                .OrderBy(u => u.Id)
                .Select(u => new { u.Id, Ad = $"{u.UyeKodu} - {u.AdSoyad}" }).ToList();
            _cmbUyeFiltre.Properties.DataSource = uyeler;
            if (_cmbUyeFiltre.EditValue == null && uyeler.Any())
            {
                var ilkOlcum = AppContextServices.Olcumler.TumOlcumleriGetir().FirstOrDefault();
                _cmbUyeFiltre.EditValue = ilkOlcum?.UyeId ?? uyeler.First().Id;
            }
            else
                ListeVeGrafigiGuncelle();
        }

        // Seçilen üyeye göre ölçüm tablosunu ve kilo-yağ oranı çizgi grafiğini yenilediğimiz blok.
        private void ListeVeGrafigiGuncelle()
        {
            int? uyeId = _cmbUyeFiltre.EditValue as int?;
            var olcumler = AppContextServices.Olcumler.TumOlcumleriGetir(uyeId);

            _grid.DataSource = olcumler.Select(v => new
            {
                v.Id,
                Uye = v.Uye?.AdSoyad,
                Tarih = v.OlcumTarihi.ToString("dd.MM.yyyy"),
                BoyCm = v.BoyCm,
                KiloKg = v.KiloKg,
                YagYuzde = v.YagOrani,
                KasKg = v.KasKutlesiKg,
                BKI = v.Bki,
                Kategori = v.BkiKategori,
                BMR = $"{v.Bmr:N0} kcal",
                Antrenor = v.Antrenor?.AdSoyad ?? "-"
            }).ToList();

            if (_view.Columns["Id"] != null) _view.Columns["Id"].Visible = false;

            _chart.Series.Clear();
            var sirali = olcumler.OrderBy(x => x.OlcumTarihi).ToList();
            if (!sirali.Any()) return;

            var sKilo = new Series("Kilo (kg)", ViewType.Line);
            var sYag = new Series("Yağ Oranı (%)", ViewType.Line);
            foreach (var o in sirali)
            {
                string etiket = uyeId.HasValue ? o.OlcumTarihi.ToString("dd.MM.yy") : $"{o.Uye?.Ad} ({o.OlcumTarihi:dd.MM})";
                sKilo.Points.Add(new SeriesPoint(etiket, o.KiloKg));
                sYag.Points.Add(new SeriesPoint(etiket, o.YagOrani));
            }
            sKilo.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
            sYag.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
            ((LineSeriesView)sKilo.View).Color = UiHelper.AccentBlue;
            ((LineSeriesView)sKilo.View).MarkerVisibility = DevExpress.Utils.DefaultBoolean.True;
            ((LineSeriesView)sYag.View).Color = UiHelper.AccentAmber;
            ((LineSeriesView)sYag.View).MarkerVisibility = DevExpress.Utils.DefaultBoolean.True;

            _chart.Series.Add(sKilo);
            _chart.Series.Add(sYag);
        }
    }
}
