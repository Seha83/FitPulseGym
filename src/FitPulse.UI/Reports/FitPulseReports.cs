using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.DTOs;

namespace FitPulse.UI.Reports
{
    // OOP - Kalıtım & PDF Raporlama (XtraReport): Tüm resmi PDF raporlarının ortak kurumsal başlık, altbilgi ve tablo şablonunu miras aldığı temel sınıf.
    public abstract class FitPulseRaporBase : XtraReport
    {
        protected DetailBand DetayBand;
        protected ReportHeaderBand BaslikBand;
        protected PageFooterBand AltBilgiBand;

        protected static readonly Color Navy = Color.FromArgb(15, 23, 42);
        protected static readonly Color Blue = Color.FromArgb(37, 99, 235);
        protected static readonly Color LightBg = Color.FromArgb(241, 245, 249);

        // A4 sayfa düzenini, kurumsal üst şeridi ve sayfa numaralı altbilgiyi oluşturduğumuz kurucu metot.
        protected FitPulseRaporBase(string raporBasligi, string altBaslik)
        {
            PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4;
            Margins = new System.Drawing.Printing.Margins(45, 45, 40, 45);
            Font = new Font("Segoe UI", 9.5f);

            var topMargin = new TopMarginBand { HeightF = 20 };
            var bottomMargin = new BottomMarginBand { HeightF = 20 };
            BaslikBand = new ReportHeaderBand { HeightF = 95 };
            DetayBand = new DetailBand { HeightF = 500 };
            AltBilgiBand = new PageFooterBand { HeightF = 34 };

            // Raporun en üstündeki lacivert FitPulse başlık bandını çizdiğimiz kısım.
            var headerPanel = new XRPanel
            {
                BoundsF = new RectangleF(0, 0, 737, 82),
                BackColor = Navy,
                Borders = BorderSide.None
            };

            headerPanel.Controls.Add(new XRLabel
            {
                Text = "FITPULSE GYM MANAGER",
                BoundsF = new RectangleF(16, 12, 380, 26),
                Font = new Font("Segoe UI Black", 15f),
                ForeColor = Color.FromArgb(56, 189, 248)
            });

            headerPanel.Controls.Add(new XRLabel
            {
                Text = raporBasligi,
                BoundsF = new RectangleF(16, 40, 500, 22),
                Font = new Font("Segoe UI Bold", 11.5f),
                ForeColor = Color.White
            });

            headerPanel.Controls.Add(new XRLabel
            {
                Text = altBaslik,
                BoundsF = new RectangleF(16, 61, 500, 16),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(203, 213, 225)
            });

            headerPanel.Controls.Add(new XRLabel
            {
                Text = $"Tarih: {DateTime.Now:dd.MM.yyyy HH:mm}",
                BoundsF = new RectangleF(535, 16, 188, 20),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(203, 213, 225),
                TextAlignment = TextAlignment.TopRight
            });

            BaslikBand.Controls.Add(headerPanel);

            // Her sayfanın altına resmi belge notunu ve sayfa numarasını koyduğumuz altbilgi bandı.
            AltBilgiBand.Controls.Add(new XRLine { BoundsF = new RectangleF(0, 2, 737, 2), ForeColor = Color.LightGray });
            AltBilgiBand.Controls.Add(new XRLabel
            {
                Text = "FitPulse Akıllı Spor Salonu Yönetim Sistemi — Otomatik Oluşturulmuş Resmi Belge",
                BoundsF = new RectangleF(0, 8, 550, 20),
                Font = new Font("Segoe UI", 8f),
                ForeColor = Color.Gray
            });
            AltBilgiBand.Controls.Add(new XRPageInfo
            {
                PageInfo = PageInfo.NumberOfTotal,
                Format = "Sayfa {0} / {1}",
                BoundsF = new RectangleF(600, 8, 137, 20),
                Font = new Font("Segoe UI Semibold", 8f),
                ForeColor = Color.Gray,
                TextAlignment = TextAlignment.TopRight
            });

            Bands.AddRange(new Band[] { topMargin, bottomMargin, BaslikBand, DetayBand, AltBilgiBand });
        }

