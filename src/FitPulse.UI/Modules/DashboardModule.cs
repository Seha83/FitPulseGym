using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGauges.Core.Base;
using DevExpress.XtraGauges.Core.Model;
using DevExpress.XtraGauges.Win;
using DevExpress.XtraGauges.Win.Gauges.Circular;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using FitPulse.Entities.Enums;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI.Modules
{
    // Salonun anlık özetini KPI kartları, grafikler ve doluluk ibresiyle gösterdiğimiz ana ekran.
    public class DashboardModule : BaseModuleControl
    {
        public override string ModulBasligi => "Genel Bakış ve Canlı Dashboard";

        private LabelControl _lblAktifUye, _lblAktifUyeAlt;
        private LabelControl _lblBuAyGelir, _lblBuAyGelirAlt;
        private LabelControl _lblSalonda, _lblSalondaAlt;
        private LabelControl _lblYaklasan, _lblYaklasanAlt;
        private LabelControl _lblChurn, _lblChurnAlt;

        private ChartControl _chartGelir;
        private ChartControl _chartPaket;
        private ChartControl _chartYogunluk;
        private ArcScaleComponent _gaugeScale;
        private LabelControl _lblGaugeDeger;
        private GridControl _gridYaklasan;
        private GridView _viewYaklasan;

        public DashboardModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(12);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Dashboard ekranını üstte KPI kartları, ortada ve altta grafikler olacak şekilde böldüğümüz yer.
        private void ArayuzOlustur()
        {
            var anaTablo = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3
            };
            anaTablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 122));
            anaTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            anaTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

            // Üst satırda aktif üye, gelir, salondaki kişi sayısı ve kayıp riski KPI kartlarını dizdiğimiz blok.
            var kpiPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1
            };
            for (int i = 0; i < 5; i++)
                kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));

            var k1 = UiHelper.KpiKartiOlustur("AKTİF ÜYELİKLER", "0", "Toplam üye: 0", UiHelper.AccentBlue, out _lblAktifUye, out _lblAktifUyeAlt);
            var k2 = UiHelper.KpiKartiOlustur("BU AYKİ GELİR", "0 ₺", "Toplam kasa: 0 ₺", UiHelper.AccentEmerald, out _lblBuAyGelir, out _lblBuAyGelirAlt);
            var k3 = UiHelper.KpiKartiOlustur("ŞU AN SALONDA", "0", "Bugünkü giriş: 0", UiHelper.AccentPurple, out _lblSalonda, out _lblSalondaAlt);
            var k4 = UiHelper.KpiKartiOlustur("SÜRESİ YAKLAŞAN", "0", "Önümüzdeki 10 gün", UiHelper.AccentAmber, out _lblYaklasan, out _lblYaklasanAlt);
            var k5 = UiHelper.KpiKartiOlustur("ML.NET KAYIP RİSKİ", "0", "Yüksek/Kritik riskli", UiHelper.AccentRose, out _lblChurn, out _lblChurnAlt);

            k1.Dock = k2.Dock = k3.Dock = k4.Dock = k5.Dock = DockStyle.Fill;
            kpiPanel.Controls.Add(k1, 0, 0);
            kpiPanel.Controls.Add(k2, 1, 0);
            kpiPanel.Controls.Add(k3, 2, 0);
            kpiPanel.Controls.Add(k4, 3, 0);
            kpiPanel.Controls.Add(k5, 4, 0);

            // DevExpress ChartControl: Orta satırda 6 aylık gelir trendi ve paket dağılım grafiklerini koyduğumuz bölüm.
            var ortaPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            ortaPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            ortaPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));

            _chartGelir = GrafikOlustur("Son 6 Aylık Gelir Trendi (₺)");
            _chartPaket = GrafikOlustur("Üyelik Paketi Dağılımı");

            ortaPanel.Controls.Add(GrafikKapsayici(_chartGelir), 0, 0);
            ortaPanel.Controls.Add(GrafikKapsayici(_chartPaket), 1, 0);

            // Alt satırda 7 günlük giriş yoğunluğunu, canlı doluluk ibresini ve süresi yaklaşanlar tablosunu yerleştirdiğimiz kısım.
            var altPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1
            };
            altPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
            altPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
            altPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));

            _chartYogunluk = GrafikOlustur("Son 7 Günlük Giriş Yoğunluğu");
            altPanel.Controls.Add(GrafikKapsayici(_chartYogunluk), 0, 0);
            altPanel.Controls.Add(GaugeKartiOlustur(), 1, 0);
            altPanel.Controls.Add(YaklasanGridKartiOlustur(), 2, 0);

            anaTablo.Controls.Add(kpiPanel, 0, 0);
            anaTablo.Controls.Add(ortaPanel, 0, 1);
            anaTablo.Controls.Add(altPanel, 0, 2);
            Controls.Add(anaTablo);
        }

        // Başlıklı ve sade görünümlü bir DevExpress ChartControl oluşturduğumuz yardımcı metot.
        private static ChartControl GrafikOlustur(string baslik)
        {
            var chart = new ChartControl { Dock = DockStyle.Fill };
            var title = new ChartTitle { Text = baslik, Font = new Font("Segoe UI Semibold", 11f) };
            chart.Titles.Add(title);
            chart.BorderOptions.Visibility = DevExpress.Utils.DefaultBoolean.False;
            return chart;
        }

        private static PanelControl GrafikKapsayici(Control icerik)
        {
            var pnl = new PanelControl
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(6),
                Padding = new Padding(6)
            };
            pnl.Controls.Add(icerik);
            return pnl;
        }

        // DevExpress GaugeControl: Salonun anlık doluluk yüzdesini renkli ibreyle gösterdiğimiz kart.
        private PanelControl GaugeKartiOlustur()
        {
            var pnl = new PanelControl
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(6),
                Padding = new Padding(8)
            };

            var lbl = new LabelControl { Text = "Anlık Salon Doluluğu", Dock = DockStyle.Top };
            lbl.Appearance.Font = new Font("Segoe UI Semibold", 10.5f);

            var gauge = new GaugeControl { Dock = DockStyle.Fill };
            var circular = gauge.AddCircularGauge();
            circular.AddDefaultElements();

            _gaugeScale = circular.Scales[0];
            _gaugeScale.MinValue = 0;
            _gaugeScale.MaxValue = 100;
            _gaugeScale.StartAngle = -210;
            _gaugeScale.EndAngle = 30;
            _gaugeScale.MajorTickCount = 6;
            _gaugeScale.MinorTickCount = 4;

            var r1 = new ArcScaleRange { StartValue = 0, EndValue = 50, AppearanceRange = { ContentBrush = new DevExpress.XtraGauges.Core.Drawing.SolidBrushObject(UiHelper.AccentEmerald) } };
            var r2 = new ArcScaleRange { StartValue = 50, EndValue = 80, AppearanceRange = { ContentBrush = new DevExpress.XtraGauges.Core.Drawing.SolidBrushObject(UiHelper.AccentAmber) } };
            var r3 = new ArcScaleRange { StartValue = 80, EndValue = 100, AppearanceRange = { ContentBrush = new DevExpress.XtraGauges.Core.Drawing.SolidBrushObject(UiHelper.AccentRose) } };
            _gaugeScale.Ranges.AddRange(new IRange[] { r1, r2, r3 });

            _lblGaugeDeger = new LabelControl
            {
                Text = "%0 Doluluk",
                Dock = DockStyle.Bottom,
                AutoSizeMode = LabelAutoSizeMode.None,
                Height = 24
            };
            _lblGaugeDeger.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            _lblGaugeDeger.Appearance.Font = new Font("Segoe UI Bold", 10f);

            pnl.Controls.Add(gauge);
            pnl.Controls.Add(_lblGaugeDeger);
            pnl.Controls.Add(lbl);
            return pnl;
        }

        // DevExpress GridControl: Önümüzdeki 10 günde üyeliği bitecek kişileri listelediğimiz kart.
        private PanelControl YaklasanGridKartiOlustur()
        {
            var pnl = new PanelControl
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(6),
                Padding = new Padding(8)
            };

            var lbl = new LabelControl { Text = "Süresi Yaklaşan Üyelikler (Önümüzdeki 10 Gün)", Dock = DockStyle.Top, Padding = new Padding(0, 0, 0, 6) };
            lbl.Appearance.Font = new Font("Segoe UI Semibold", 10.5f);

            _gridYaklasan = new GridControl { Dock = DockStyle.Fill };
            _viewYaklasan = new GridView(_gridYaklasan);
            _gridYaklasan.MainView = _viewYaklasan;
            UiHelper.GridViewStilUygula(_viewYaklasan, grupPanelGoster: false);
            _viewYaklasan.OptionsFind.AlwaysVisible = false;

            pnl.Controls.Add(_gridYaklasan);
            pnl.Controls.Add(lbl);
            return pnl;
        }

        // Veritabanından ve ML.NET modelinden gelen canlı istatistiklerle tüm kart ve grafikleri güncellediğimiz bölüm.
        public override void VerileriYenile()
        {
            var ozet = AppContextServices.Dashboard.OzetGetir();
            var churnTahminler = AppContextServices.Churn.TumUyelerIcinTahminYap();
            int yuksekRisk = churnTahminler.Count(x => x.RiskSeviyesi == ChurnRiskSeviyesi.Yuksek || x.RiskSeviyesi == ChurnRiskSeviyesi.Kritik);

            _lblAktifUye.Text = ozet.AktifUyelikSayisi.ToString();
            _lblAktifUyeAlt.Text = $"Toplam: {ozet.ToplamUyeSayisi} | Dondurulmuş: {ozet.DondurulmusUyelikSayisi}";

            _lblBuAyGelir.Text = $"{ozet.BuAykiGelir:N0} ₺";
            _lblBuAyGelirAlt.Text = $"Genel toplam: {ozet.ToplamGelir:N0} ₺";

            _lblSalonda.Text = ozet.SuAnSalondaSayisi.ToString();
            _lblSalondaAlt.Text = $"Bugünkü toplam giriş: {ozet.BugunkuGirisSayisi}";

            _lblYaklasan.Text = ozet.YaklasanBitimSayisi.ToString();
            _lblYaklasanAlt.Text = "Yenileme takibi önerilir";

            _lblChurn.Text = yuksekRisk.ToString();
            _lblChurnAlt.Text = "ML.NET FastTree tahmini";

            // DevExpress ChartControl: Son 6 aylık gelir grafiğini çizdiğimiz blok.
            _chartGelir.Series.Clear();
            var gelirSeri = new Series("Aylık Gelir (₺)", ViewType.SplineArea);
            foreach (var g in ozet.AylikGelirler)
                gelirSeri.Points.Add(new SeriesPoint(g.AyEtiketi, g.Tutar));
            gelirSeri.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
            ((SplineAreaSeriesView)gelirSeri.View).Color = UiHelper.AccentBlue;
            ((SplineAreaSeriesView)gelirSeri.View).Transparency = 120;
            _chartGelir.Series.Add(gelirSeri);
            _chartGelir.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;

            // DevExpress ChartControl: Üyelik paketlerinin dağılımını halka grafikle gösterdiğimiz blok.
            _chartPaket.Series.Clear();
            var paketSeri = new Series("Paketler", ViewType.Doughnut);
            foreach (var p in ozet.PaketDagilimi)
                paketSeri.Points.Add(new SeriesPoint(p.PaketAdi, p.UyeSayisi));
            paketSeri.Label.TextPattern = "{VP:P0}";
            paketSeri.LegendTextPattern = "{A} ({V})";
            _chartPaket.Series.Add(paketSeri);
            _chartPaket.Legend.Visibility = DevExpress.Utils.DefaultBoolean.True;
            _chartPaket.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Center;
            _chartPaket.Legend.AlignmentVertical = LegendAlignmentVertical.BottomOutside;
            _chartPaket.Legend.Direction = LegendDirection.LeftToRight;
            _chartPaket.Legend.MaxHorizontalPercentage = 100;

            // DevExpress ChartControl: Son 7 günlük turnike giriş yoğunluğunu sütun grafikle çizdiğimiz yer.
            _chartYogunluk.Series.Clear();
            var gunSeri = new Series("Giriş", ViewType.Bar);
            foreach (var d in ozet.Son7GunGirisler)
                gunSeri.Points.Add(new SeriesPoint(d.GunEtiketi, d.GirisSayisi));
            gunSeri.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
            ((BarSeriesView)gunSeri.View).Color = UiHelper.AccentEmerald;
            _chartYogunluk.Series.Add(gunSeri);
            _chartYogunluk.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;

            // DevExpress GaugeControl: Anlık salon doluluk ibresini güncellediğimiz kısım.
            _gaugeScale.Value = (float)ozet.SalonDolulukOrani;
            _lblGaugeDeger.Text = $"%{ozet.SalonDolulukOrani:N1} ({ozet.SuAnSalondaSayisi}/50 kişi)";

            // Süresi yaklaşan üyelikleri alt sağdaki tabloya doldurduğumuz kısım.
            _gridYaklasan.DataSource = ozet.YaklasanUyelikler.Select(y => new
            {
                Kod = y.UyeKodu,
                Uye = y.UyeAdSoyad,
                Paket = y.PaketAdi,
                Bitis = y.BitisTarihi.ToString("dd.MM.yyyy"),
                KalanGun = y.KalanGun
            }).ToList();
        }
    }
}
