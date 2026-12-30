using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraPdfViewer;
using DevExpress.XtraReports.UI;
using FitPulse.DataAccess.Context;
using FitPulse.UI.Infrastructure;
using FitPulse.UI.Reports;

namespace FitPulse.UI.Modules
{
    // DevExpress XtraReports ile resmi PDF raporları üretip gömülü PDF görüntüleyicide sunduğumuz ekran.
    public class RaporlarModule : BaseModuleControl
    {
        public override string ModulBasligi => "Raporlar & Resmi PDF Çıktıları";

        private LookUpEdit _cmbUye;
        private LookUpEdit _cmbOdeme;
        private PdfViewer _pdfViewer;
        private string _sonPdfYolu;

        public RaporlarModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Üye/makbuz seçim kutularını, 4 rapor butonunu ve PDF önizleme alanını kurduğumuz bölüm.
        private void ArayuzOlustur()
        {
            var ustKart = new PanelControl { Dock = DockStyle.Top, Height = 104, Padding = new Padding(10) };

            // Raporu alınacak üye ve ödeme makbuzunu seçtiğimiz üst satır.
            var satir1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40 };
            _cmbUye = new LookUpEdit { Width = 230, Height = 28 };
            _cmbUye.Properties.DisplayMember = "Ad"; _cmbUye.Properties.ValueMember = "Id";

            _cmbOdeme = new LookUpEdit { Width = 250, Height = 28 };
            _cmbOdeme.Properties.DisplayMember = "Ad"; _cmbOdeme.Properties.ValueMember = "Id";

            satir1.Controls.AddRange(new Control[]
            {
                new LabelControl { Text = "Üye Seçimi:", Padding = new Padding(0, 7, 4, 0) }, _cmbUye,
                new LabelControl { Text = "   Makbuz Seçimi:", Padding = new Padding(8, 7, 4, 0) }, _cmbOdeme
            });

            // Finansal rapor, sözleşme, makbuz ve AI karne PDF butonlarını dizdiğimiz satır.
            var satir2 = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42 };
            var btnFinans = UiHelper.StilButon("1. Aylık Finansal PDF", UiHelper.AccentBlue, 165);
            btnFinans.Click += (s, e) => AylikFinansPdfGoster();

            var btnProfil = UiHelper.StilButon("2. Üye Sözleşme PDF", UiHelper.AccentEmerald, 165);
            btnProfil.Click += (s, e) => { if (_cmbUye.EditValue is int id) UyeProfilPdfGoster(id); };

            var btnMakbuz = UiHelper.StilButon("3. Ödeme Makbuzu PDF", UiHelper.AccentPurple, 165);
            btnMakbuz.Click += (s, e) => { if (_cmbOdeme.EditValue is int id) OdemeMakbuzuPdfGoster(id); };

            var btnGelisim = UiHelper.StilButon("4. Gelişim & AI Karne PDF", UiHelper.AccentAmber, 180);
            btnGelisim.Click += (s, e) => { if (_cmbUye.EditValue is int id) GelisimVeAiPdfGoster(id); };

            var btnFarkliKaydet = UiHelper.StilButon("PDF Farklı Kaydet...", null, 150);
            btnFarkliKaydet.Click += (s, e) => PdfFarkliKaydet();

            satir2.Controls.AddRange(new Control[] { btnFinans, btnProfil, btnMakbuz, btnGelisim, btnFarkliKaydet });

            ustKart.Controls.Add(satir2);
            ustKart.Controls.Add(satir1);

            // DevExpress PdfViewer: Üretilen PDF belgelerini uygulama içinde canlı önizlediğimiz bileşen.
            _pdfViewer = new PdfViewer { Dock = DockStyle.Fill, DetachStreamAfterLoadComplete = true };

