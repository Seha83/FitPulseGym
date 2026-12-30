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
    // Antrenör ve kişisel eğitmen (PT) kadrosunu listeleyen ve yöneten ekran modülüdür.
    public class AntrenorlerModule : BaseModuleControl
    {
        // Üst başlık çubuğunda gösterilecek modül başlığını döndürür.
        public override string ModulBasligi => "Antrenör & PT Kadrosu";

        // Antrenör listesini ekranda göstermek için kullanılan tablo bileşenlerini tutar.
        private GridControl _grid;
        private GridView _view;

        // Modül açıldığında yerleşim ayarlarını yapar, arayüzü kurar ve antrenör listesini yükler.
        public AntrenorlerModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Üst işlem butonlarını ve antrenör tablosunu ekrana yerleştirir.
        private void ArayuzOlustur()
        {
            // Üst kısımda işlem butonlarını yan yana tutacak araç çubuğunu oluşturur.
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46 };

            // Yalnızca yöneticilerin görebileceği yeni antrenör ekleme butonunu oluşturur.
            var btnEkle = UiHelper.StilButon("+ Yeni Antrenör", UiHelper.AccentEmerald, 135);
            btnEkle.Visible = AppContextServices.YoneticiMi;
            btnEkle.Click += (s, e) => AntrenorEkleDialog();

            // Yalnızca yöneticilerin görebileceği seçili antrenörü silme butonunu oluşturur.
            var btnSil = UiHelper.StilButon("Seçili Antrenörü Sil", UiHelper.AccentRose, 145);
            btnSil.Visible = AppContextServices.YoneticiMi;
            btnSil.Click += (s, e) =>
            {
                // Tabloda seçili satırın kimliğini alır, geçerli değilse işlemi durdurur.
                var idObj = _view.GetFocusedRowCellValue("Id");
                if (!(idObj is int id)) return;
                // Silme işleminden önce kullanıcıdan onay ister, onaylanmazsa çıkar.
                if (!UiHelper.OnaySor("Seçili antrenör silinsin mi?")) return;
                // Seçili antrenörü veritabanından silmek için servisi çağırır.
                var res = AppContextServices.Antrenorler.Sil(id);
                // Silme başarılıysa bilgi gösterip listeyi yeniler, değilse uyarı verir.
                if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); VerileriYenile(); }
                else UiHelper.Uyari(res.Mesaj);
            };

            // Antrenör listesini elle güncellemek için yenile butonunu ekler.
            var btnYenile = UiHelper.StilButon("Yenile", null, 90);
            btnYenile.Click += (s, e) => VerileriYenile();

            // Hazırlanan butonları üst araç çubuğuna yerleştirir.
            bar.Controls.AddRange(new Control[] { btnEkle, btnSil, btnYenile });

            // Antrenör kayıtlarını listeleyecek DevExpress tablosunu kurar ve görünümünü ayarlar.
            _grid = new GridControl { Dock = DockStyle.Fill };
            _view = new GridView(_grid);
            _grid.MainView = _view;
            UiHelper.GridViewStilUygula(_view, false, true);

            // Tabloyu ve üst araç çubuğunu modül ekranına ekler.
            Controls.Add(_grid);
            Controls.Add(bar);
        }

        // Yeni antrenör bilgilerini almak ve kaydetmek için açılır pencere oluşturur.
        private void AntrenorEkleDialog()
        {
            // Sabit boyutlu yeni antrenör kayıt penceresini açar ve iş bitince bellekten temizler.
            using (var dlg = new XtraForm { Text = "Yeni Antrenör Kaydı", Size = new Size(450, 380), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false })
            {
                // Etiketleri ve giriş kutularını iki sütun halinde düzenleyen tablo yerleşimini kurar.
                var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 8, Padding = new Padding(14) };
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
                tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                // Antrenörün ad, soyad, iletişim, uzmanlık ve ücret bilgilerini alacak giriş kutularını oluşturur.
                var txtAd = new TextEdit { Dock = DockStyle.Fill };
                var txtSoyad = new TextEdit { Dock = DockStyle.Fill };
                var txtTel = new TextEdit { Dock = DockStyle.Fill };
                var txtUzmanlik = new TextEdit { Dock = DockStyle.Fill, Text = "Fitness & PT" };
                var txtSertifika = new TextEdit { Dock = DockStyle.Fill, Text = "TVGFBF-2" };
                var spnMaas = new SpinEdit { Dock = DockStyle.Fill, Value = 32000 }; spnMaas.Properties.MaxValue = 250000;
                var spnPt = new SpinEdit { Dock = DockStyle.Fill, Value = 700 }; spnPt.Properties.MaxValue = 10000;

                // Girilen verilerle antrenör kaydı oluşturacak kaydet butonunu hazırlar.
                var btn = UiHelper.StilButon("Kaydet", UiHelper.AccentEmerald, 130);
                btn.Click += (s, e) =>
                {
                    // Formdaki değerlerden yeni bir antrenör nesnesi oluşturup servise kaydeder.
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
                    // Kayıt başarılıysa pencereyi olumlu kapatır, hata varsa uyarı gösterir.
                    if (res.BasariliMi) { UiHelper.Bilgi(res.Mesaj); dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else UiHelper.Uyari(res.Mesaj);
                };

                // Etiketleri, giriş kutularını ve kaydet butonunu form tablosuna ekler.
                tbl.Controls.Add(new LabelControl { Text = "Ad *:" }, 0, 0); tbl.Controls.Add(txtAd, 1, 0);
                tbl.Controls.Add(new LabelControl { Text = "Soyad *:" }, 0, 1); tbl.Controls.Add(txtSoyad, 1, 1);
                tbl.Controls.Add(new LabelControl { Text = "Telefon:" }, 0, 2); tbl.Controls.Add(txtTel, 1, 2);
                tbl.Controls.Add(new LabelControl { Text = "Uzmanlık:" }, 0, 3); tbl.Controls.Add(txtUzmanlik, 1, 3);
                tbl.Controls.Add(new LabelControl { Text = "Sertifika No:" }, 0, 4); tbl.Controls.Add(txtSertifika, 1, 4);
                tbl.Controls.Add(new LabelControl { Text = "Taban Maaş (₺):" }, 0, 5); tbl.Controls.Add(spnMaas, 1, 5);
                tbl.Controls.Add(new LabelControl { Text = "Saatlik PT (₺):" }, 0, 6); tbl.Controls.Add(spnPt, 1, 6);
                tbl.Controls.Add(btn, 1, 7);
                dlg.Controls.Add(tbl);
                // Pencere kayıt yapılarak kapandıysa ana tablodaki antrenör listesini yeniler.
                if (dlg.ShowDialog() == DialogResult.OK) VerileriYenile();
            }
        }

        // Veritabanından tüm antrenörleri çekerek tahmini kazançlarıyla birlikte tabloya doldurur.
        public override void VerileriYenile()
        {
            // Antrenör listesini ders sayısı ve aylık tahmini kazanç hesaplamasıyla birlikte tablo satırlarına dönüştürür.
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

            // Hazırlanan listeyi tabloya bağlar ve teknik kimlik sütununu gizler.
            _grid.DataSource = liste;
            if (_view.Columns["Id"] != null) _view.Columns["Id"].Visible = false;
        }
    }
}
