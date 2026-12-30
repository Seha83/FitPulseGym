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
    // DevExpress XtraReports ile resmi PDF raporları üreten ve ekran içindeki PdfViewer ile önizleyen modüldür.
    public class RaporlarModule : BaseModuleControl
    {
        // Üst başlık çubuğunda gösterilecek modül başlığını döndürür.
        public override string ModulBasligi => "Raporlar & Resmi PDF Çıktıları";

        // Üye ve makbuz seçim kutuları, PDF önizleyici ve üretilen son dosya yolunu tutar.
        private LookUpEdit _cmbUye;
        private LookUpEdit _cmbOdeme;
        private PdfViewer _pdfViewer;
        private string _sonPdfYolu;

        // Modül açıldığında yerleşimi ayarlar, rapor arayüzünü kurar ve seçim listelerini doldurur.
        public RaporlarModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Üstte rapor seçim kartını ve altta gömülü PDF önizleme bileşenini ekrana yerleştirir.
        private void ArayuzOlustur()
        {
            // Üye/makbuz seçimleri ile PDF oluşturma butonlarını taşıyacak üst kartı hazırlar.
            var ustKart = new PanelControl { Dock = DockStyle.Top, Height = 104, Padding = new Padding(10) };

            // İlk satırda raporlanacak üye ve ödeme makbuzu seçim kutularını oluşturur.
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

            // İkinci satırda dört farklı resmi PDF raporu üretme ve kaydetme butonlarını oluşturur.
            var satir2 = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42 };
            var btnFinans = UiHelper.StilButon("1. Aylık Finansal PDF", UiHelper.AccentBlue, 165);
            btnFinans.Click += (s, e) => AylikFinansPdfGoster();

            // Seçili üyenin profil ve sözleşme PDF raporunu açan butonu ekler.
            var btnProfil = UiHelper.StilButon("2. Üye Sözleşme PDF", UiHelper.AccentEmerald, 165);
            btnProfil.Click += (s, e) => { if (_cmbUye.EditValue is int id) UyeProfilPdfGoster(id); };

            // Seçili ödeme için resmi tahsilat makbuzu PDF'ini üreten butonu ekler.
            var btnMakbuz = UiHelper.StilButon("3. Ödeme Makbuzu PDF", UiHelper.AccentPurple, 165);
            btnMakbuz.Click += (s, e) => { if (_cmbOdeme.EditValue is int id) OdemeMakbuzuPdfGoster(id); };

            // Seçili üyenin vücut gelişimi ve yapay zeka karnesini PDF olarak üreten butonu ekler.
            var btnGelisim = UiHelper.StilButon("4. Gelişim & AI Karne PDF", UiHelper.AccentAmber, 180);
            btnGelisim.Click += (s, e) => { if (_cmbUye.EditValue is int id) GelisimVeAiPdfGoster(id); };

            // Önizlenen son PDF dosyasını kullanıcının istediği klasöre kopyalayan butonu ekler.
            var btnFarkliKaydet = UiHelper.StilButon("PDF Farklı Kaydet...", null, 150);
            btnFarkliKaydet.Click += (s, e) => PdfFarkliKaydet();

            satir2.Controls.AddRange(new Control[] { btnFinans, btnProfil, btnMakbuz, btnGelisim, btnFarkliKaydet });

            ustKart.Controls.Add(satir2);
            ustKart.Controls.Add(satir1);

            // Oluşturulan PDF belgelerini doğrudan uygulama içinde gösteren önizleyiciyi kurar.
            _pdfViewer = new PdfViewer { Dock = DockStyle.Fill, DetachStreamAfterLoadComplete = true };

            // PDF önizleyiciyi, ara boşluğu ve üst kontrol kartını modül ekranına ekler.
            Controls.Add(_pdfViewer);
            Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            Controls.Add(ustKart);
        }

        // Verilen DevExpress raporunu PDF dosyasına dışa aktarır ve ekrandaki önizleyiciye yükler.
        private void RaporuPdfOlarakGoster(XtraReport rapor, string dosyaOnEki)
        {
            // Önceki açık belgeyi kapatıp raporu zaman damgalı PDF dosyası olarak kaydeder ve açar.
            try
            {
                _pdfViewer.CloseDocument();
                var hedef = Path.Combine(AppPaths.ReportsDirectory, $"{dosyaOnEki}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
                rapor.ExportToPdf(hedef);
                _sonPdfYolu = hedef;
                _pdfViewer.LoadDocument(hedef);
            }
            // PDF üretimi veya açılışı sırasında bir sorun olursa kullanıcıya hata mesajı gösterir.
            catch (Exception ex)
            {
                UiHelper.Hata("PDF raporu oluşturulurken hata oluştu:\n" + ex.Message);
            }
        }

        // Dashboard özetini ve tüm ödemeleri kullanarak aylık finansal PDF raporunu oluşturur.
        public void AylikFinansPdfGoster()
        {
            var ozet = AppContextServices.Dashboard.OzetGetir();
            var odemeler = AppContextServices.Odemeler.TumOdemeleriGetir();
            RaporuPdfOlarakGoster(new AylikFinansRaporu(ozet, odemeler), "FitPulse_AylikFinans");
        }

        // Verilen üye kimliği için detaylı profil ve üyelik sözleşmesi PDF raporunu gösterir.
        public void UyeProfilPdfGoster(int uyeId)
        {
            // Üye bilgilerini veritabanından çeker, bulunamazsa kullanıcıyı uyarır.
            var uye = AppContextServices.Uyeler.DetayliGetir(uyeId);
            if (uye == null) { UiHelper.Uyari("Üye bulunamadı."); return; }
            RaporuPdfOlarakGoster(new UyeProfilRaporu(uye), $"FitPulse_UyeSozlesme_{uye.UyeKodu}");
        }

        // Verilen ödeme kimliği için resmi tahsilat makbuzu PDF belgesini gösterir.
        public void OdemeMakbuzuPdfGoster(int odemeId)
        {
            // Ödeme kaydını ilişkili bilgileriyle birlikte çeker, yoksa uyarı verir.
            var odeme = AppContextServices.Odemeler.IdIleDetayliGetir(odemeId);
            if (odeme == null) { UiHelper.Uyari("Ödeme kaydı bulunamadı."); return; }
            RaporuPdfOlarakGoster(new OdemeMakbuzuRaporu(odeme), $"FitPulse_Makbuz_{odeme.MakbuzNo}");
        }

        // Verilen üyenin ölçüm geçmişini ve ML.NET kayıp riski tahminini içeren gelişim karnesi PDF'ini gösterir.
        public void GelisimVeAiPdfGoster(int uyeId)
        {
            // Üyeyi veritabanından bulur, bulunamazsa işlemi sonlandırır.
            var uye = AppContextServices.Uyeler.DetayliGetir(uyeId);
            if (uye == null) { UiHelper.Uyari("Üye bulunamadı."); return; }
            // Üyeye ait ML.NET churn tahminini alıp gelişim ve yapay zeka raporunu oluşturur.
            var churn = AppContextServices.Churn.TumUyelerIcinTahminYap().FirstOrDefault(c => c.UyeId == uyeId);
            RaporuPdfOlarakGoster(new GelisimVeAiRaporu(uye, churn), $"FitPulse_GelisimAiKarne_{uye.UyeKodu}");
        }

        // Ekranda üretilen son PDF belgesini kullanıcının seçtiği farklı bir konuma kopyalar.
        private void PdfFarkliKaydet()
        {
            // Henüz bir PDF raporu üretilmemişse kullanıcıyı bilgilendirip çıkar.
            if (string.IsNullOrWhiteSpace(_sonPdfYolu) || !File.Exists(_sonPdfYolu))
            {
                UiHelper.Uyari("Önce yukarıdan bir PDF raporu oluşturun.");
                return;
            }
            // Kullanıcıya hedef dosya adı seçtirmek için kaydetme penceresi açar.
            using (var sfd = new SaveFileDialog { Filter = "PDF Belgesi (*.pdf)|*.pdf", FileName = Path.GetFileName(_sonPdfYolu) })
            {
                // Kullanıcı konumu onayladığında PDF dosyasını seçilen yola kopyalar.
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    File.Copy(_sonPdfYolu, sfd.FileName, true);
                    UiHelper.Bilgi("PDF dosyası başarıyla kaydedildi:\n" + sfd.FileName);
                }
            }
        }

        // Üstteki üye ve son elli ödeme makbuzu seçim listelerini güncel verilerle doldurur.
        public override void VerileriYenile()
        {
            // Tüm üyeleri kod ve ad-soyad biçiminde üst üye seçim kutusuna bağlar.
            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir()
                .Select(u => new { u.Id, Ad = $"{u.UyeKodu} - {u.AdSoyad}" }).ToList();
            _cmbUye.Properties.DataSource = uyeler;
            if (_cmbUye.EditValue == null && uyeler.Any()) _cmbUye.EditValue = uyeler.First().Id;

            // En güncel elli ödeme kaydını makbuz seçim kutusuna doldurur.
            var odemeler = AppContextServices.Odemeler.TumOdemeleriGetir().Take(50)
                .Select(o => new { o.Id, Ad = $"{o.MakbuzNo} - {o.Uye?.AdSoyad} ({o.Tutar:N0} ₺)" }).ToList();
            _cmbOdeme.Properties.DataSource = odemeler;
            if (_cmbOdeme.EditValue == null && odemeler.Any()) _cmbOdeme.EditValue = odemeler.First().Id;
        }
    }
}