        // PDF sayfalarına mavi vurgulu bölüm başlığı eklediğimiz yardımcı metot.
        protected float BolumBasligiEkle(float y, string baslik)
        {
            var lbl = new XRLabel
            {
                Text = baslik,
                BoundsF = new RectangleF(0, y, 737, 24),
                Font = new Font("Segoe UI Bold", 10.5f),
                ForeColor = Blue,
                BackColor = LightBg,
                Padding = new PaddingInfo(8, 4, 2, 2),
                Borders = BorderSide.Bottom,
                BorderColor = Blue
            };
            DetayBand.Controls.Add(lbl);
            return y + 32;
        }

        // Raporlarda yan yana iki sütun halinde etiket-değer satırı yazdığımız metot.
        protected float BilgiSatiriEkle(float y, string solBaslik, string solDeger, string sagBaslik = null, string sagDeger = null)
        {
            DetayBand.Controls.Add(new XRLabel
            {
                Text = solBaslik,
                BoundsF = new RectangleF(4, y, 135, 20),
                Font = new Font("Segoe UI Semibold", 9f),
                ForeColor = Color.DimGray
            });
            DetayBand.Controls.Add(new XRLabel
            {
                Text = solDeger ?? "-",
                BoundsF = new RectangleF(142, y, 220, 20),
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.Black
            });

            if (!string.IsNullOrEmpty(sagBaslik))
            {
                DetayBand.Controls.Add(new XRLabel
                {
                    Text = sagBaslik,
                    BoundsF = new RectangleF(375, y, 135, 20),
                    Font = new Font("Segoe UI Semibold", 9f),
                    ForeColor = Color.DimGray
                });
                DetayBand.Controls.Add(new XRLabel
                {
                    Text = sagDeger ?? "-",
                    BoundsF = new RectangleF(514, y, 220, 20),
                    Font = new Font("Segoe UI", 9.5f),
                    ForeColor = Color.Black
                });
            }
            return y + 23;
        }

        // DevExpress XRTable: PDF raporunun içine zebra satırlı düzenli veri tablosu çizdiğimiz blok.
        protected float TabloEkle(float y, string[] basliklar, List<string[]> satirlar, float[] genislikler)
        {
            var table = new XRTable
            {
                BoundsF = new RectangleF(0, y, 737, 26),
                Borders = BorderSide.All,
                BorderColor = Color.Silver
            };
            table.BeginInit();

            var headerRow = new XRTableRow { BackColor = Navy, ForeColor = Color.White, Font = new Font("Segoe UI Bold", 8.8f), HeightF = 26 };
            for (int i = 0; i < basliklar.Length; i++)
            {
                headerRow.Cells.Add(new XRTableCell
                {
                    Text = basliklar[i],
                    WidthF = genislikler[i],
                    Padding = new PaddingInfo(6, 4, 2, 2),
                    TextAlignment = TextAlignment.MiddleLeft
                });
            }
            table.Rows.Add(headerRow);

            int idx = 0;
            foreach (var satir in satirlar)
            {
                var row = new XRTableRow
                {
                    BackColor = (idx++ % 2 == 1) ? LightBg : Color.White,
                    Font = new Font("Segoe UI", 8.5f),
                    HeightF = 23
                };
                for (int i = 0; i < satir.Length; i++)
                {
                    row.Cells.Add(new XRTableCell
                    {
                        Text = satir[i] ?? "-",
                        WidthF = genislikler[i],
                        Padding = new PaddingInfo(6, 4, 2, 2),
                        TextAlignment = TextAlignment.MiddleLeft
                    });
                }
                table.Rows.Add(row);
            }

            table.EndInit();
            DetayBand.Controls.Add(table);
            return y + 28 + (satirlar.Count * 23) + 14;
        }
    }

