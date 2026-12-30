using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.Enums;
using FitPulse.UI.Infrastructure;

namespace FitPulse.UI.Forms
{
    // DevExpress XtraForm + XtraTabControl: Yeni üye eklediğimiz veya mevcut üyenin tüm profilini gösterdiğimiz pencere.
    public class UyeDetayForm : XtraForm
    {
        private readonly int? _uyeId;
        private readonly bool _saltOkunur;
        private byte[] _seciliFoto;

        private TextEdit _txtAd, _txtSoyad, _txtTc, _txtTel, _txtEposta, _txtAcilKisi, _txtAcilTel;
        private DateEdit _dtDogum;
        private ComboBoxEdit _cmbCinsiyet, _cmbKanGrubu, _cmbHedef;
        private MemoEdit _txtSaglikNotu, _txtAdres;
        private CheckEdit _chkAktif;
        private PictureEdit _picFoto;

        // Formu yeni kayıt ya da mevcut üye profili modunda açtığımız kurucu metot.
        public UyeDetayForm(int? uyeId = null, bool saltOkunur = false)
        {
            _uyeId = uyeId;
            _saltOkunur = saltOkunur;

            Text = uyeId.HasValue ? "Üye Profili ve Detayları" : "Yeni Üye Kaydı";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(880, 640);
            MinimumSize = new Size(780, 560);

            ArayuzOlustur();
            if (_uyeId.HasValue)
                VeriyiYukle();
        }

        // Kişisel bilgi formunu, fotoğraf alanını ve üyenin geçmiş sekmelerini kurduğumuz metot.
        private void ArayuzOlustur()
        {
            var tabControl = new XtraTabControl { Dock = DockStyle.Fill };

            // İlk sekme: DevExpress PictureEdit ile üye fotoğrafı ve kişisel/sağlık bilgilerini girdiğimiz alan.
            var tabBilgi = new XtraTabPage { Text = "Kişisel ve Sağlık Bilgileri" };
            var pnlSol = new Panel { Dock = DockStyle.Left, Width = 210, Padding = new Padding(14) };

            _picFoto = new PictureEdit
            {
                Dock = DockStyle.Top,
                Height = 200
            };
            _picFoto.Properties.SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Zoom;
            _picFoto.Properties.NullText = "Üye Fotoğrafı";

            var btnFotoSec = UiHelper.StilButon("Fotoğraf Yükle", UiHelper.AccentBlue, 180);
            btnFotoSec.Dock = DockStyle.Top;
            btnFotoSec.Enabled = !_saltOkunur;
            btnFotoSec.Click += (s, e) => FotoSec();

            _chkAktif = new CheckEdit { Text = "Aktif Üye Kaydı", Checked = true, Dock = DockStyle.Top, Enabled = !_saltOkunur };

            pnlSol.Controls.Add(_chkAktif);
            pnlSol.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            pnlSol.Controls.Add(btnFotoSec);
            pnlSol.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            pnlSol.Controls.Add(_picFoto);

            var pnlForm = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 9,
                Padding = new Padding(12)
            };
            pnlForm.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
            pnlForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            pnlForm.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
            pnlForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            _txtAd = AlanEkle(pnlForm, "Ad *:", 0, 0);
            _txtSoyad = AlanEkle(pnlForm, "Soyad *:", 0, 2);
            _txtTc = AlanEkle(pnlForm, "TC Kimlik No *:", 1, 0);
            _txtTc.Properties.MaxLength = 11;
            _txtTel = AlanEkle(pnlForm, "Telefon *:", 1, 2);
            _txtEposta = AlanEkle(pnlForm, "E-Posta:", 2, 0);

            _dtDogum = new DateEdit { Dock = DockStyle.Fill, EditValue = new DateTime(1998, 1, 1) };
            _dtDogum.Properties.ReadOnly = _saltOkunur;
            SatirKontrolEkle(pnlForm, "Doğum Tarihi:", _dtDogum, 2, 2);

            _cmbCinsiyet = ComboEkle(pnlForm, "Cinsiyet:", Enum.GetNames(typeof(Cinsiyet)), 3, 0);
            _cmbKanGrubu = ComboEkle(pnlForm, "Kan Grubu:", new[] { "Belirtilmedi", "A Rh+", "A Rh-", "B Rh+", "B Rh-", "AB Rh+", "AB Rh-", "0 Rh+", "0 Rh-" }, 3, 2);
            _cmbHedef = ComboEkle(pnlForm, "Fitness Hedefi:", Enum.GetNames(typeof(FitnessHedefi)), 4, 0);

            _txtAcilKisi = AlanEkle(pnlForm, "Acil Kişi:", 5, 0);
            _txtAcilTel = AlanEkle(pnlForm, "Acil Telefon:", 5, 2);

