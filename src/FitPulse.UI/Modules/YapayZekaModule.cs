using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using FitPulse.Entities.DTOs;
using FitPulse.Entities.Enums;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI.Modules
{
    // ML.NET kayıp riski tahmini, AI kişisel antrenör program üretici ve doğal dil yönetici asistanını sunan modüldür.
    public class YapayZekaModule : BaseModuleControl
    {
        // Üst başlık çubuğunda gösterilecek modül başlığını döndürür.
        public override string ModulBasligi => "Yapay Zeka Merkezi (ML.NET + Gemini/OpenAI)";

        // Seçili üyenin gelişim ve yapay zeka PDF karnesini açmak için ana forma bildirilen olaydır.
        public event Action<int> UyeAiRaporIstendi;

        // ML.NET üye kayıp riski (churn) sekmesindeki tablo ve model metrik etiketini tutar.
        private GridControl _gridChurn;
        private GridView _viewChurn;
        private LabelControl _lblModelMetrik;

        // Yapay zeka kişisel antrenör program üretici sekmesindeki giriş ve çıktı bileşenlerini tutar.
        private LookUpEdit _cmbCoachUye;
        private ComboBoxEdit _cmbProgramTipi;
        private TextEdit _txtEkNot;
        private MemoEdit _txtProgramCikti;
        private LabelControl _lblCoachDurum;
        private SimpleButton _btnProgramUret;

        // Doğal dil yönetici sohbet asistanı sekmesindeki soru, geçmiş ve gönder butonlarını tutar.
        private TextEdit _txtSoru;
        private MemoEdit _txtSohbetGecmisi;
        private SimpleButton _btnSor;

        // Modül açıldığında yerleşimi ayarlar, üç yapay zeka sekmesini kurar ve başlangıç verilerini yükler.
        public YapayZekaModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Üç yapay zeka aracını ayrı sekmeler halinde modül ekranına yerleştirir.
        private void ArayuzOlustur()
        {
            // Churn tahmini, AI koç ve yönetici asistanı sekmelerini tek sekme kontrolünde birleştirir.
            var tabs = new XtraTabControl { Dock = DockStyle.Fill };

            tabs.TabPages.Add(ChurnSekmesiOlustur());
            tabs.TabPages.Add(AiKocSekmesiOlustur());
            tabs.TabPages.Add(YoneticiAsistanSekmesiOlustur());

            Controls.Add(tabs);
        }

        // Çevrimdışı ML.NET FastTree kayıp riski tahmin tablosunu ve model eğitim kartını oluşturur.
        private XtraTabPage ChurnSekmesiOlustur()
        {
            // ML.NET kayıp riski sekmesini ve üst bilgi kartını hazırlar.
            var page = new XtraTabPage { Text = "ML.NET Kayıp Riski (Churn) Tahmini" };

            var ustKart = new PanelControl { Dock = DockStyle.Top, Height = 72, Padding = new Padding(10) };
            // ML.NET modelini güncel verilerle baştan eğitip doğruluk metriklerini yenileyen butonu oluşturur.
            var btnEgit = UiHelper.StilButon("ML.NET Modelini Yeniden Eğit", UiHelper.AccentPurple, 210);
            btnEgit.Dock = DockStyle.Right;
            btnEgit.Click += (s, e) =>
            {
                // Eğitim boyunca bekleme imleci gösterir ve işlem bitince normal imlece döner.
                Cursor = Cursors.WaitCursor;
                try
                {
                    var m = AppContextServices.Churn.ModeliEgitVeKaydet();
                    ChurnVerileriniYukle(m);
                    UiHelper.Bilgi($"ML.NET FastTree modeli başarıyla yeniden eğitildi!\nDoğruluk: %{m.Dogruluk:N2} | AUC: %{m.Auc:N2} | F1: %{m.F1Skoru:N2}");
                }
                finally { Cursor = Cursors.Default; }
            };

            // Kayıp riski tahmin tablosunu PDF olarak dışa aktaran butonu oluşturur.
            var btnPdf = UiHelper.StilButon("Risk Listesi PDF", UiHelper.AccentBlue, 130);
            btnPdf.Dock = DockStyle.Right;
            btnPdf.Click += (s, e) => UiHelper.GridPdfDisaAktar(_gridChurn, "FitPulse_MLNet_ChurnAnalizi");

            // Modelin doğruluk, AUC ve F1 performans metriklerini gösterecek etiketi oluşturur.
            _lblModelMetrik = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Text = "Model yükleniyor..."
            };
            _lblModelMetrik.Appearance.Font = new Font("Segoe UI Semibold", 9.5f);

            ustKart.Controls.Add(_lblModelMetrik);
            ustKart.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            ustKart.Controls.Add(btnPdf);
            ustKart.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            ustKart.Controls.Add(btnEgit);

            // Üyelerin kayıp riski skorlarını listeleyen ve risk düzeyine göre renklendiren tabloyu kurar.
            _gridChurn = new GridControl { Dock = DockStyle.Fill };
            _viewChurn = new GridView(_gridChurn);
            _gridChurn.MainView = _viewChurn;
            UiHelper.GridViewStilUygula(_viewChurn, true, true);
            _viewChurn.RowStyle += (s, e) =>
            {
                // Geçerli veri satırı değilse renklendirme yapmadan çıkar.
                if (e.RowHandle < 0) return;
                // Kritik riski kırmızı, yüksek riski sarı, düşük riski yeşil tonda vurgular.
                var risk = _viewChurn.GetRowCellValue(e.RowHandle, nameof(UyeChurnTahminDto.RiskSeviyesiMetin))?.ToString();
                if (risk == "Kritik Risk") { e.Appearance.BackColor = Color.FromArgb(255, 228, 230); e.Appearance.ForeColor = Color.FromArgb(159, 18, 57); }
                else if (risk == "Yüksek Risk") { e.Appearance.BackColor = Color.FromArgb(254, 243, 199); e.Appearance.ForeColor = Color.FromArgb(146, 64, 14); }
                else if (risk == "Düşük Risk") { e.Appearance.ForeColor = Color.FromArgb(6, 95, 70); }
            };

            // Tabloyu, ara boşluğu ve üst metrik kartını sekmeye ekler.
            page.Controls.Add(_gridChurn);
            page.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            page.Controls.Add(ustKart);
            return page;
        }

        // Üyeye özel antrenman ve beslenme programı üreten yapay zeka koç sekmesini oluşturur.
        private XtraTabPage AiKocSekmesiOlustur()
        {
            // AI kişisel antrenör sekmesini ve üst kontrol panelini oluşturur.
            var page = new XtraTabPage { Text = "AI Kişisel Antrenör ve Program Üretici" };

            var ustPanel = new PanelControl { Dock = DockStyle.Top, Height = 104, Padding = new Padding(12) };
            var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2 };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));

            // Program üretilecek üyeyi seçmek için açılır listeyi oluşturur.
            _cmbCoachUye = new LookUpEdit { Dock = DockStyle.Fill };
            _cmbCoachUye.Properties.DisplayMember = "Ad";
            _cmbCoachUye.Properties.ValueMember = "Id";

            // Kombine, antrenman veya beslenme programı tipini seçmek için kutuyu doldurur.
            _cmbProgramTipi = new ComboBoxEdit { Dock = DockStyle.Fill };
            _cmbProgramTipi.Properties.Items.AddRange(new object[]
            {
                AiProgramTipi.KombineProgram,
                AiProgramTipi.AntrenmanProgrami,
                AiProgramTipi.BeslenmePlani
            });
            _cmbProgramTipi.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            _cmbProgramTipi.SelectedIndex = 0;

            // Antrenörün yapay zekaya ekleyebileceği özel kısıt veya istek notu kutusunu hazırlar.
            _txtEkNot = new TextEdit { Dock = DockStyle.Fill };
            _txtEkNot.Properties.NullValuePrompt = "Opsiyonel ek not (ör. haftada 4 gün, diz dostu egzersizler)...";

            // Program üretme ve PDF karne alma butonlarını sağa hizalı panelde oluşturur.
            var flowBtn = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            _btnProgramUret = UiHelper.StilButon("✨ AI Program Üret", UiHelper.AccentEmerald, 155);
            _btnProgramUret.Click += async (s, e) => await ProgramUretAsync();

            var btnRapor = UiHelper.StilButon("PDF Karne Al", UiHelper.AccentBlue, 125);
            btnRapor.Click += (s, e) =>
            {
                // Geçerli bir üye seçildiyse o üye için gelişim ve AI raporu olayını tetikler.
                if (_cmbCoachUye.EditValue is int uid) UyeAiRaporIstendi?.Invoke(uid);
            };
            flowBtn.Controls.Add(_btnProgramUret);
            flowBtn.Controls.Add(btnRapor);

            // Seçim kutularını, not alanını ve butonları üst panel tablosuna yerleştirir.
            tbl.Controls.Add(new LabelControl { Text = "Üye Seçin:" }, 0, 0); tbl.Controls.Add(_cmbCoachUye, 1, 0);
            tbl.Controls.Add(new LabelControl { Text = "Program Tipi:" }, 2, 0); tbl.Controls.Add(_cmbProgramTipi, 3, 0);
            tbl.Controls.Add(new LabelControl { Text = "Ek Not:" }, 0, 1); tbl.Controls.Add(_txtEkNot, 1, 1);
            tbl.Controls.Add(flowBtn, 2, 1); tbl.SetColumnSpan(flowBtn, 2);

            ustPanel.Controls.Add(tbl);

            // Yapay zeka sağlayıcı durumunu ve yönlendirici bilgiyi gösteren şerit etiketi oluşturur.
            _lblCoachDurum = new LabelControl
            {
                Dock = DockStyle.Top,
                Padding = new Padding(8, 6, 8, 6),
                Text = "Bir üye seçip 'AI Program Üret' butonuna tıklayın (üye yaşı, BKİ, yağ oranı ve sağlık notu otomatik aktarılır)."
            };
            _lblCoachDurum.Appearance.ForeColor = UiHelper.AccentBlue;
            _lblCoachDurum.Appearance.Font = new Font("Segoe UI Semibold", 9f);

            // Üretilen kişisel program metnini salt okunur olarak gösterecek geniş metin kutusunu kurar.
            _txtProgramCikti = new MemoEdit { Dock = DockStyle.Fill };
            _txtProgramCikti.Properties.ReadOnly = true;
            _txtProgramCikti.Properties.Appearance.Font = new Font("Consolas", 10f);

            page.Controls.Add(_txtProgramCikti);
            page.Controls.Add(_lblCoachDurum);
            page.Controls.Add(ustPanel);
            return page;
        }

        // Yöneticinin salon verileri hakkında Türkçe sorular sorabileceği sohbet asistanı sekmesini oluşturur.
        private XtraTabPage YoneticiAsistanSekmesiOlustur()
        {
            // Yönetici sohbet sekmesini ve tek tıkla sorulabilen hazır örnek soru çubuğunu kurar.
            var page = new XtraTabPage { Text = "AI Yönetici Sohbet Asistanı (Doğal Dil)" };

            var hizliBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44 };
            string[] ornekSorular =
            {
                "Bu ayki gelir ve aktif üye performansını özetle",
                "Kayıp riski yüksek üyeler için elde tutma kampanyası öner",
                "En popüler paketlere göre fiyatlandırma tavsiyesi ver"
            };
            // Her örnek soru için tıklandığında soruyu doğrudan asistana gönderen kısayol butonu ekler.
            foreach (var soru in ornekSorular)
            {
                var chip = UiHelper.StilButon(soru.Length > 34 ? soru.Substring(0, 34) + "..." : soru, null, 240);
                var yakalanan = soru;
                chip.Click += async (s, e) => { _txtSoru.Text = yakalanan; await YoneticiSorAsync(); };
                hizliBar.Controls.Add(chip);
            }

            // Yönetici ile yapay zeka arasındaki konuşma geçmişini gösteren salt okunur alanı oluşturur.
            _txtSohbetGecmisi = new MemoEdit { Dock = DockStyle.Fill };
            _txtSohbetGecmisi.Properties.ReadOnly = true;
            _txtSohbetGecmisi.Properties.Appearance.Font = new Font("Segoe UI", 10f);
            _txtSohbetGecmisi.Text = "FitPulse AI Yönetici Asistanı hazır.\r\nSalon verileri hakkında Türkçe soru sorabilirsiniz (ör. gelir, yenileme stratejisi, churn analizi).\r\n";

            // Altta serbest soru yazma kutusunu ve gönder butonunu içeren çubuğu oluşturur.
            var altBar = new Panel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(0, 8, 0, 0) };
            _btnSor = UiHelper.StilButon("Sor & Analiz Et", UiHelper.AccentBlue, 145);
            _btnSor.Dock = DockStyle.Right;
            _btnSor.Click += async (s, e) => await YoneticiSorAsync();

            _txtSoru = new TextEdit { Dock = DockStyle.Fill };
            _txtSoru.Properties.NullValuePrompt = "Yönetici sorunuzu doğal dilde yazın ve Enter'a basın...";
            _txtSoru.Properties.Appearance.Font = new Font("Segoe UI", 10f);
            // Enter tuşuna basıldığında soruyu doğrudan asistana gönderecek klavye olayını bağlar.
            _txtSoru.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await YoneticiSorAsync(); } };

            altBar.Controls.Add(_txtSoru);
            altBar.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            altBar.Controls.Add(_btnSor);

            page.Controls.Add(_txtSohbetGecmisi);
            page.Controls.Add(hizliBar);
            page.Controls.Add(altBar);
            return page;
        }

        // Seçili üyenin profil ve ölçüm verileriyle asenkron olarak kişiselleştirilmiş yapay zeka programı üretir.
        private async Task ProgramUretAsync()
        {
            // Üye seçilmediyse kullanıcıyı uyarıp işlemi durdurur.
            if (!(_cmbCoachUye.EditValue is int uyeId)) { UiHelper.Uyari("Lütfen bir üye seçin."); return; }
            var tip = _cmbProgramTipi.SelectedItem is AiProgramTipi pt ? pt : AiProgramTipi.KombineProgram;

            // Üretim süresince butonu kilitler ve kullanıcıya bekleme durumu gösterir.
            _btnProgramUret.Enabled = false;
            _lblCoachDurum.Text = "Yapay zeka kişiselleştirilmiş program üretiyor, lütfen bekleyin...";
            // Yapay zeka servisinden kişisel programı ister ve sonucu çıktı alanına yazar.
            try
            {
                var yanit = await AppContextServices.AiCoach.KisiselProgramUretAsync(uyeId, tip, _txtEkNot.Text);
                _lblCoachDurum.Text = $"[{yanit.SaglayiciAdi}] {yanit.BilgiNotu}";
                _txtProgramCikti.Text = yanit.Icerik;
            }
            // Servis çağrısında beklenmedik bir hata oluşursa kullanıcıya hata mesajı gösterir.
            catch (Exception ex)
            {
                UiHelper.Hata("AI program üretilirken hata oluştu: " + ex.Message);
            }
            // İşlem başarıyla veya hatayla bittiğinde program üretme butonunu yeniden etkinleştirir.
            finally
            {
                _btnProgramUret.Enabled = true;
            }
        }

        // Yöneticinin doğal dilde yazdığı soruyu yapay zeka asistanına gönderir ve yanıtı sohbet geçmişine ekler.
        private async Task YoneticiSorAsync()
        {
            // Boş soru gönderilmesini engeller.
            var soru = _txtSoru.Text.Trim();
            if (string.IsNullOrWhiteSpace(soru)) return;

            // Gönder butonunu geçici olarak kilitler, soruyu sohbet geçmişine ekler ve giriş kutusunu temizler.
            _btnSor.Enabled = false;
            _txtSohbetGecmisi.Text += $"\r\n👤 YÖNETİCİ ({DateTime.Now:HH:mm}): {soru}\r\n";
            _txtSoru.Text = string.Empty;

            // Yönetici sorusunu asenkron olarak yapay zeka servisine iletir ve gelen yanıtı en alta kaydırır.
            try
            {
                var yanit = await AppContextServices.AiCoach.YoneticiSorusuSorAsync(soru);
                _txtSohbetGecmisi.Text += $"🤖 {yanit.SaglayiciAdi}:\r\n{yanit.Icerik}\r\n[{yanit.BilgiNotu}]\r\n" + new string('-', 70) + "\r\n";
                _txtSohbetGecmisi.SelectionStart = _txtSohbetGecmisi.Text.Length;
                _txtSohbetGecmisi.ScrollToCaret();
            }
            // Yanıt alınırken hata çıkarsa hata bilgisini sohbet ekranına yazdırır.
            catch (Exception ex)
            {
                _txtSohbetGecmisi.Text += $"⚠ Hata: {ex.Message}\r\n";
            }
            // İstek tamamlandığında soru gönderme butonunu tekrar aktif eder.
            finally
            {
                _btnSor.Enabled = true;
            }
        }

        // ML.NET modelinin performans metriklerini etikete yazar ve tüm üyelerin kayıp riski tahminlerini tabloya yükler.
        private void ChurnVerileriniYukle(ChurnModelMetrikDto metrik)
        {
            // Tüm üyeler için güncel kayıp riski tahminlerini çalıştırır ve üst metrik etiketini günceller.
            var tahminler = AppContextServices.Churn.TumUyelerIcinTahminYap();
            _lblModelMetrik.Text =
                $"Algoritma: {metrik.AlgoritmaAdi} | Eğitim Örneği: {metrik.EgitimOrnekSayisi}\n" +
                $"Doğruluk (Accuracy): %{metrik.Dogruluk:N2}  •  AUC: %{metrik.Auc:N2}  •  F1 Skoru: %{metrik.F1Skoru:N2}  •  Son Eğitim: {metrik.SonEgitimZamani:dd.MM.yyyy HH:mm}";

            // Tahmin listesini tabloya bağlar ve teknik kimlik ile ham enum sütunlarını gizler.
            _gridChurn.DataSource = tahminler;
            if (_viewChurn.Columns[nameof(UyeChurnTahminDto.UyeId)] != null)
                _viewChurn.Columns[nameof(UyeChurnTahminDto.UyeId)].Visible = false;
            if (_viewChurn.Columns[nameof(UyeChurnTahminDto.RiskSeviyesi)] != null)
                _viewChurn.Columns[nameof(UyeChurnTahminDto.RiskSeviyesi)].Visible = false;
        }

        // Son ML.NET model metrikleri ile churn tablosunu ve AI koç sekmesindeki üye seçim listesini yeniler.
        public override void VerileriYenile()
        {
            // Kayıtlı ML.NET model metriklerini çekip kayıp riski tablosunu günceller.
            var metrik = AppContextServices.Churn.SonMetrikleriGetir();
            ChurnVerileriniYukle(metrik);

            // Aktif üyeleri hedef bilgileriyle birlikte AI koç üye seçim kutusuna doldurur.
            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir(true)
                .Select(u => new { u.Id, Ad = $"{u.UyeKodu} - {u.AdSoyad} ({u.Hedef})" }).ToList();
            _cmbCoachUye.Properties.DataSource = uyeler;
            if (_cmbCoachUye.EditValue == null && uyeler.Any())
                _cmbCoachUye.EditValue = uyeler.First().Id;
        }
    }
}