    // PDF Raporlama (XtraReport): Üye profili ve resmi üyelik sözleşmesini PDF olarak ürettiğimiz sınıf.
    public class UyeProfilRaporu : FitPulseRaporBase
    {
        // Kişisel bilgileri, üyelik geçmişi tablosunu ve imza alanlarını sayfaya yerleştirdiğimiz kısım.
        public UyeProfilRaporu(Uye uye)
            : base("ÜYE PROFİL VE ÜYELİK SÖZLEŞMESİ", $"Üye Kodu: {uye.UyeKodu} | {uye.AdSoyad}")
        {
            float y = 12;
            y = BolumBasligiEkle(y, "1. Kişisel ve İletişim Bilgileri");
            y = BilgiSatiriEkle(y, "Ad Soyad:", uye.AdSoyad, "Üye Kodu:", uye.UyeKodu);
            y = BilgiSatiriEkle(y, "TC Kimlik No:", uye.TcKimlikNo, "Doğum Tarihi / Yaş:", $"{uye.DogumTarihi:dd.MM.yyyy} ({uye.Yas})");
            y = BilgiSatiriEkle(y, "Telefon:", uye.Telefon, "E-Posta:", uye.Eposta);
            y = BilgiSatiriEkle(y, "Kan Grubu:", uye.KanGrubu, "Fitness Hedefi:", uye.Hedef.ToString());
            y = BilgiSatiriEkle(y, "Sağlık Notu:", uye.SaglikNotu, "Acil İletişim:", $"{uye.AcilDurumKisisi} ({uye.AcilDurumTelefonu})");

            y += 10;
            y = BolumBasligiEkle(y, "2. Üyelik Geçmişi");
            var uyelikSatirlar = uye.Uyelikler.OrderByDescending(u => u.BaslangicTarihi).Select(u => new[]
            {
                u.Paket?.PaketAdi ?? "-",
                u.BaslangicTarihi.ToString("dd.MM.yyyy"),
                u.BitisTarihi.ToString("dd.MM.yyyy"),
                $"{u.NetTutar:N2} ₺",
                u.Durum.ToString()
            }).ToList();

            if (!uyelikSatirlar.Any())
                uyelikSatirlar.Add(new[] { "Kayıtlı üyelik yok", "-", "-", "-", "-" });

            y = TabloEkle(y,
                new[] { "Paket Adı", "Başlangıç", "Bitiş", "Net Tutar", "Durum" },
                uyelikSatirlar,
                new float[] { 230, 115, 115, 140, 137 });

            y = BolumBasligiEkle(y, "3. Spor Salonu Kullanım ve Sağlık Beyanı");
            DetayBand.Controls.Add(new XRLabel
            {
                Text = "Yukarıda bilgileri yer alan üye, spor salonu kurallarına uymayı, sağlık durumundaki değişiklikleri yönetime bildirmeyi ve üyelik dondurma/yenileme politikalarını kabul ettiğini beyan eder.",
                BoundsF = new RectangleF(4, y, 725, 48),
                Multiline = true,
                Font = new Font("Segoe UI", 9f)
            });
            y += 70;

            DetayBand.Controls.Add(new XRLabel { Text = "Üye İmza: _______________________", BoundsF = new RectangleF(30, y, 280, 22), Font = new Font("Segoe UI Semibold", 9.5f) });
            DetayBand.Controls.Add(new XRLabel { Text = "Salon Yetkilisi İmza: _______________________", BoundsF = new RectangleF(400, y, 310, 22), Font = new Font("Segoe UI Semibold", 9.5f) });
            DetayBand.HeightF = y + 40;
        }
    }

