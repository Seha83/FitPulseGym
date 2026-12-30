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
    // Yapay Zeka Merkezi: ML.NET kayıp riski tahmini, AI kişisel antrenör ve doğal dil yönetici asistanı ekranı.
    public class YapayZekaModule : BaseModuleControl
    {
        public override string ModulBasligi => "Yapay Zeka Merkezi (ML.NET + Gemini/OpenAI)";

        public event Action<int> UyeAiRaporIstendi;

        private GridControl _gridChurn;
        private GridView _viewChurn;
        private LabelControl _lblModelMetrik;

        private LookUpEdit _cmbCoachUye;
        private ComboBoxEdit _cmbProgramTipi;
        private TextEdit _txtEkNot;
        private MemoEdit _txtProgramCikti;
        private LabelControl _lblCoachDurum;
        private SimpleButton _btnProgramUret;

        private TextEdit _txtSoru;
        private MemoEdit _txtSohbetGecmisi;
        private SimpleButton _btnSor;

        public YapayZekaModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // DevExpress XtraTabControl ile üç yapay zeka modülünü ayrı sekmelerde birleştirdiğimiz yer.
        private void ArayuzOlustur()
        {
            var tabs = new XtraTabControl { Dock = DockStyle.Fill };

            tabs.TabPages.Add(ChurnSekmesiOlustur());
            tabs.TabPages.Add(AiKocSekmesiOlustur());
            tabs.TabPages.Add(YoneticiAsistanSekmesiOlustur());

            Controls.Add(tabs);
        }

        // Yapay Zeka (ML.NET) & DevExpress GridControl: Üyelerin salonu bırakma riskini renkli tabloda listelediğimiz sekme.
        private XtraTabPage ChurnSekmesiOlustur()
        {
            var page = new XtraTabPage { Text = "ML.NET Kayıp Riski (Churn) Tahmini" };

            var ustKart = new PanelControl { Dock = DockStyle.Top, Height = 72, Padding = new Padding(10) };
            var btnEgit = UiHelper.StilButon("ML.NET Modelini Yeniden Eğit", UiHelper.AccentPurple, 210);
            btnEgit.Dock = DockStyle.Right;
            btnEgit.Click += (s, e) =>
            {
                Cursor = Cursors.WaitCursor;
                try
                {
                    var m = AppContextServices.Churn.ModeliEgitVeKaydet();
                    ChurnVerileriniYukle(m);
                    UiHelper.Bilgi($"ML.NET FastTree modeli başarıyla yeniden eğitildi!\nDoğruluk: %{m.Dogruluk:N2} | AUC: %{m.Auc:N2} | F1: %{m.F1Skoru:N2}");
                }
                finally { Cursor = Cursors.Default; }
            };

            var btnPdf = UiHelper.StilButon("Risk Listesi PDF", UiHelper.AccentBlue, 130);
            btnPdf.Dock = DockStyle.Right;
            btnPdf.Click += (s, e) => UiHelper.GridPdfDisaAktar(_gridChurn, "FitPulse_MLNet_ChurnAnalizi");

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

            _gridChurn = new GridControl { Dock = DockStyle.Fill };
            _viewChurn = new GridView(_gridChurn);
            _gridChurn.MainView = _viewChurn;
            UiHelper.GridViewStilUygula(_viewChurn, true, true);
            _viewChurn.RowStyle += (s, e) =>
            {
                if (e.RowHandle < 0) return;
                var risk = _viewChurn.GetRowCellValue(e.RowHandle, nameof(UyeChurnTahminDto.RiskSeviyesiMetin))?.ToString();
                if (risk == "Kritik Risk") { e.Appearance.BackColor = Color.FromArgb(255, 228, 230); e.Appearance.ForeColor = Color.FromArgb(159, 18, 57); }
                else if (risk == "Yüksek Risk") { e.Appearance.BackColor = Color.FromArgb(254, 243, 199); e.Appearance.ForeColor = Color.FromArgb(146, 64, 14); }
                else if (risk == "Düşük Risk") { e.Appearance.ForeColor = Color.FromArgb(6, 95, 70); }
            };

            page.Controls.Add(_gridChurn);
            page.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            page.Controls.Add(ustKart);
            return page;
        }

        // Gemini/OpenAI veya yerel motorla üyeye özel antrenman ve beslenme programı ürettiğimiz sekme.
        private XtraTabPage AiKocSekmesiOlustur()
        {
            var page = new XtraTabPage { Text = "AI Kişisel Antrenör ve Program Üretici" };

            var ustPanel = new PanelControl { Dock = DockStyle.Top, Height = 104, Padding = new Padding(12) };
            var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2 };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));

            _cmbCoachUye = new LookUpEdit { Dock = DockStyle.Fill };
            _cmbCoachUye.Properties.DisplayMember = "Ad";
            _cmbCoachUye.Properties.ValueMember = "Id";

            _cmbProgramTipi = new ComboBoxEdit { Dock = DockStyle.Fill };
            _cmbProgramTipi.Properties.Items.AddRange(new object[]
            {
                AiProgramTipi.KombineProgram,
                AiProgramTipi.AntrenmanProgrami,
                AiProgramTipi.BeslenmePlani
            });
            _cmbProgramTipi.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            _cmbProgramTipi.SelectedIndex = 0;

            _txtEkNot = new TextEdit { Dock = DockStyle.Fill };
            _txtEkNot.Properties.NullValuePrompt = "Opsiyonel ek not (ör. haftada 4 gün, diz dostu egzersizler)...";

            var flowBtn = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            _btnProgramUret = UiHelper.StilButon("✨ AI Program Üret", UiHelper.AccentEmerald, 155);
            _btnProgramUret.Click += async (s, e) => await ProgramUretAsync();

            var btnRapor = UiHelper.StilButon("PDF Karne Al", UiHelper.AccentBlue, 125);
            btnRapor.Click += (s, e) =>
            {
                if (_cmbCoachUye.EditValue is int uid) UyeAiRaporIstendi?.Invoke(uid);
            };
            flowBtn.Controls.Add(_btnProgramUret);
            flowBtn.Controls.Add(btnRapor);

            tbl.Controls.Add(new LabelControl { Text = "Üye Seçin:" }, 0, 0); tbl.Controls.Add(_cmbCoachUye, 1, 0);
            tbl.Controls.Add(new LabelControl { Text = "Program Tipi:" }, 2, 0); tbl.Controls.Add(_cmbProgramTipi, 3, 0);
            tbl.Controls.Add(new LabelControl { Text = "Ek Not:" }, 0, 1); tbl.Controls.Add(_txtEkNot, 1, 1);
            tbl.Controls.Add(flowBtn, 2, 1); tbl.SetColumnSpan(flowBtn, 2);

            ustPanel.Controls.Add(tbl);

            _lblCoachDurum = new LabelControl
            {
                Dock = DockStyle.Top,
                Padding = new Padding(8, 6, 8, 6),
                Text = "Bir üye seçip 'AI Program Üret' butonuna tıklayın (üye yaşı, BKİ, yağ oranı ve sağlık notu otomatik aktarılır)."
            };
            _lblCoachDurum.Appearance.ForeColor = UiHelper.AccentBlue;
            _lblCoachDurum.Appearance.Font = new Font("Segoe UI Semibold", 9f);

            _txtProgramCikti = new MemoEdit { Dock = DockStyle.Fill };
            _txtProgramCikti.Properties.ReadOnly = true;
            _txtProgramCikti.Properties.Appearance.Font = new Font("Consolas", 10f);

            page.Controls.Add(_txtProgramCikti);
            page.Controls.Add(_lblCoachDurum);
            page.Controls.Add(ustPanel);
            return page;
        }

        // Yöneticinin salon verileri hakkında Türkçe doğal dille soru sorabildiği sohbet asistanı sekmesi.
        private XtraTabPage YoneticiAsistanSekmesiOlustur()
        {
            var page = new XtraTabPage { Text = "AI Yönetici Sohbet Asistanı (Doğal Dil)" };

            var hizliBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44 };
            string[] ornekSorular =
            {
                "Bu ayki gelir ve aktif üye performansını özetle",
                "Kayıp riski yüksek üyeler için elde tutma kampanyası öner",
                "En popüler paketlere göre fiyatlandırma tavsiyesi ver"
            };
            foreach (var soru in ornekSorular)
            {
                var chip = UiHelper.StilButon(soru.Length > 34 ? soru.Substring(0, 34) + "..." : soru, null, 240);
                var yakalanan = soru;
                chip.Click += async (s, e) => { _txtSoru.Text = yakalanan; await YoneticiSorAsync(); };
                hizliBar.Controls.Add(chip);
            }

            _txtSohbetGecmisi = new MemoEdit { Dock = DockStyle.Fill };
            _txtSohbetGecmisi.Properties.ReadOnly = true;
            _txtSohbetGecmisi.Properties.Appearance.Font = new Font("Segoe UI", 10f);
            _txtSohbetGecmisi.Text = "FitPulse AI Yönetici Asistanı hazır.\r\nSalon verileri hakkında Türkçe soru sorabilirsiniz (ör. gelir, yenileme stratejisi, churn analizi).\r\n";

            var altBar = new Panel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(0, 8, 0, 0) };
            _btnSor = UiHelper.StilButon("Sor & Analiz Et", UiHelper.AccentBlue, 145);
            _btnSor.Dock = DockStyle.Right;
            _btnSor.Click += async (s, e) => await YoneticiSorAsync();

            _txtSoru = new TextEdit { Dock = DockStyle.Fill };
            _txtSoru.Properties.NullValuePrompt = "Yönetici sorunuzu doğal dilde yazın ve Enter'a basın...";
            _txtSoru.Properties.Appearance.Font = new Font("Segoe UI", 10f);
            _txtSoru.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await YoneticiSorAsync(); } };

            altBar.Controls.Add(_txtSoru);
            altBar.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            altBar.Controls.Add(_btnSor);

            page.Controls.Add(_txtSohbetGecmisi);
            page.Controls.Add(hizliBar);
            page.Controls.Add(altBar);
            return page;
        }

        // Seçili üyenin ölçüm ve hedeflerini yapay zekaya gönderip kişisel program metnini ürettiğimiz kısım.
        private async Task ProgramUretAsync()
        {
            if (!(_cmbCoachUye.EditValue is int uyeId)) { UiHelper.Uyari("Lütfen bir üye seçin."); return; }
            var tip = _cmbProgramTipi.SelectedItem is AiProgramTipi pt ? pt : AiProgramTipi.KombineProgram;

            _btnProgramUret.Enabled = false;
            _lblCoachDurum.Text = "Yapay zeka kişiselleştirilmiş program üretiyor, lütfen bekleyin...";
            try
            {
                var yanit = await AppContextServices.AiCoach.KisiselProgramUretAsync(uyeId, tip, _txtEkNot.Text);
                _lblCoachDurum.Text = $"[{yanit.SaglayiciAdi}] {yanit.BilgiNotu}";
                _txtProgramCikti.Text = yanit.Icerik;
            }
            catch (Exception ex)
            {
                UiHelper.Hata("AI program üretilirken hata oluştu: " + ex.Message);
            }
            finally
            {
                _btnProgramUret.Enabled = true;
            }
        }

        // Yöneticinin yazdığı soruyu yapay zeka asistanına iletip yanıtı sohbet penceresine eklediğimiz blok.
        private async Task YoneticiSorAsync()
        {
            var soru = _txtSoru.Text.Trim();
            if (string.IsNullOrWhiteSpace(soru)) return;

            _btnSor.Enabled = false;
            _txtSohbetGecmisi.Text += $"\r\n👤 YÖNETİCİ ({DateTime.Now:HH:mm}): {soru}\r\n";
            _txtSoru.Text = string.Empty;

            try
            {
                var yanit = await AppContextServices.AiCoach.YoneticiSorusuSorAsync(soru);
                _txtSohbetGecmisi.Text += $"🤖 {yanit.SaglayiciAdi}:\r\n{yanit.Icerik}\r\n[{yanit.BilgiNotu}]\r\n" + new string('-', 70) + "\r\n";
                _txtSohbetGecmisi.SelectionStart = _txtSohbetGecmisi.Text.Length;
                _txtSohbetGecmisi.ScrollToCaret();
            }
            catch (Exception ex)
            {
                _txtSohbetGecmisi.Text += $"⚠ Hata: {ex.Message}\r\n";
            }
            finally
            {
                _btnSor.Enabled = true;
            }
        }

        // Yapay Zeka (ML.NET): Model doğruluk metriklerini ve tüm üyelerin kayıp riski tahminlerini ekrana bastığımız yer.
        private void ChurnVerileriniYukle(ChurnModelMetrikDto metrik)
        {
            var tahminler = AppContextServices.Churn.TumUyelerIcinTahminYap();
            _lblModelMetrik.Text =
                $"Algoritma: {metrik.AlgoritmaAdi} | Eğitim Örneği: {metrik.EgitimOrnekSayisi}\n" +
                $"Doğruluk (Accuracy): %{metrik.Dogruluk:N2}  •  AUC: %{metrik.Auc:N2}  •  F1 Skoru: %{metrik.F1Skoru:N2}  •  Son Eğitim: {metrik.SonEgitimZamani:dd.MM.yyyy HH:mm}";

            _gridChurn.DataSource = tahminler;
            if (_viewChurn.Columns[nameof(UyeChurnTahminDto.UyeId)] != null)
                _viewChurn.Columns[nameof(UyeChurnTahminDto.UyeId)].Visible = false;
            if (_viewChurn.Columns[nameof(UyeChurnTahminDto.RiskSeviyesi)] != null)
                _viewChurn.Columns[nameof(UyeChurnTahminDto.RiskSeviyesi)].Visible = false;
        }

        // Son ML.NET model sonuçlarını ve AI Koç üye seçim listesini güncellediğimiz kısım.
        public override void VerileriYenile()
        {
            var metrik = AppContextServices.Churn.SonMetrikleriGetir();
            ChurnVerileriniYukle(metrik);

            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir(true)
                .Select(u => new { u.Id, Ad = $"{u.UyeKodu} - {u.AdSoyad} ({u.Hedef})" }).ToList();
            _cmbCoachUye.Properties.DataSource = uyeler;
            if (_cmbCoachUye.EditValue == null && uyeler.Any())
                _cmbCoachUye.EditValue = uyeler.First().Id;
        }
    }
}
