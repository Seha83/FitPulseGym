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
    // Üyelerin boy, kilo, yağ oranı, BKİ ve BMR ölçümlerini tablo ve çizgi grafikle takip eden modüldür.
    public class OlcumlerModule : BaseModuleControl
    {
        // Üst başlık çubuğunda gösterilecek modül başlığını döndürür.
        public override string ModulBasligi => "Vücut Ölçüm & BKİ Gelişim Takibi";

        // Üye filtresi, ölçüm tablosu ve gelişim grafiği kontrollerini tutar.
        private LookUpEdit _cmbUyeFiltre;
        private GridControl _grid;
        private GridView _view;
        private ChartControl _chart;

        // Modül açıldığında yerleşimi ayarlar, grafik ve tablo arayüzünü kurar ve ölçümleri yükler.
        public OlcumlerModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Üst işlem ve üye filtre çubuğu ile gelişim grafiği ve ölçüm tablosunu ekrana yerleştirir.
        private void ArayuzOlustur()
        {
            // Ölçüm ekleme, silme ve üye filtreleme araçlarını taşıyacak üst çubuğu oluşturur.
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48 };

            // Yeni vücut ölçümü ekleme penceresini açan butonu oluşturur.
            var btnEkle = UiHelper.StilButon("+ Yeni Ölçüm Ekle", UiHelper.AccentEmerald, 145);
            btnEkle.Click += (s, e) => YeniOlcumDialog();

            // Tabloda seçili olan ölçüm kaydını onay alarak silen butonu oluşturur.
            var btnSil = UiHelper.StilButon("Seçili Ölçümü Sil", UiHelper.AccentRose, 135);
            btnSil.Click += (s, e) =>
            {
                // Seçili ölçüm satırının kimliğini alır, geçerli değilse işlemi durdurur.
                var idObj = _view.GetFocusedRowCellValue("Id");
                if (!(idObj is int id)) return;
                // Silmeden önce kullanıcıdan onay ister.
                if (!UiHelper.OnaySor("Seçili ölçüm kaydı silinsin mi?")) return;
                // Ölçüm kaydını servis üzerinden siler ve sonuca göre ekranı günceller.
                var res = AppContextServices.Olcumler.OlcumSil(id);
                if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
                else UiHelper.Hata(res.Mesaj);
            };

            // Belirli bir üyenin gelişimini filtrelemek için üye seçim kutusunu oluşturur.
            _cmbUyeFiltre = new LookUpEdit { Width = 240, Height = 30 };
            _cmbUyeFiltre.Properties.NullText = "Üye seç (Gelişim grafiği)...";
            _cmbUyeFiltre.Properties.DisplayMember = "Ad";
            _cmbUyeFiltre.Properties.ValueMember = "Id";
            _cmbUyeFiltre.EditValueChanged += (s, e) => ListeVeGrafigiGuncelle();

            // Üye filtresini temizleyip tüm üyelerin ölçümlerini gösteren butonu ekler.
            var btnTumu = UiHelper.StilButon("Tüm Üyeler", null, 100);
            btnTumu.Click += (s, e) => { _cmbUyeFiltre.EditValue = null; ListeVeGrafigiGuncelle(); };

            // Butonları ve filtre kontrollerini üst çubuğa yerleştirir.
            bar.Controls.AddRange(new Control[]
            {
                btnEkle, btnSil,
                new LabelControl { Text = "   Üye Filtresi:", Padding = new Padding(8, 9, 4, 0) },
                _cmbUyeFiltre, btnTumu
            });

            // Ekranı üstte gelişim grafiği, altta ölçüm tablosu olacak şekilde yatay ikiye böler.
            var split = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 260 };

            // Kilo ve yağ oranı değişimini gösterecek çizgi grafiği üst panele ekler.
            _chart = new ChartControl { Dock = DockStyle.Fill };
            _chart.Titles.Add(new ChartTitle { Text = "Üye Kilo (kg) ve Yağ Oranı (%) Gelişim Grafiği", Font = new Font("Segoe UI Semibold", 11f) });
            split.Panel1.Controls.Add(_chart);

            // Tüm ölçüm geçmişini gösterecek tabloyu alt panele yerleştirir.
            _grid = new GridControl { Dock = DockStyle.Fill };
            _view = new GridView(_grid);
            _grid.MainView = _view;
            UiHelper.GridViewStilUygula(_view, true, false);
            split.Panel2.Controls.Add(_grid);

            // Bölünmüş alanı ve üst araç çubuğunu modül ekranına ekler.
            Controls.Add(split);
            Controls.Add(bar);
        }

        // Seçili üye için yeni vücut ölçümü girmek ve BKİ/BMR hesaplattırmak üzere pencere açar.
        private void YeniOlcumDialog()
        {
            // Aktif üyeleri ve antrenörleri getirir, hiç üye yoksa kullanıcıyı uyarır.
            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir(true);
            var antrenorler = AppContextServices.Antrenorler.TumunuGetir();
            if (!uyeler.Any()) { UiHelper.Uyari("Önce üye kaydı oluşturmalısınız."); return; }

            // Sabit boyutlu vücut ölçümü giriş penceresini açar ve kapanınca bellekten temizler.
            using (var dlg = new XtraForm { Text = "Yeni Vücut Ölçümü (Otomatik BKİ & BMR)", Size = new Size(460, 420), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                // Etiketleri ve sayısal giriş alanlarını iki sütuna hizalayan tabloyu kurar.
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 9, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                // Ölçümü yapılacak üyeyi seçmek için açılır listeyi hazırlar.
                var cmbUye = new LookUpEdit { Dock = DockStyle.Fill };
                cmbUye.Properties.DataSource = uyeler.Select(u => new { u.Id, Ad = $"{u.UyeKodu} - {u.AdSoyad}" }).ToList();
                cmbUye.Properties.DisplayMember = "Ad"; cmbUye.Properties.ValueMember = "Id";
                cmbUye.EditValue = _cmbUyeFiltre.EditValue ?? uyeler.First().Id;

                // Ölçümü alan antrenörü seçmek için açılır listeyi doldurur.
                var cmbAnt = new LookUpEdit { Dock = DockStyle.Fill };
                cmbAnt.Properties.DataSource = antrenorler.Select(a => new { a.Id, Ad = a.AdSoyad }).ToList();
                cmbAnt.Properties.DisplayMember = "Ad"; cmbAnt.Properties.ValueMember = "Id";
                if (antrenorler.Any()) cmbAnt.EditValue = antrenorler.First().Id;

                // Boy, kilo, yağ oranı, kas kütlesi, bel çevresi ve not giriş kutularını oluşturur.
                var spnBoy = new SpinEdit { Dock = DockStyle.Fill, Value = 175 }; spnBoy.Properties.MinValue = 110; spnBoy.Properties.MaxValue = 230;
                var spnKilo = new SpinEdit { Dock = DockStyle.Fill, Value = 76 }; spnKilo.Properties.MinValue = 30; spnKilo.Properties.MaxValue = 250;
                var spnYag = new SpinEdit { Dock = DockStyle.Fill, Value = 18 }; spnYag.Properties.MinValue = 3; spnYag.Properties.MaxValue = 60;
                var spnKas = new SpinEdit { Dock = DockStyle.Fill, Value = 34 }; spnKas.Properties.MinValue = 10; spnKas.Properties.MaxValue = 120;
                var spnBel = new SpinEdit { Dock = DockStyle.Fill, Value = 84 }; spnBel.Properties.MinValue = 40; spnBel.Properties.MaxValue = 200;
                var txtNot = new TextEdit { Dock = DockStyle.Fill, Text = "Periyodik ölçüm" };

                // Girilen ölçüm değerleriyle BKİ ve BMR hesaplatıp kaydeden butonu hazırlar.
                var btn = UiHelper.StilButon("Hesapla ve Kaydet", UiHelper.AccentEmerald, 160);
                btn.Click += (s, e) =>
                {
                    // Form değerlerinden yeni bir vücut ölçümü nesnesi oluşturup servise kaydeder.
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
                    // Ölçüm kaydedildiyse pencereyi olumlu kapatır, aksi halde uyarı gösterir.
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                // Tüm etiketleri, giriş kutularını ve kaydet butonunu form tablosuna yerleştirir.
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
                // Yeni ölçüm eklendiyse tablo ve grafiği günceller.
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Üye filtresini güncel üye listesiyle doldurur ve varsayılan seçime göre tabloyu yeniler.
        public override void VerileriYenile()
        {
            // Tüm üyeleri sıraya dizerek filtre açılır listesine bağlar.
            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir()
                .OrderBy(u => u.Id)
                .Select(u => new { u.Id, Ad = $"{u.UyeKodu} - {u.AdSoyad}" }).ToList();
            _cmbUyeFiltre.Properties.DataSource = uyeler;
            // Henüz bir üye seçilmediyse ölçümü olan ilk üyeyi otomatik seçer, seçiliyse listeyi yeniler.
            if (_cmbUyeFiltre.EditValue == null && uyeler.Any())
            {
                var ilkOlcum = AppContextServices.Olcumler.TumOlcumleriGetir().FirstOrDefault();
                _cmbUyeFiltre.EditValue = ilkOlcum?.UyeId ?? uyeler.First().Id;
            }
            else
                ListeVeGrafigiGuncelle();
        }

        // Seçili üyeye veya tüm üyelere ait ölçümleri tabloya aktarır ve kilo-yağ çizgi grafiğini çizer.
        private void ListeVeGrafigiGuncelle()
        {
            // Seçili üye filtresine göre ölçüm kayıtlarını servisten getirir.
            int? uyeId = _cmbUyeFiltre.EditValue as int?;
            var olcumler = AppContextServices.Olcumler.TumOlcumleriGetir(uyeId);

            // Ölçüm kayıtlarını BKİ, kategori ve BMR değerleriyle birlikte tabloya doldurur.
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

            // Teknik kimlik sütununu kullanıcıdan gizler.
            if (_view.Columns["Id"] != null) _view.Columns["Id"].Visible = false;

            // Eski grafik serilerini temizler ve ölçüm yoksa grafik çizimini atlar.
            _chart.Series.Clear();
            var sirali = olcumler.OrderBy(x => x.OlcumTarihi).ToList();
            if (!sirali.Any()) return;

            // Kilo ve yağ oranı için iki ayrı çizgi serisi oluşturur.
            var sKilo = new Series("Kilo (kg)", ViewType.Line);
            var sYag = new Series("Yağ Oranı (%)", ViewType.Line);
            // Tarihe göre sıralanmış her ölçümü ilgili çizgi serisine veri noktası olarak ekler.
            foreach (var o in sirali)
            {
                string etiket = uyeId.HasValue ? o.OlcumTarihi.ToString("dd.MM.yy") : $"{o.Uye?.Ad} ({o.OlcumTarihi:dd.MM})";
                sKilo.Points.Add(new SeriesPoint(etiket, o.KiloKg));
                sYag.Points.Add(new SeriesPoint(etiket, o.YagOrani));
            }
            // Serilerin etiketlerini, renklerini ve nokta işaretçilerini ayarlayıp grafiğe ekler.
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