    // PDF Raporlama (XtraReport): Ödeme makbuzunu PDF olarak ürettiğimiz sınıf.
    public class OdemeMakbuzuRaporu : FitPulseRaporBase
    {
        // Tahsilat detaylarını, vurgulu toplam tutar kutusunu ve kaşe-imza alanını çizdiğimiz kısım.
        public OdemeMakbuzuRaporu(Odeme odeme)
            : base("RESMİ TAHSİLAT MAKBUZU", $"Makbuz No: {odeme.MakbuzNo}")
        {
            float y = 14;
            y = BolumBasligiEkle(y, "Tahsilat ve Fatura Detayları");
            y = BilgiSatiriEkle(y, "Makbuz No:", odeme.MakbuzNo, "Ödeme Tarihi:", odeme.OdemeTarihi.ToString("dd.MM.yyyy HH:mm"));
            y = BilgiSatiriEkle(y, "Üye Ad Soyad:", odeme.Uye?.AdSoyad, "Üye Kodu:", odeme.Uye?.UyeKodu);
            y = BilgiSatiriEkle(y, "Ödeme Yöntemi:", odeme.OdemeYontemi.ToString(), "Tahsil Eden:", odeme.Personel?.AdSoyad ?? "Sistem");
            y = BilgiSatiriEkle(y, "İlgili Paket:", odeme.Uyelik?.Paket?.PaketAdi ?? "Ek Hizmet / PT", "Açıklama:", odeme.Aciklama);

            y += 14;
            var tutarKutu = new XRLabel
            {
                Text = $"TAHSİL EDİLEN TOPLAM TUTAR:  {odeme.Tutar:N2} ₺",
                BoundsF = new RectangleF(0, y, 737, 46),
                BackColor = Color.FromArgb(236, 253, 245),
                ForeColor = Color.FromArgb(6, 95, 70),
                BorderColor = Color.FromArgb(16, 185, 129),
                Borders = BorderSide.All,
                Font = new Font("Segoe UI Bold", 14f),
                TextAlignment = TextAlignment.MiddleCenter
            };
            DetayBand.Controls.Add(tutarKutu);
            y += 80;

            DetayBand.Controls.Add(new XRLabel { Text = "Ödeyen İmza: _____________________", BoundsF = new RectangleF(30, y, 270, 22), Font = new Font("Segoe UI Semibold", 9.5f) });
            DetayBand.Controls.Add(new XRLabel { Text = "Tahsil Eden Kaşe / İmza: _____________________", BoundsF = new RectangleF(390, y, 330, 22), Font = new Font("Segoe UI Semibold", 9.5f) });
            DetayBand.HeightF = y + 40;
        }
    }

    // PDF Raporlama (XtraReport): Salonun aylık finansal ve operasyonel özetini PDF olarak çıkardığımız sınıf.
    public class AylikFinansRaporu : FitPulseRaporBase
    {
        // Temel KPI özetini, 6 aylık gelir dağılımını, paket sayılarını ve son 15 ödemeyi rapora eklediğimiz kısım.
        public AylikFinansRaporu(DashboardOzetDto ozet, List<Odeme> sonOdemeler)
            : base("AYLIK FİNANSAL VE OPERASYONEL ÖZET RAPORU", "Yönetim Kurulu ve İşletme Performans Çıktısı")
        {
            float y = 12;
            y = BolumBasligiEkle(y, "1. Temel İşletme Göstergeleri (KPI)");
            y = BilgiSatiriEkle(y, "Toplam Üye Sayısı:", ozet.ToplamUyeSayisi.ToString(), "Aktif Üyelik:", ozet.AktifUyelikSayisi.ToString());
            y = BilgiSatiriEkle(y, "Dondurulmuş Üyelik:", ozet.DondurulmusUyelikSayisi.ToString(), "10 Günde Bitecek:", ozet.YaklasanBitimSayisi.ToString());
            y = BilgiSatiriEkle(y, "Bu Ayki Gelir:", $"{ozet.BuAykiGelir:N2} ₺", "Genel Toplam Gelir:", $"{ozet.ToplamGelir:N2} ₺");
            y = BilgiSatiriEkle(y, "Bugünkü Giriş:", ozet.BugunkuGirisSayisi.ToString(), "Anlık Doluluk:", $"%{ozet.SalonDolulukOrani:N1}");

            y += 8;
            y = BolumBasligiEkle(y, "2. Son 6 Aylık Gelir Dağılımı");
            y = TabloEkle(y,
                new[] { "Dönem (Ay)", "Tahsilat Tutarı" },
                ozet.AylikGelirler.Select(a => new[] { a.AyEtiketi, $"{a.Tutar:N2} ₺" }).ToList(),
                new float[] { 420, 317 });

            y = BolumBasligiEkle(y, "3. Üyelik Paketi Dağılımı");
            y = TabloEkle(y,
                new[] { "Paket Adı", "Kayıtlı Üye Sayısı" },
                ozet.PaketDagilimi.Select(p => new[] { p.PaketAdi, p.UyeSayisi.ToString() }).ToList(),
                new float[] { 480, 257 });

            y = BolumBasligiEkle(y, "4. Son 15 Tahsilat Hareketi");
            y = TabloEkle(y,
                new[] { "Makbuz No", "Tarih", "Üye", "Yöntem", "Tutar" },
                sonOdemeler.Take(15).Select(o => new[]
                {
                    o.MakbuzNo,
                    o.OdemeTarihi.ToString("dd.MM.yyyy"),
                    o.Uye?.AdSoyad ?? "-",
                    o.OdemeYontemi.ToString(),
                    $"{o.Tutar:N2} ₺"
                }).ToList(),
                new float[] { 125, 100, 230, 142, 140 });

            DetayBand.HeightF = y + 20;
        }
    }