            Controls.Add(_pdfViewer);
            Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            Controls.Add(ustKart);
        }

        // Verilen DevExpress XtraReport raporunu PDF'e çevirip önizleme ekranında açtığımız ortak metot.
        private void RaporuPdfOlarakGoster(XtraReport rapor, string dosyaOnEki)
        {
            try
            {
                _pdfViewer.CloseDocument();
                var hedef = Path.Combine(AppPaths.ReportsDirectory, $"{dosyaOnEki}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
                rapor.ExportToPdf(hedef);
                _sonPdfYolu = hedef;
                _pdfViewer.LoadDocument(hedef);
            }
            catch (Exception ex)
            {
                UiHelper.Hata("PDF raporu oluşturulurken hata oluştu:\n" + ex.Message);
            }
        }

        // Salonun aylık gelir ve ödeme özetini içeren finansal PDF raporunu oluşturduğumuz yer.
        public void AylikFinansPdfGoster()
        {
            var ozet = AppContextServices.Dashboard.OzetGetir();
            var odemeler = AppContextServices.Odemeler.TumOdemeleriGetir();
            RaporuPdfOlarakGoster(new AylikFinansRaporu(ozet, odemeler), "FitPulse_AylikFinans");
        }

        // Seçili üyenin kayıt ve sözleşme belgesini PDF olarak hazırladığımız metot.
        public void UyeProfilPdfGoster(int uyeId)
        {
            var uye = AppContextServices.Uyeler.DetayliGetir(uyeId);
            if (uye == null) { UiHelper.Uyari("Üye bulunamadı."); return; }
            RaporuPdfOlarakGoster(new UyeProfilRaporu(uye), $"FitPulse_UyeSozlesme_{uye.UyeKodu}");
        }

        // Seçili tahsilatın resmi ödeme makbuzunu PDF olarak ürettiğimiz metot.
        public void OdemeMakbuzuPdfGoster(int odemeId)
        {
            var odeme = AppContextServices.Odemeler.IdIleDetayliGetir(odemeId);
            if (odeme == null) { UiHelper.Uyari("Ödeme kaydı bulunamadı."); return; }
            RaporuPdfOlarakGoster(new OdemeMakbuzuRaporu(odeme), $"FitPulse_Makbuz_{odeme.MakbuzNo}");
        }

        // Üyenin vücut gelişimini ve ML.NET kayıp riski analizini birleştiren karne PDF'ini ürettiğimiz yer.
        public void GelisimVeAiPdfGoster(int uyeId)
        {
            var uye = AppContextServices.Uyeler.DetayliGetir(uyeId);
            if (uye == null) { UiHelper.Uyari("Üye bulunamadı."); return; }
            var churn = AppContextServices.Churn.TumUyelerIcinTahminYap().FirstOrDefault(c => c.UyeId == uyeId);
            RaporuPdfOlarakGoster(new GelisimVeAiRaporu(uye, churn), $"FitPulse_GelisimAiKarne_{uye.UyeKodu}");
        }

        // Önizlenen son PDF raporunu kullanıcının seçtiği klasöre kopyaladığımız metot.
        private void PdfFarkliKaydet()
        {
            if (string.IsNullOrWhiteSpace(_sonPdfYolu) || !File.Exists(_sonPdfYolu))
            {
                UiHelper.Uyari("Önce yukarıdan bir PDF raporu oluşturun.");
                return;
            }
            using (var sfd = new SaveFileDialog { Filter = "PDF Belgesi (*.pdf)|*.pdf", FileName = Path.GetFileName(_sonPdfYolu) })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    File.Copy(_sonPdfYolu, sfd.FileName, true);
                    UiHelper.Bilgi("PDF dosyası başarıyla kaydedildi:\n" + sfd.FileName);
                }
            }
        }

        // Rapor alınabilecek üye ve ödeme listelerini seçim kutularına yüklediğimiz kısım.
        public override void VerileriYenile()
        {
            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir()
                .Select(u => new { u.Id, Ad = $"{u.UyeKodu} - {u.AdSoyad}" }).ToList();
            _cmbUye.Properties.DataSource = uyeler;
            if (_cmbUye.EditValue == null && uyeler.Any()) _cmbUye.EditValue = uyeler.First().Id;

            var odemeler = AppContextServices.Odemeler.TumOdemeleriGetir().Take(50)
                .Select(o => new { o.Id, Ad = $"{o.MakbuzNo} - {o.Uye?.AdSoyad} ({o.Tutar:N0} ₺)" }).ToList();
            _cmbOdeme.Properties.DataSource = odemeler;
            if (_cmbOdeme.EditValue == null && odemeler.Any()) _cmbOdeme.EditValue = odemeler.First().Id;
        }
    }
}
