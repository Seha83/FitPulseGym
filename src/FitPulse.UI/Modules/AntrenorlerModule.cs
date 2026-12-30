using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using FitPulse.Entities.Concrete;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI.Modules
{
    // Antrenör ve kişisel eğitmen (PT) kadrosunu yönettiğimiz ekran.
    public class AntrenorlerModule : BaseModuleControl
    {
        public override string ModulBasligi => "Antrenör & PT Kadrosu";

        private GridControl _grid;
        private GridView _view;

        public AntrenorlerModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Üstteki işlem butonlarını ve antrenör tablosunu kurduğumuz bölüm.
        private void ArayuzOlustur()
        {
            // Yöneticiye özel ekleme ve silme butonlarını yerleştirdiğimiz üst bar.
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46 };

            var btnEkle = UiHelper.StilButon("+ Yeni Antrenör", UiHelper.AccentEmerald, 135);
            btnEkle.Visible = AppContextServices.YoneticiMi;
            btnEkle.Click += (s, e) => AntrenorEkleDialog();

            var btnSil = UiHelper.StilButon("Seçili Antrenörü Sil", UiHelper.AccentRose, 145);
            btnSil.Visible = AppContextServices.YoneticiMi;
            btnSil.Click += (s, e) =>
            {
                var idObj = _view.GetFocusedRowCellValue("Id");
                if (!(idObj is int id)) return;
                if (!UiHelper.OnaySor("Seçili antrenör silinsin mi?")) return;
                var res = AppContextServices.Antrenorler.Sil(id);
                if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
                else UiHelper.Uyari(res.Mesaj);
            };

            var btnYenile = UiHelper.StilButon("Yenile", null, 90);
            btnYenile.Click += (s, e) => VerileriYenile();

            bar.Controls.AddRange(new Control[] { btnEkle, btnSil, btnYenile });

            // DevExpress GridControl: Antrenör kadrosunu listelediğimiz tablo.
            _grid = new GridControl { Dock = DockStyle.Fill };
            _view = new GridView(_grid);
            _grid.MainView = _view;
            UiHelper.GridViewStilUygula(_view, false, true);

            Controls.Add(_grid);
            Controls.Add(bar);
        }

        // Yeni antrenör bilgilerini alıp kaydettiğimiz DevExpress XtraForm penceresi.
        private void AntrenorEkleDialog()
        {
            using (var dlg = new XtraForm { Text = "Yeni Antrenör Kaydı", Size = new Size(450, 380), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 8, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                var txtAd = new TextEdit { Dock = DockStyle.Fill };
                var txtSoyad = new TextEdit { Dock = DockStyle.Fill };
                var txtTel = new TextEdit { Dock = DockStyle.Fill };
                var txtUzmanlik = new TextEdit { Dock = DockStyle.Fill, Text = "Fitness & PT" };
                var txtSertifika = new TextEdit { Dock = DockStyle.Fill, Text = "TVGFBF-2" };
                var spnMaas = new SpinEdit { Dock = DockStyle.Fill, Value = 32000 }; spnMaas.Properties.MaxValue = 250000;
                var spnPt = new SpinEdit { Dock = DockStyle.Fill, Value = 700 }; spnPt.Properties.MaxValue = 10000;

                var btn = UiHelper.StilButon("Kaydet", UiHelper.AccentEmerald, 130);
                btn.Click += (s, e) =>
                {
                    var res = AppContextServices.Antrenorler.Ekle(new Antrenor
                    {
                        Ad = txtAd.Text,
                        Soyad = txtSoyad.Text,
                        Telefon = txtTel.Text,
                        UzmanlikAlani = txtUzmanlik.Text,
                        SertifikaNo = txtSertifika.Text,
                        DeneyimYili = 3,
                        TabanMaas = spnMaas.Value,
                        SaatlikPtUcreti = spnPt.Value
                    });
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                tbl.Controls.Add(new LabelControl { Text = "Ad *:" }, 0, 0); tbl.Controls.Add(txtAd, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Soyad *:" }, 0, 1); tbl.Controls.Add(txtSoyad, 1, 1);
                tbl.Controls.Add(new LabelControl { Text = "Telefon:" }, 0, 2); tbl.Controls.Add(txtTel, 1, 2);
                tbl.Controls.Add(new LabelControl { Text = "Uzmanlık:" }, 0, 3); tbl.Controls.Add(txtUzmanlik, 1, 3);
                tbl.Controls.Add(new LabelControl { Text = "Sertifika No:" }, 0, 4); tbl.Controls.Add(txtSertifika, 1, 4);
                tbl.Controls.Add(new LabelControl { Text = "Taban Maaş (₺):" }, 0, 5); tbl.Controls.Add(spnMaas, 1, 5);
                tbl.Controls.Add(new LabelControl { Text = "Saatlik PT (₺):" }, 0, 6); tbl.Controls.Add(spnPt, 1, 6);
                tbl.Controls.Add(btn, 1, 7);
                dlg.Controls.Add(tbl);
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Antrenörleri ve ders sayısına göre tahmini aylık kazançlarını tabloya yüklediğimiz kısım.
        public override void VerileriYenile()
        {
            var liste = AppContextServices.Antrenorler.TumunuGetir().Select(a => new
            {
                a.Id,
                AdSoyad = a.AdSoyad,
                a.Telefon,
                a.UzmanlikAlani,
                a.SertifikaNo,
                Deneyim = $"{a.DeneyimYili} yıl",
                DersSayisi = a.GrupDersleri.Count,
                TabanMaas = a.TabanMaas,
                SaatlikPt = a.SaatlikPtUcreti,
                TahminiAylikKazanc = a.AylikKazancHesapla(a.GrupDersleri.Count * 4)
            }).ToList();

            _grid.DataSource = liste;
            if (_view.Columns["Id"] != null) _view.Columns["Id"].Visible = false;
        }
    }
}