    // PDF Raporlama (XtraReport): Üyenin vücut ölçümlerini, ML.NET risk analizini ve AI Koç programını tek karnede sunan sınıf.
    public class GelisimVeAiRaporu : FitPulseRaporBase
    {
        // Bağlılık riski özetini, BKİ ölçüm tablosunu ve son üretilen yapay zeka programını PDF'e yazdığımız kısım.
        public GelisimVeAiRaporu(Uye uye, UyeChurnTahminDto churn)
            : base("VÜCUT GELİŞİM VE YAPAY ZEKA KOÇ KARNESİ", $"Üye: {uye.AdSoyad} ({uye.UyeKodu}) | Hedef: {uye.Hedef}")
        {
            float y = 12;
            y = BolumBasligiEkle(y, "1. Üye Özeti & ML.NET Bağlılık Analizi");
            y = BilgiSatiriEkle(y, "Ad Soyad:", uye.AdSoyad, "Yaş / Cinsiyet:", $"{uye.Yas} / {uye.Cinsiyet}");
            y = BilgiSatiriEkle(y, "Fitness Hedefi:", uye.Hedef.ToString(), "Sağlık Notu:", uye.SaglikNotu);
            if (churn != null)
            {
                y = BilgiSatiriEkle(y, "ML.NET Kayıp Riski:", $"%{churn.RiskYuzdesi:N1} ({churn.RiskSeviyesiMetin})", "Son 30 Gün Giriş:", $"{churn.Son30GunGiris} gün");
                y = BilgiSatiriEkle(y, "AI Aksiyon Önerisi:", churn.OnerilenAksiyon);
            }

            y += 8;
            y = BolumBasligiEkle(y, "2. Vücut Ölçüm Geçmişi");
            var olcumSatirlar = uye.VucutOlcumleri.OrderByDescending(v => v.OlcumTarihi).Select(v => new[]
            {
                v.OlcumTarihi.ToString("dd.MM.yyyy"),
                $"{v.BoyCm:N0} cm",
                $"{v.KiloKg:N1} kg",
                $"%{v.YagOrani:N1}",
                $"{v.KasKutlesiKg:N1} kg",
                $"{v.Bki:N2} ({v.BkiKategori})",
                $"{v.Bmr:N0} kcal"
            }).ToList();

            if (!olcumSatirlar.Any())
                olcumSatirlar.Add(new[] { "Ölçüm yok", "-", "-", "-", "-", "-", "-" });

            y = TabloEkle(y,
                new[] { "Tarih", "Boy", "Kilo", "Yağ %", "Kas", "BKİ / Durum", "BMR" },
                olcumSatirlar,
                new float[] { 90, 75, 85, 75, 85, 217, 110 });

            y = BolumBasligiEkle(y, "3. Yapay Zeka Tarafından Üretilen Son Program");
            var sonAi = uye.AiProgramKayitlari.OrderByDescending(a => a.OlusturmaTarihi).FirstOrDefault();
            string aiMetin = sonAi != null
                ? $"[{sonAi.SaglayiciAdi} — {sonAi.OlusturmaTarihi:dd.MM.yyyy HH:mm}]\r\n\r\n{sonAi.UretilenIcerik}"
                : "Bu üye için henüz Yapay Zeka Merkezi'nden antrenman/beslenme programı üretilmemiştir.";

            var lblAi = new XRLabel
            {
                Text = aiMetin,
                BoundsF = new RectangleF(4, y, 728, 340),
                Multiline = true,
                CanGrow = true,
                Font = new Font("Segoe UI", 9f),
                Borders = BorderSide.All,
                BorderColor = Color.LightGray,
                Padding = new PaddingInfo(8, 8, 8, 8)
            };
            DetayBand.Controls.Add(lblAi);
            DetayBand.HeightF = y + 360;
        }
    }
}