            _txtSaglikNotu = new MemoEdit { Dock = DockStyle.Fill, Height = 70 };
            _txtSaglikNotu.Properties.ReadOnly = _saltOkunur;
            pnlForm.Controls.Add(Etiket("Sağlık Notları:"), 0, 6);
            pnlForm.Controls.Add(_txtSaglikNotu, 1, 6);
            pnlForm.SetColumnSpan(_txtSaglikNotu, 3);

            _txtAdres = new MemoEdit { Dock = DockStyle.Fill, Height = 60 };
            _txtAdres.Properties.ReadOnly = _saltOkunur;
            pnlForm.Controls.Add(Etiket("Adres:"), 0, 7);
            pnlForm.Controls.Add(_txtAdres, 1, 7);
            pnlForm.SetColumnSpan(_txtAdres, 3);

            tabBilgi.Controls.Add(pnlForm);
            tabBilgi.Controls.Add(pnlSol);
            tabControl.TabPages.Add(tabBilgi);

            // Mevcut üye açıldıysa üyelik, ödeme, ölçüm ve AI program geçmişlerini ayrı sekmelerde listelediğimiz kısım.
            if (_uyeId.HasValue)
            {
                var uye = AppContextServices.Uyeler.DetayliGetir(_uyeId.Value);
                if (uye != null)
                {
                    tabControl.TabPages.Add(GecmisSekmesi("Üyelik Geçmişi", uye.Uyelikler.Select(u => new
                    {
                        Paket = u.Paket?.PaketAdi,
                        Baslangic = u.BaslangicTarihi.ToString("dd.MM.yyyy"),
                        Bitis = u.BitisTarihi.ToString("dd.MM.yyyy"),
                        Tutar = $"{u.NetTutar:N2} ₺",
                        Durum = u.Durum.ToString(),
                        KalanGun = u.KalanGun
                    }).ToList()));

                    tabControl.TabPages.Add(GecmisSekmesi("Ödemeler", uye.Odemeler.OrderByDescending(o => o.OdemeTarihi).Select(o => new
                    {
                        MakbuzNo = o.MakbuzNo,
                        Tarih = o.OdemeTarihi.ToString("dd.MM.yyyy HH:mm"),
                        Tutar = $"{o.Tutar:N2} ₺",
                        Yontem = o.OdemeYontemi.ToString(),
                        Aciklama = o.Aciklama
                    }).ToList()));

                    tabControl.TabPages.Add(GecmisSekmesi("Vücut Ölçümleri", uye.VucutOlcumleri.OrderByDescending(v => v.OlcumTarihi).Select(v => new
                    {
                        Tarih = v.OlcumTarihi.ToString("dd.MM.yyyy"),
                        Boy = v.BoyCm,
                        Kilo = v.KiloKg,
                        YagOrani = v.YagOrani,
                        KasKg = v.KasKutlesiKg,
                        BKI = v.Bki,
                        Kategori = v.BkiKategori
                    }).ToList()));

                    tabControl.TabPages.Add(GecmisSekmesi("AI Programları", uye.AiProgramKayitlari.OrderByDescending(a => a.OlusturmaTarihi).Select(a => new
                    {
                        Tarih = a.OlusturmaTarihi.ToString("dd.MM.yyyy HH:mm"),
                        Tip = a.ProgramTipi.ToString(),
                        Saglayici = a.SaglayiciAdi,
                        Baslik = a.Baslik
                    }).ToList()));
                }
            }

            // Pencerenin altındaki Kaydet ve Kapat butonlarını yerleştirdiğimiz bar.
            var altBar = new Panel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(10) };
            var btnKapat = UiHelper.StilButon("Kapat", null, 110);
            btnKapat.Dock = DockStyle.Right;
            btnKapat.Click += (s, e) => Close();

            var btnKaydet = UiHelper.StilButon("Kaydet", UiHelper.AccentEmerald, 130);
            btnKaydet.Dock = DockStyle.Right;
            btnKaydet.Visible = !_saltOkunur;
            btnKaydet.Click += (s, e) => Kaydet();

            altBar.Controls.Add(btnKaydet);
            altBar.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            altBar.Controls.Add(btnKapat);

