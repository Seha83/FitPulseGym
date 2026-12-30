using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraScheduler;
using FitPulse.Entities.Concrete;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI.Modules
{
    // Grup derslerini ve PT oturumlarını takvim üzerinde planlayıp üye kaydı yaptığımız ekran.
    public class DersTakvimiModule : BaseModuleControl
    {
        public override string ModulBasligi => "Grup Dersleri & PT Takvimi";

        private SchedulerControl _scheduler;
        private SchedulerDataStorage _storage;
        private GridControl _gridDersler;
        private GridView _viewDersler;

        public DersTakvimiModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Üstteki takvim butonlarını, ders takvimini ve alt ders listesini oluşturduğumuz bölüm.
        private void ArayuzOlustur()
        {
            // Ders ekleme, üye kaydetme ve günlük/haftalık/aylık görünüm geçiş butonları.
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46 };

            var btnEkle = UiHelper.StilButon("+ Yeni Ders Planla", UiHelper.AccentEmerald, 145);
            btnEkle.Click += (s, e) => YeniDersDialog();

            var btnUyeKaydet = UiHelper.StilButon("Üyeyi Derse Kaydet", UiHelper.AccentBlue, 150);
            btnUyeKaydet.Click += (s, e) => UyeyiDerseKaydetDialog();

            var btnSil = UiHelper.StilButon("Seçili Dersi Sil", UiHelper.AccentRose, 125);
            btnSil.Click += (s, e) => SeciliDersSil();

            var btnGun = UiHelper.StilButon("Günlük", null, 80);
            btnGun.Click += (s, e) => _scheduler.ActiveViewType = SchedulerViewType.Day;

            var btnHafta = UiHelper.StilButon("Haftalık", null, 85);
            btnHafta.Click += (s, e) => _scheduler.ActiveViewType = SchedulerViewType.WorkWeek;

            var btnAy = UiHelper.StilButon("Aylık", null, 75);
            btnAy.Click += (s, e) => _scheduler.ActiveViewType = SchedulerViewType.Month;

            bar.Controls.AddRange(new Control[] { btnEkle, btnUyeKaydet, btnSil, btnGun, btnHafta, btnAy });

            var split = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 330 };

            // DevExpress SchedulerControl: Grup dersleri takvimini gösterdiğimiz yer.
            _storage = new SchedulerDataStorage();
            _scheduler = new SchedulerControl
            {
                Dock = DockStyle.Fill,
                DataStorage = _storage,
                Start = DateTime.Today,
                ActiveViewType = SchedulerViewType.WorkWeek
            };
            _scheduler.OptionsCustomization.AllowAppointmentEdit = UsedAppointmentType.None;
            _scheduler.OptionsCustomization.AllowAppointmentCreate = UsedAppointmentType.None;
            _scheduler.OptionsCustomization.AllowAppointmentDelete = UsedAppointmentType.None;
            _scheduler.DayView.TopRowTime = TimeSpan.FromHours(8);
            _scheduler.WorkWeekView.TopRowTime = TimeSpan.FromHours(8);

            split.Panel1.Controls.Add(_scheduler);

            // DevExpress GridControl: Derslerin kontenjan ve doluluk durumunu listelediğimiz alt tablo.
            _gridDersler = new GridControl { Dock = DockStyle.Fill };
            _viewDersler = new GridView(_gridDersler);
            _gridDersler.MainView = _viewDersler;
            UiHelper.GridViewStilUygula(_viewDersler, false, false);
            split.Panel2.Controls.Add(_gridDersler);

            Controls.Add(split);
            Controls.Add(bar);
        }

        // Antrenör, salon, saat ve kontenjan seçerek yeni grup dersi planladığımız pencere.
        private void YeniDersDialog()
        {
            var antrenorler = AppContextServices.Antrenorler.TumunuGetir();
            if (!antrenorler.Any()) { UiHelper.Uyari("Önce antrenör eklemelisiniz."); return; }

            using (var dlg = new XtraForm { Text = "Yeni Grup Dersi / PT Oturumu", Size = new Size(440, 340), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 7, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                var txtAd = new TextEdit { Dock = DockStyle.Fill, Text = "Akşam Spinning" };
                var txtSalon = new TextEdit { Dock = DockStyle.Fill, Text = "Stüdyo A" };
                var cmbAnt = new LookUpEdit { Dock = DockStyle.Fill };
                cmbAnt.Properties.DataSource = antrenorler.Select(a => new { a.Id, Ad = $"{a.AdSoyad} ({a.UzmanlikAlani})" }).ToList();
                cmbAnt.Properties.DisplayMember = "Ad";
                cmbAnt.Properties.ValueMember = "Id";
                cmbAnt.EditValue = antrenorler.First().Id;

                var dtTarih = new DateEdit { Dock = DockStyle.Fill, DateTime = DateTime.Today.AddDays(1) };
                var spnSaat = new SpinEdit { Dock = DockStyle.Fill, Value = 18 }; spnSaat.Properties.MinValue = 6; spnSaat.Properties.MaxValue = 22; spnSaat.Properties.IsFloatValue = false;
                var spnKontenjan = new SpinEdit { Dock = DockStyle.Fill, Value = 15 }; spnKontenjan.Properties.MinValue = 1; spnKontenjan.Properties.MaxValue = 50; spnKontenjan.Properties.IsFloatValue = false;

                var btn = UiHelper.StilButon("Dersi Planla", UiHelper.AccentEmerald, 140);
                btn.Click += (s, e) =>
                {
                    var bas = dtTarih.DateTime.Date.AddHours((int)spnSaat.Value);
                    var res = AppContextServices.Dersler.DersEkle(new GrupDersi
                    {
                        DersAdi = txtAd.Text,
                        SalonAdi = txtSalon.Text,
                        AntrenorId = (int)cmbAnt.EditValue,
                        BaslangicZamani = bas,
                        BitisZamani = bas.AddHours(1),
                        Kontenjan = (int)spnKontenjan.Value,
                        Aciklama = "Takvim üzerinden oluşturuldu."
                    });
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                tbl.Controls.Add(new LabelControl { Text = "Ders Adı:" }, 0, 0); tbl.Controls.Add(txtAd, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Salon:" }, 0, 1); tbl.Controls.Add(txtSalon, 1, 1);
                tbl.Controls.Add(new LabelControl { Text = "Antrenör:" }, 0, 2); tbl.Controls.Add(cmbAnt, 1, 2);
                tbl.Controls.Add(new LabelControl { Text = "Tarih:" }, 0, 3); tbl.Controls.Add(dtTarih, 1, 3);
                tbl.Controls.Add(new LabelControl { Text = "Başlangıç Saati:" }, 0, 4); tbl.Controls.Add(spnSaat, 1, 4);
                tbl.Controls.Add(new LabelControl { Text = "Kontenjan:" }, 0, 5); tbl.Controls.Add(spnKontenjan, 1, 5);
                tbl.Controls.Add(btn, 1, 6);
                dlg.Controls.Add(tbl);
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Seçili derse kontenjan kontrolüyle üye kaydettiğimiz pencere.
        private void UyeyiDerseKaydetDialog()
        {
            var dersIdObj = _viewDersler.GetFocusedRowCellValue("Id");
            if (!(dersIdObj is int dersId)) { UiHelper.Uyari("Lütfen alt tablodan bir ders seçin."); return; }

            var uyeler = AppContextServices.Uyeler.TumUyeleriGetir(true);
            using (var dlg = new XtraForm { Text = "Üyeyi Derse Kaydet", Size = new Size(400, 170), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                var cmbUye = new LookUpEdit { Dock = DockStyle.Fill };
                cmbUye.Properties.DataSource = uyeler.Select(u => new { u.Id, Ad = $"{u.UyeKodu} - {u.AdSoyad}" }).ToList();
                cmbUye.Properties.DisplayMember = "Ad";
                cmbUye.Properties.ValueMember = "Id";
                if (uyeler.Any()) cmbUye.EditValue = uyeler.First().Id;

                var btn = UiHelper.StilButon("Derse Kaydet", UiHelper.AccentBlue, 130);
                btn.Click += (s, e) =>
                {
                    var res = AppContextServices.Dersler.UyeyiDerseKaydet(dersId, (int)cmbUye.EditValue);
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                tbl.Controls.Add(new LabelControl { Text = "Üye:" }, 0, 0); tbl.Controls.Add(cmbUye, 1, 0);
                tbl.Controls.Add(btn, 1, 1);
                dlg.Controls.Add(tbl);
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Alt tablodan seçilen grup dersini onay alarak sildiğimiz metot.
        private void SeciliDersSil()
        {
            var dersIdObj = _viewDersler.GetFocusedRowCellValue("Id");
            if (!(dersIdObj is int dersId)) return;
            if (!UiHelper.OnaySor("Seçili grup dersi silinsin mi?")) return;
            var res = AppContextServices.Dersler.DersSil(dersId);
            if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
            else UiHelper.Hata(res.Mesaj);
        }

        // Dersleri hem DevExpress SchedulerControl randevularına hem de alt tabloya yüklediğimiz kısım.
        public override void VerileriYenile()
        {
            var dersler = AppContextServices.Dersler.TumDersleriGetir();

            _storage.Appointments.Clear();
            foreach (var d in dersler)
            {
                var apt = _storage.CreateAppointment(AppointmentType.Normal);
                apt.Start = d.BaslangicZamani;
                apt.End = d.BitisZamani;
                apt.Subject = $"{d.DersAdi} ({d.KayitliUyeSayisi}/{d.Kontenjan})";
                apt.Location = $"{d.SalonAdi} — {d.Antrenor?.AdSoyad}";
                apt.Description = d.Aciklama;
                apt.LabelKey = (d.Id % 6) + 1;
                _storage.Appointments.Add(apt);
            }

            _gridDersler.DataSource = dersler.Select(d => new
            {
                d.Id,
                d.DersAdi,
                Antrenor = d.Antrenor?.AdSoyad,
                d.SalonAdi,
                TarihSaat = $"{d.BaslangicZamani:dd.MM.yyyy HH:mm} - {d.BitisZamani:HH:mm}",
                Doluluk = $"{d.KayitliUyeSayisi} / {d.Kontenjan}",
                BosYer = d.BosKontenjan
            }).ToList();

            if (_viewDersler.Columns["Id"] != null) _viewDersler.Columns["Id"].Visible = false;
        }
    }
}
