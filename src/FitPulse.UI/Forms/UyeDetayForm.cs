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
    // Yeni üye ekleme, mevcut üyeyi güncelleme ve üye geçmişini inceleme işlemlerini yapan detay formudur.
    public class UyeDetayForm : XtraForm
    {
        // Düzenlenen üyenin kimliğini, salt okunur mod durumunu ve seçilen profil fotoğrafını tutar.
        private readonly int? _uyeId;
        private readonly bool _saltOkunur;
        private byte[] _seciliFoto;

        // Üye bilgilerini girmek ve göstermek için kullanılan form giriş kontrollerini tutar.
        private TextEdit _txtAd, _txtSoyad, _txtTc, _txtTel, _txtEposta, _txtAcilKisi, _txtAcilTel;
        private DateEdit _dtDogum;
        private ComboBoxEdit _cmbCinsiyet, _cmbKanGrubu, _cmbHedef;
        private MemoEdit _txtSaglikNotu, _txtAdres;
        private CheckEdit _chkAktif;
        private PictureEdit _picFoto;

        // Formu yeni kayıt veya mevcut üye düzenleme modunda başlatır ve gerekirse verileri yükler.
        public UyeDetayForm(int? uyeId = null, bool saltOkunur = false)
        {
            _uyeId = uyeId;
            _saltOkunur = saltOkunur;

            Text = uyeId.HasValue ? "Üye Profili ve Detayları" : "Yeni Üye Kaydı";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(880, 640);
            MinimumSize = new Size(780, 560);

            ArayuzOlustur();
            // Mevcut bir üye açılıyorsa veritabanından bilgilerini forma doldurur.
            if (_uyeId.HasValue)
                VeriyiYukle();
        }

        // Kişisel bilgi sekmesini, üye geçmiş sekmelerini ve alt işlem butonlarını oluşturur.
        private void ArayuzOlustur()
        {
            // Üyenin tüm bilgilerini sekmeler halinde düzenleyen ana sekme kontrolünü oluşturur.
            var tabControl = new XtraTabControl { Dock = DockStyle.Fill };

            // İlk sekmede profil fotoğrafı ve kişisel bilgileri barındıracak yapıyı hazırlar.
            var tabBilgi = new XtraTabPage { Text = "Kişisel ve Sağlık Bilgileri" };
            var pnlSol = new Panel { Dock = DockStyle.Left, Width = 210, Padding = new Padding(14) };

            // Üye fotoğrafının önizleneceği resim kutusunu ve yükleme butonunu oluşturur.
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

            // Üyenin aktiflik onay kutusunu ve sol fotoğraf paneli kontrollerini yerleştirir.
            _chkAktif = new CheckEdit { Text = "Aktif Üye Kaydı", Checked = true, Dock = DockStyle.Top, Enabled = !_saltOkunur };

            pnlSol.Controls.Add(_chkAktif);
            pnlSol.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            pnlSol.Controls.Add(btnFotoSec);
            pnlSol.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            pnlSol.Controls.Add(_picFoto);

            // Üye form alanlarını 4 sütunlu düzenli bir tablo yerleşimine yerleştirir.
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

            // Ad, soyad, TC kimlik numarası, telefon ve e-posta giriş alanlarını tabloya ekler.
            _txtAd = AlanEkle(pnlForm, "Ad *:", 0, 0);
            _txtSoyad = AlanEkle(pnlForm, "Soyad *:", 0, 2);
            _txtTc = AlanEkle(pnlForm, "TC Kimlik No *:", 1, 0);
            _txtTc.Properties.MaxLength = 11;
            _txtTel = AlanEkle(pnlForm, "Telefon *:", 1, 2);
            _txtEposta = AlanEkle(pnlForm, "E-Posta:", 2, 0);

            // Üyenin doğum tarihini seçmek için tarih kontrolünü tabloya ekler.
            _dtDogum = new DateEdit { Dock = DockStyle.Fill, EditValue = new DateTime(1998, 1, 1) };
            _dtDogum.Properties.ReadOnly = _saltOkunur;
            SatirKontrolEkle(pnlForm, "Doğum Tarihi:", _dtDogum, 2, 2);

            // Cinsiyet, kan grubu ve fitness hedefi açılır listelerini tabloya ekler.
            _cmbCinsiyet = ComboEkle(pnlForm, "Cinsiyet:", Enum.GetNames(typeof(Cinsiyet)), 3, 0);
            _cmbKanGrubu = ComboEkle(pnlForm, "Kan Grubu:", new[] { "Belirtilmedi", "A Rh+", "A Rh-", "B Rh+", "B Rh-", "AB Rh+", "AB Rh-", "0 Rh+", "0 Rh-" }, 3, 2);
            _cmbHedef = ComboEkle(pnlForm, "Fitness Hedefi:", Enum.GetNames(typeof(FitnessHedefi)), 4, 0);

            // Acil durumda aranacak kişi ve telefon bilgisi alanlarını tabloya ekler.
            _txtAcilKisi = AlanEkle(pnlForm, "Acil Kişi:", 5, 0);
            _txtAcilTel = AlanEkle(pnlForm, "Acil Telefon:", 5, 2);

            // Çok satırlı sağlık notları giriş kutusunu tabloya ekler.
            _txtSaglikNotu = new MemoEdit { Dock = DockStyle.Fill, Height = 70 };
            _txtSaglikNotu.Properties.ReadOnly = _saltOkunur;
            pnlForm.Controls.Add(Etiket("Sağlık Notları:"), 0, 6);
            pnlForm.Controls.Add(_txtSaglikNotu, 1, 6);
            pnlForm.SetColumnSpan(_txtSaglikNotu, 3);

            // Çok satırlı adres giriş kutusunu tabloya ekler.
            _txtAdres = new MemoEdit { Dock = DockStyle.Fill, Height = 60 };
            _txtAdres.Properties.ReadOnly = _saltOkunur;
            pnlForm.Controls.Add(Etiket("Adres:"), 0, 7);
            pnlForm.Controls.Add(_txtAdres, 1, 7);
            pnlForm.SetColumnSpan(_txtAdres, 3);

            // Hazırlanan kişisel bilgi panelini ilk sekme olarak ekler.
            tabBilgi.Controls.Add(pnlForm);
            tabBilgi.Controls.Add(pnlSol);
            tabControl.TabPages.Add(tabBilgi);

            // Kayıtlı bir üye görüntüleniyorsa üyelik, ödeme, ölçüm ve AI geçmişi sekmelerini oluşturur.
            if (_uyeId.HasValue)
            {
                var uye = AppContextServices.Uyeler.DetayliGetir(_uyeId.Value);
                // Üye kaydı veritabanında bulunduysa ilgili geçmiş tablolarını ayrı sekmeler halinde ekler.
                if (uye != null)
                {
                    // Üyenin geçmiş abonelik paketlerini listeleyen sekmeyi ekler.
                    tabControl.TabPages.Add(GecmisSekmesi("Üyelik Geçmişi", uye.Uyelikler.Select(u => new
                    {
                        Paket = u.Paket?.PaketAdi,
                        Baslangic = u.BaslangicTarihi.ToString("dd.MM.yyyy"),
                        Bitis = u.BitisTarihi.ToString("dd.MM.yyyy"),
                        Tutar = $"{u.NetTutar:N2} ₺",
                        Durum = u.Durum.ToString(),
                        KalanGun = u.KalanGun
                    }).ToList()));

                    // Üyenin yaptığı ödeme hareketlerini tarihe göre sıralı şekilde sekmeye ekler.
                    tabControl.TabPages.Add(GecmisSekmesi("Ödemeler", uye.Odemeler.OrderByDescending(o => o.OdemeTarihi).Select(o => new
                    {
                        MakbuzNo = o.MakbuzNo,
                        Tarih = o.OdemeTarihi.ToString("dd.MM.yyyy HH:mm"),
                        Tutar = $"{o.Tutar:N2} ₺",
                        Yontem = o.OdemeYontemi.ToString(),
                        Aciklama = o.Aciklama
                    }).ToList()));

                    // Üyenin boy, kilo, yağ oranı ve BKİ ölçüm geçmişini sekmeye ekler.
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

                    // Üye için yapay zeka tarafından oluşturulan program kayıtlarını sekmeye ekler.
                    tabControl.TabPages.Add(GecmisSekmesi("AI Programları", uye.AiProgramKayitlari.OrderByDescending(a => a.OlusturmaTarihi).Select(a => new
                    {
                        Tarih = a.OlusturmaTarihi.ToString("dd.MM.yyyy HH:mm"),
                        Tip = a.ProgramTipi.ToString(),
                        Saglayici = a.SaglayiciAdi,
                        Baslik = a.Baslik
                    }).ToList()));
                }
            }

            // Formun altında yer alan Kaydet ve Kapat buton çubuğunu oluşturur.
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

            // Sekme kontrolünü ve alt buton çubuğunu forma yerleştirir.
            Controls.Add(tabControl);
            Controls.Add(altBar);
        }

        // Form alanlarının solunda gösterilecek standart biçimli etiket kontrolünü üretir.
        private static LabelControl Etiket(string metin)
        {
            var lbl = new LabelControl { Text = metin, Dock = DockStyle.Fill };
            lbl.Appearance.Font = new Font("Segoe UI Semibold", 9f);
            lbl.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            return lbl;
        }

        // Etiketiyle birlikte salt okunur durumuna duyarlı bir metin kutusu oluşturup tabloya ekler.
        private TextEdit AlanEkle(TableLayoutPanel tbl, string etiket, int satir, int sutun)
        {
            var txt = new TextEdit { Dock = DockStyle.Fill };
            txt.Properties.ReadOnly = _saltOkunur;
            SatirKontrolEkle(tbl, etiket, txt, satir, sutun);
            return txt;
        }

        // Belirtilen seçeneklerle sabit listeli bir açılır kutu oluşturup tabloya ekler.
        private ComboBoxEdit ComboEkle(TableLayoutPanel tbl, string etiket, string[] degerler, int satir, int sutun)
        {
            var cmb = new ComboBoxEdit { Dock = DockStyle.Fill };
            cmb.Properties.Items.AddRange(degerler);
            cmb.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            cmb.Properties.ReadOnly = _saltOkunur;
            // Seçenek listesi boş değilse ilk öğeyi varsayılan olarak seçer.
            if (degerler.Length > 0) cmb.SelectedIndex = 0;
            SatirKontrolEkle(tbl, etiket, cmb, satir, sutun);
            return cmb;
        }

        // Bir etiketi ve karşısındaki giriş kontrolünü tablo satırına yan yana yerleştirir.
        private static void SatirKontrolEkle(TableLayoutPanel tbl, string etiket, Control ctrl, int satir, int sutun)
        {
            tbl.Controls.Add(Etiket(etiket), sutun, satir);
            tbl.Controls.Add(ctrl, sutun + 1, satir);
        }

        // Verilen veri kaynağını salt okunur bir DevExpress tablosu içinde gösteren sekme sayfası üretir.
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

        // Seçili üyenin veritabanındaki tüm bilgilerini form alanlarına doldurur.
        private void VeriyiYukle()
        {
            var uye = AppContextServices.Uyeler.DetayliGetir(_uyeId.Value);
            // Üye kaydı bulunamazsa yükleme işlemini durdurur.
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

        // Dosya seçme penceresi açarak seçilen fotoğrafı bayt dizisine çevirip önizlemede gösterir.
        private void FotoSec()
        {
            // Yalnızca görsel dosyalarını filtreleyen dosya seçiciyi açar ve işlem sonunda temizler.
            using (var ofd = new OpenFileDialog { Filter = "Görsel Dosyaları|*.jpg;*.jpeg;*.png;*.bmp" })
            {
                // Kullanıcı geçerli bir resim seçtiyse fotoğrafı belleğe alıp ekranda gösterir.
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    _seciliFoto = UiHelper.ResimdenByteDizisi(ofd.FileName);
                    _picFoto.Image = UiHelper.ByteDizisindenResim(_seciliFoto);
                }
            }
        }

        // Formdaki verilerden bir üye nesnesi oluşturarak veritabanına ekleme veya güncelleme yapar.
        private void Kaydet()
        {
            // Formdaki giriş alanlarından yeni veya güncellenecek üye nesnesini doldurur.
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

            // Mevcut üye düzenleniyorsa güncelleme, yeni kayıt ise ekleme servisini çağırır.
            var sonuc = _uyeId.HasValue
                ? AppContextServices.Uyeler.Guncelle(uye)
                : AppContextServices.Uyeler.Ekle(uye);

            // İş kuralları veya doğrulama hatası varsa kullanıcıya uyarı gösterip işlemi durdurur.
            if (!sonuc.BasariliMi)
            {
                UiHelper.Uyari(sonuc.Mesaj, "Doğrulama Hatası");
                return;
            }

            // İşlem başarılıysa bilgi mesajı verir ve formu onaylayarak kapatır.
            UiHelper.Bilgi(sonuc.Mesaj);
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