            Controls.Add(tabControl);
            Controls.Add(altBar);
        }

        private static LabelControl Etiket(string metin)
        {
            var lbl = new LabelControl { Text = metin, Dock = DockStyle.Fill };
            lbl.Appearance.Font = new Font("Segoe UI Semibold", 9f);
            lbl.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            return lbl;
        }

        private TextEdit AlanEkle(TableLayoutPanel tbl, string etiket, int satir, int sutun)
        {
            var txt = new TextEdit { Dock = DockStyle.Fill };
            txt.Properties.ReadOnly = _saltOkunur;
            SatirKontrolEkle(tbl, etiket, txt, satir, sutun);
            return txt;
        }

        private ComboBoxEdit ComboEkle(TableLayoutPanel tbl, string etiket, string[] degerler, int satir, int sutun)
        {
            var cmb = new ComboBoxEdit { Dock = DockStyle.Fill };
            cmb.Properties.Items.AddRange(degerler);
            cmb.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            cmb.Properties.ReadOnly = _saltOkunur;
            if (degerler.Length > 0) cmb.SelectedIndex = 0;
            SatirKontrolEkle(tbl, etiket, cmb, satir, sutun);
            return cmb;
        }

        private static void SatirKontrolEkle(TableLayoutPanel tbl, string etiket, Control ctrl, int satir, int sutun)
        {
            tbl.Controls.Add(Etiket(etiket), sutun, satir);
            tbl.Controls.Add(ctrl, sutun + 1, satir);
        }

        // DevExpress GridControl: Üyenin geçmiş kayıtlarını salt okunur tablo sekmesi olarak hazırladığımız metot.
        private static XtraTabPage GecmisSekmesi(string baslik, object dataSource)
        {
            var page = new XtraTabPage { Text = baslik };
            var grid = new GridControl { Dock = DockStyle.Fill, DataSource = dataSource };
            var view = new GridView(grid);
            grid.MainView = view;
            UiHelper.GridViewStilUygula(view, grupPanelGoster: false);
            page.Controls.Add(grid);
            return page;
        }

        // Seçilen üyenin veritabanındaki bilgilerini ve fotoğrafını form alanlarına doldurduğumuz kısım.
        private void VeriyiYukle()
        {
            var uye = AppContextServices.Uyeler.DetayliGetir(_uyeId.Value);
            if (uye == null) return;

            Text = $"Üye Profili — [{uye.UyeKodu}] {uye.AdSoyad}";
            _txtAd.Text = uye.Ad;
            _txtSoyad.Text = uye.Soyad;
            _txtTc.Text = uye.TcKimlikNo;
            _txtTel.Text = uye.Telefon;
            _txtEposta.Text = uye.Eposta;
            _dtDogum.DateTime = uye.DogumTarihi;
            _cmbCinsiyet.SelectedItem = uye.Cinsiyet.ToString();
            _cmbKanGrubu.SelectedItem = uye.KanGrubu;
            _cmbHedef.SelectedItem = uye.Hedef.ToString();
            _txtAcilKisi.Text = uye.AcilDurumKisisi;
            _txtAcilTel.Text = uye.AcilDurumTelefonu;
            _txtSaglikNotu.Text = uye.SaglikNotu;
            _txtAdres.Text = uye.Adres;
            _chkAktif.Checked = uye.AktifMi;
            _seciliFoto = uye.Fotograf;
            _picFoto.Image = UiHelper.ByteDizisindenResim(uye.Fotograf);
        }

        // Bilgisayardan üye fotoğrafı seçip ekranda önizlediğimiz metot.
        private void FotoSec()
        {
            using (var ofd = new OpenFileDialog { Filter = "Görsel Dosyaları|*.jpg;*.jpeg;*.png;*.bmp" })
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    _seciliFoto = UiHelper.ResimdenByteDizisi(ofd.FileName);
                    _picFoto.Image = UiHelper.ByteDizisindenResim(_seciliFoto);
                }
            }
        }

        // Formdaki bilgileri toplayıp yeni üye eklediğimiz veya mevcut üyeyi güncellediğimiz blok.
        private void Kaydet()
        {
            var uye = new Uye
            {
                Id = _uyeId ?? 0,
                Ad = _txtAd.Text,
                Soyad = _txtSoyad.Text,
                TcKimlikNo = _txtTc.Text,
                Telefon = _txtTel.Text,
                Eposta = _txtEposta.Text,
                DogumTarihi = _dtDogum.DateTime,
                Cinsiyet = Enum.TryParse(_cmbCinsiyet.Text, out Cinsiyet c) ? c : Cinsiyet.Belirtilmemis,
                KanGrubu = _cmbKanGrubu.Text,
                Hedef = Enum.TryParse(_cmbHedef.Text, out FitnessHedefi h) ? h : FitnessHedefi.FormKoruma,
                AcilDurumKisisi = _txtAcilKisi.Text,
                AcilDurumTelefonu = _txtAcilTel.Text,
                SaglikNotu = _txtSaglikNotu.Text,
                Adres = _txtAdres.Text,
                AktifMi = _chkAktif.Checked,
                Fotograf = _seciliFoto
            };

            var sonuc = _uyeId.HasValue
                ? AppContextServices.Uyeler.Guncelle(uye)
                : AppContextServices.Uyeler.Ekle(uye);

            if (!sonuc.BasariliMi)
            {
                UiHelper.Uyari(sonuc.Mesaj, "Doğrulama Hatası");
                return;
            }

            UiHelper.Bilgi(sonuc.Mesaj);
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
