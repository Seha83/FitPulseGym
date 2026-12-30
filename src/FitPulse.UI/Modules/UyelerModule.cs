using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using FitPulse.Entities.Enums;
using FitPulse.UI.Forms;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI.Modules
{
    // Spor salonu üyelerini listeleyen, profil düzenleme, silme ve hızlı turnike girişi sunan modüldür.
    public class UyelerModule : BaseModuleControl
    {
        // Üst başlık çubuğunda gösterilecek modül başlığını döndürür.
        public override string ModulBasligi => "Üye Yönetimi";

        // Üye listesini görüntülemek için kullanılan DevExpress tablo bileşenlerini tutar.
        private GridControl _grid;
        private GridView _view;

        // Üye tablosundaki her bir satırın göstereceği özet alanları taşıyan yardımcı sınıftır.
        private class UyeSatir
        {
            // Üyenin kimlik, iletişim, hedef ve güncel üyelik durumu bilgilerini tutar.
            public int Id { get; set; }
            public string UyeKodu { get; set; }
            public string AdSoyad { get; set; }
            public string TcKimlikNo { get; set; }
            public string Telefon { get; set; }
            public string Hedef { get; set; }
            public string AktifPaket { get; set; }
            public string UyelikDurumu { get; set; }
            public int KalanGun { get; set; }
            public bool AktifMi { get; set; }
        }

        // Modül açıldığında yerleşimi ayarlar, üye yönetim arayüzünü kurar ve üye listesini yükler.
        public UyelerModule()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(10);
            ArayuzOlustur();
            VerileriYenile();
        }

        // Üst işlem butonlarını ve renklendirilmiş üye tablosunu ekrana yerleştirir.
        private void ArayuzOlustur()
        {
            // Üye ekleme, düzenleme, silme ve dışa aktarma butonlarını tutacak üst çubuğu oluşturur.
            var ustBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 46,
                FlowDirection = FlowDirection.LeftToRight
            };

            // Resepsiyon veya yönetici yetkisi varsa düzenleme butonlarının görünürlüğünü belirler.
            bool duzenlemeYetkisi = AppContextServices.ResepsiyonVeyaUstuMu;

            // Yeni üye kayıt formunu açan ve kayıt yapıldığında listeyi yenileyen butonu oluşturur.
            var btnEkle = UiHelper.StilButon("+ Yeni Üye", UiHelper.AccentEmerald, 120);
            btnEkle.Visible = duzenlemeYetkisi;
            btnEkle.Click += (s, e) => { using (var f = new UyeDetayForm()) if (f.ShowDialog() == DialogResult.OK) VerileriYenile(); };

            // Seçili üyenin profil ve detay formunu açan butonu oluşturur.
            var btnDetay = UiHelper.StilButon("Profili Aç / Düzenle", UiHelper.AccentBlue, 150);
            btnDetay.Click += (s, e) => SeciliUyeyiAc();

            // Yalnızca yöneticilerin görebileceği üye silme butonunu oluşturur.
            var btnSil = UiHelper.StilButon("Seçili Üyeyi Sil", UiHelper.AccentRose, 130);
            btnSil.Visible = AppContextServices.YoneticiMi;
            btnSil.Click += (s, e) => SeciliUyeyiSil();

            // Seçili üye için doğrudan bu ekrandan turnike girişi yaptıran butonu ekler.
            var btnGiris = UiHelper.StilButon("Hızlı Turnike Giriş", UiHelper.AccentPurple, 145);
            btnGiris.Visible = duzenlemeYetkisi;
            btnGiris.Click += (s, e) => HizliTurnikeGiris();

            // Üye tablosunu PDF, Excel olarak dışa aktaran ve listeyi yenileyen butonları oluşturur.
            var btnPdf = UiHelper.StilButon("PDF Dışa Aktar", null, 125);
            btnPdf.Click += (s, e) => UiHelper.GridPdfDisaAktar(_grid, "FitPulse_Uyeler");

            var btnExcel = UiHelper.StilButon("Excel Aktar", null, 115);
            btnExcel.Click += (s, e) => UiHelper.GridExcelDisaAktar(_grid, "FitPulse_Uyeler");

            var btnYenile = UiHelper.StilButon("Yenile", null, 90);
            btnYenile.Click += (s, e) => VerileriYenile();

            ustBar.Controls.AddRange(new Control[] { btnEkle, btnDetay, btnSil, btnGiris, btnPdf, btnExcel, btnYenile });

            // Üyeleri listeleyecek tabloyu oluşturur ve çift tıklama ile satır renklendirme olaylarını bağlar.
            _grid = new GridControl { Dock = DockStyle.Fill };
            _view = new GridView(_grid);
            _grid.MainView = _view;
            UiHelper.GridViewStilUygula(_view, grupPanelGoster: true, footerGoster: true);
            _view.DoubleClick += (s, e) => SeciliUyeyiAc();
            _view.RowStyle += View_RowStyle;

            // Tabloyu ve üst araç çubuğunu modül ekranına yerleştirir.
            Controls.Add(_grid);
            Controls.Add(ustBar);
        }

        // Üyelik durumuna göre süresi dolmuş satırları kırmızı, dondurulmuş satırları turuncu renkle vurgular.
        private void View_RowStyle(object sender, RowStyleEventArgs e)
        {
            // Geçerli bir veri satırı değilse renklendirme yapmadan çıkar.
            if (e.RowHandle < 0) return;
            // Satırdaki üyelik durumu metnini okuyup duruma uygun yazı rengini uygular.
            var durum = _view.GetRowCellValue(e.RowHandle, nameof(UyeSatir.UyelikDurumu))?.ToString();
            if (durum == "Süresi Dolmuş")
                e.Appearance.ForeColor = UiHelper.AccentRose;
            else if (durum == "Dondurulmuş")
                e.Appearance.ForeColor = UiHelper.AccentAmber;
        }

        // Tabloda o anda odaklanmış olan üye satırını döndürür.
        private UyeSatir SeciliSatir() => _view.GetFocusedRow() as UyeSatir;

        // Seçili üyenin detay penceresini kullanıcı yetkisine göre düzenlenebilir veya salt okunur açar.
        private void SeciliUyeyiAc()
        {
            // Tablodan bir üye seçilmediyse kullanıcıyı uyarıp çıkar.
            var satir = SeciliSatir();
            if (satir == null) { UiHelper.Uyari("Lütfen listeden bir üye seçin."); return; }
            // Üye detay formunu açar ve değişiklik kaydedilirse listeyi yeniler.
            using (var f = new UyeDetayForm(satir.Id, saltOkunur: !AppContextServices.ResepsiyonVeyaUstuMu))
            {
                if (f.ShowDialog() == DialogResult.OK)
                    VerileriYenile();
            }
        }

        // Seçili üyeyi ve ona bağlı geçmiş kayıtları onay alarak kalıcı olarak siler.
        private void SeciliUyeyiSil()
        {
            // Silinecek üye seçilmediyse kullanıcıyı uyarır.
            var satir = SeciliSatir();
            if (satir == null) { UiHelper.Uyari("Lütfen silinecek üyeyi seçin."); return; }
            // Kalıcı silme işleminden önce kullanıcıdan açık onay alır.
            if (!UiHelper.OnaySor($"'{satir.AdSoyad}' adlı üye ve tüm ilişkili geçmişi kalıcı olarak silinecek. Onaylıyor musunuz?"))
                return;

            // Üye silme servisini çağırır ve başarılıysa listeyi yeniler.
            var sonuc = AppContextServices.Uyeler.Sil(satir.Id);
            if (sonuc.BasariliMi) { UiHelper.Bilgi(sonuc.Mesaj); VerileriYenile(); }
            else UiHelper.Hata(sonuc.Mesaj);
        }

        // Listeden seçilen üye için turnike giriş kontrolünü anında çalıştırır.
        private void HizliTurnikeGiris()
        {
            // Giriş yapılacak üye seçilmediyse kullanıcıyı uyarır.
            var satir = SeciliSatir();
            if (satir == null) { UiHelper.Uyari("Lütfen giriş yapılacak üyeyi seçin."); return; }
            // Turnike servisine hızlı giriş isteği gönderir ve onay ya da ret bilgisini gösterir.
            var sonuc = AppContextServices.GirisCikis.GirisYap(satir.Id, "Üye ekranından hızlı giriş");
            if (sonuc.BasariliMi) UiHelper.Bilgi(sonuc.Mesaj, "Turnike Onaylandı");
            else UiHelper.Uyari(sonuc.Mesaj, "Turnike Girişi Reddedildi");
        }

        // Süresi dolan üyelikleri günceller, tüm üyeleri son üyelik bilgileriyle tabloya doldurur.
        public override void VerileriYenile()
        {
            // Önce bitiş tarihi geçmiş aktif üyeliklerin durumlarını veritabanında günceller.
            AppContextServices.Uyelikler.SuresiDolanlariGuncelle();
            // Tüm üyeleri en son üyelik paketi ve Türkçe durum metniyle tablo satırlarına dönüştürür.
            var liste = AppContextServices.Uyeler.TumUyeleriGetir().Select(u =>
            {
                // Üyenin en güncel bitiş tarihli üyeliğini bulup durum metnini belirler.
                var sonUyelik = u.Uyelikler.OrderByDescending(x => x.BitisTarihi).FirstOrDefault();
                string durumMetin = "Üyelik Yok";
                // Üyenin en az bir üyelik kaydı varsa enum durumunu okunabilir Türkçe metne çevirir.
                if (sonUyelik != null)
                {
                    // Üyelik durum koduna göre ekranda gösterilecek metni seçer.
                    switch (sonUyelik.Durum)
                    {
                        case UyelikDurumu.Aktif: durumMetin = "Aktif"; break;
                        case UyelikDurumu.Dondurulmus: durumMetin = "Dondurulmuş"; break;
                        case UyelikDurumu.SuresiDolmus: durumMetin = "Süresi Dolmuş"; break;
                        default: durumMetin = "İptal"; break;
                    }
                }
                return new UyeSatir
                {
                    Id = u.Id,
                    UyeKodu = u.UyeKodu,
                    AdSoyad = u.AdSoyad,
                    TcKimlikNo = u.TcKimlikNo,
                    Telefon = u.Telefon,
                    Hedef = u.Hedef.ToString(),
                    AktifPaket = sonUyelik?.Paket?.PaketAdi ?? "-",
                    UyelikDurumu = durumMetin,
                    KalanGun = sonUyelik?.KalanGun ?? 0,
                    AktifMi = u.AktifMi
                };
            }).ToList();

            // Hazırlanan üye listesini tabloya bağlar, Id sütununu gizler ve toplam üye sayısını alt bilgiye ekler.
            _grid.DataSource = liste;
            if (_view.Columns[nameof(UyeSatir.Id)] != null)
                _view.Columns[nameof(UyeSatir.Id)].Visible = false;
            if (_view.Columns[nameof(UyeSatir.AdSoyad)] != null)
            {
                _view.Columns[nameof(UyeSatir.AdSoyad)].SummaryItem.SummaryType = DevExpress.Data.SummaryItemType.Count;
                _view.Columns[nameof(UyeSatir.AdSoyad)].SummaryItem.DisplayFormat = "Toplam: {0} üye";
            }
        }
    }
}
