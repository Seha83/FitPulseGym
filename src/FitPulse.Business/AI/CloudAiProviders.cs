using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using FitPulse.Business.Abstract;
using FitPulse.Business.Concrete;
using FitPulse.Business.Exceptions;
using FitPulse.Business.Utilities;
using FitPulse.DataAccess.Context;
using FitPulse.Entities.Concrete;
using FitPulse.Entities.DTOs;
using FitPulse.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FitPulse.Business.AI
{
    // OOP - Çok Biçimlilik: Google Gemini API ile bulut üzerinden yanıt üreten sağlayıcı sınıfı.
    public class GeminiAiProvider : IAiProvider
    {
        private readonly string _apiKey;
        private readonly string _model;

        public GeminiAiProvider(string apiKey, string model = "gemini-2.0-flash")
        {
            _apiKey = apiKey;
            _model = string.IsNullOrWhiteSpace(model) ? "gemini-2.0-flash" : model.Trim();
        }

        public string SaglayiciAdi => $"Google Gemini ({_model})";

        // Gemini API'ye isteği gönderip üretilen metni çektiğimiz metot.
        public async Task<string> YanitUretAsync(string sistemTalimati, string kullaniciIstegi)
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
                throw new AiServisException("Google Gemini API anahtarı tanımlı değil.");

            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={Uri.EscapeDataString(_apiKey)}";

            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[]
                        {
                            new { text = $"{sistemTalimati}\n\n---\n\n{kullaniciIstegi}" }
                        }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.7,
                    maxOutputTokens = 1400
                }
            };

            using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(35) })
            {
                var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
                var response = await client.PostAsync(url, content).ConfigureAwait(false);
                var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                    throw new AiServisException($"Gemini API hatası ({(int)response.StatusCode}): {body}");

                var json = JObject.Parse(body);
                var metin = json.SelectToken("candidates[0].content.parts[0].text")?.ToString();
                if (string.IsNullOrWhiteSpace(metin))
                    throw new AiServisException("Gemini API boş yanıt döndürdü.");

                return metin.Trim();
            }
        }
    }

    // OOP - Çok Biçimlilik: OpenAI Chat API ile bulut üzerinden yanıt üreten sağlayıcı sınıfı.
    public class OpenAiProvider : IAiProvider
    {
        private readonly string _apiKey;
        private readonly string _model;

        public OpenAiProvider(string apiKey, string model = "gpt-4o-mini")
        {
            _apiKey = apiKey;
            _model = string.IsNullOrWhiteSpace(model) ? "gpt-4o-mini" : model.Trim();
        }

        public string SaglayiciAdi => $"OpenAI ({_model})";

        // OpenAI API'ye sistem ve kullanıcı mesajını gönderip yanıt aldığımız metot.
        public async Task<string> YanitUretAsync(string sistemTalimati, string kullaniciIstegi)
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
                throw new AiServisException("OpenAI API anahtarı tanımlı değil.");

            const string url = "https://api.openai.com/v1/chat/completions";

            var payload = new
            {
                model = _model,
                temperature = 0.7,
                max_tokens = 1400,
                messages = new[]
                {
                    new { role = "system", content = sistemTalimati },
                    new { role = "user", content = kullaniciIstegi }
                }
            };

            using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(35) })
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
                var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
                var response = await client.PostAsync(url, content).ConfigureAwait(false);
                var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                    throw new AiServisException($"OpenAI API hatası ({(int)response.StatusCode}): {body}");

                var json = JObject.Parse(body);
                var metin = json.SelectToken("choices[0].message.content")?.ToString();
                if (string.IsNullOrWhiteSpace(metin))
                    throw new AiServisException("OpenAI API boş yanıt döndürdü.");

                return metin.Trim();
            }
        }
    }

    // İnternet veya API anahtarı yokken devreye giren çevrimdışı yedek yapay zeka motoru.
    public class LocalFallbackAiProvider : IAiProvider
    {
        public string SaglayiciAdi => "FitPulse Yerel Akıllı Motor (Çevrimdışı)";

        // Gelen isteğe göre çevrimdışı antrenman programı veya yönetici özeti ürettiğimiz metot.
        public Task<string> YanitUretAsync(string sistemTalimati, string kullaniciIstegi)
        {
            var metin = kullaniciIstegi ?? string.Empty;
            var sb = new StringBuilder();

            if (metin.Contains("[PROGRAM_URET]"))
            {
                // Üyenin hedefine göre haftalık antrenman planını hazırladığımız blok.
                bool kiloVerme = metin.IndexOf("KiloVerme", StringComparison.OrdinalIgnoreCase) >= 0;
                bool kas = metin.IndexOf("KasKazanimi", StringComparison.OrdinalIgnoreCase) >= 0;
                bool rehab = metin.IndexOf("Rehabilitasyon", StringComparison.OrdinalIgnoreCase) >= 0;

                sb.AppendLine("=== KİŞİSELLEŞTİRİLMİŞ FİTPULSE ANTRENMAN VE BESLENME PROGRAMI ===");
                sb.AppendLine();

                if (rehab)
                {
                    sb.AppendLine("1. HAFTALIK ANTRENMAN PLANI (Rehabilitasyon & Mobilite - 3 Gün):");
                    sb.AppendLine("  • Pazartesi: 15 dk eklem mobilite, direnç bandı aktivasyon, hafif yürüyüş (25 dk)");
                    sb.AppendLine("  • Çarşamba : Core stabilizasyon (Dead Bug, Bird-Dog, Glute Bridge 3x12), pilates esneme");
                    sb.AppendLine("  • Cuma     : Düşük dirençli fonksiyonel güçlendirme + 15 dk statik germe");
                    sb.AppendLine("  • Uyarı    : Ağrı eşiğinin üzerine çıkılmamalı, antrenör gözetiminde ilerlenmelidir.");
                }
                else if (kas)
                {
                    sb.AppendLine("1. HAFTALIK ANTRENMAN PLANI (Hipertrofi & Kuvvet - 4 Gün):");
                    sb.AppendLine("  • Pazartesi (İtiş) : Bench Press 4x8, Incline DB Press 3x10, Overhead Press 3x10, Triceps Pushdown 3x12");
                    sb.AppendLine("  • Salı (Çekiş)     : Lat Pulldown 4x10, Barbell Row 4x8, Face Pull 3x15, Barbell Curl 3x12");
                    sb.AppendLine("  • Perşembe (Bacak) : Squat 4x8, Romanian Deadlift 3x10, Leg Press 3x12, Plank 3x60 sn");
                    sb.AppendLine("  • Cumartesi (Üst)  : DB Shoulder Press 4x10, Cable Row 4x10, Lateral Raise 4x15, 15 dk hafif kardiyo");
                }
                else if (kiloVerme)
                {
                    sb.AppendLine("1. HAFTALIK ANTRENMAN PLANI (Yağ Yakımı & Metabolik Kondisyon - 4 Gün):");
                    sb.AppendLine("  • Pazartesi: Full Body Devre Antrenmanı (45 dk) + 20 dk eğimli yürüyüş");
                    sb.AppendLine("  • Çarşamba : 30 dk HIIT / Eliptik İnterval + Core (Plank, Mountain Climber, Russian Twist)");
                    sb.AppendLine("  • Cuma     : Bileşik Kuvvet (Goblet Squat, Push-Up, Row 3x12) + 20 dk bisiklet");
                    sb.AppendLine("  • Cumartesi: 45 dk düşük tempo Zone-2 kardiyo ve mobilite esneme");
                }
                else
                {
                    sb.AppendLine("1. HAFTALIK ANTRENMAN PLANI (Dengeli Form & Kondisyon - 3-4 Gün):");
                    sb.AppendLine("  • Pazartesi: Tüm Vücut Kuvvet (Squat, Chest Press, Lat Pulldown, Plank) 3x12");
                    sb.AppendLine("  • Çarşamba : 35 dk kardiyo (koşu bandı / kürek) + 15 dk core & esneme");
                    sb.AppendLine("  • Cuma     : Fonksiyonel kuvvet + grup dersi (Pilates veya Kondisyon)");
                }

                // Kalori, protein ve uyku önerilerini eklediğimiz kısım.
                sb.AppendLine();
                sb.AppendLine("2. BESLENME VE TOPARLANMA ÖNERİLERİ:");
                sb.AppendLine(kiloVerme
                    ? "  • Kalori Hedefi : Günlük BMR + aktivite ihtiyacından ~400 kcal açık oluşturun."
                    : kas
                        ? "  • Kalori Hedefi : Günlük ihtiyacın +250-300 kcal üzerinde temiz kalori fazlası alın."
                        : "  • Kalori Hedefi : Günlük bakım kalorisinde dengeli makro dağılımı uygulayın.");
                sb.AppendLine("  • Protein       : Kilo başına 1.6 - 2.0 g kaliteli protein (yumurta, tavuk, balık, yoğurt, baklagil).");
                sb.AppendLine("  • Hidrasyon     : Günde en az 2.5 - 3.0 litre su, antrenman sonrası elektrolit dengesi.");
                sb.AppendLine("  • Uyku          : Kas onarımı ve hormon dengesi için gece 7.5 - 8 saat düzenli uyku.");
                sb.AppendLine();
                sb.AppendLine("3. TAKİP ÖNERİSİ:");
                sb.AppendLine("  • 30 gün sonra FitPulse Vücut Ölçüm modülünde yeniden BKİ ve yağ oranı analizi yapılmalıdır.");
            }
            else
            {
                // Yönetici soruları için güncel salon verilerinden aksiyon özeti çıkardığımız blok.
                sb.AppendLine("=== FİTPULSE YÖNETİCİ ANALİZ YANITI ===");
                sb.AppendLine();
                sb.AppendLine("Güncel veritabanı metriklerine göre öne çıkan tespitler ve aksiyon önerileri:");
                sb.AppendLine();

                var satirlar = metin.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var s in satirlar.Where(x => x.StartsWith("- ")))
                {
                    sb.AppendLine("  • " + s.Substring(2));
                }

                sb.AppendLine();
                sb.AppendLine("Önerilen Yönetici Aksiyonları:");
                sb.AppendLine("  1. Süresi 10 gün içinde dolacak üyelere otomatik yenileme hatırlatması ve %10 erken yenileme teklifi iletin.");
                sb.AppendLine("  2. ML.NET Kayıp Riski (Churn) listesinde Kritik/Yüksek görünen üyelere ücretsiz 1 PT değerlendirme seansı tanımlayın.");
                sb.AppendLine("  3. En popüler grup ders saatlerine ek seans açarak salon bağlılığını ve yenileme oranını artırın.");
            }

            return Task.FromResult(sb.ToString());
        }
    }

    // Yapay Zeka Koçluk: Üyelere kişisel program üreten ve yönetici sorularını yanıtlayan servis.
    public class AiCoachService : IAiCoachService
    {
        private readonly IDashboardService _dashboardService;
        private readonly IChurnPredictionService _churnService;

        public AiCoachService(IDashboardService dashboardService = null, IChurnPredictionService churnService = null)
        {
            _dashboardService = dashboardService ?? new DashboardService();
            _churnService = churnService ?? new MlNetChurnService();
        }

        // Ayarlara göre Gemini, OpenAI veya yerel motoru seçtiğimiz yardımcı metot.
        private IAiProvider AktifSaglayiciOlustur(AiAyarlariDto ayarlar, out bool hariciApiHazir)
        {
            if (ayarlar.AktifSaglayici == AiSaglayiciTipi.GoogleGemini && !string.IsNullOrWhiteSpace(ayarlar.GeminiApiKey))
            {
                hariciApiHazir = true;
                return new GeminiAiProvider(ayarlar.GeminiApiKey, ayarlar.GeminiModel);
            }
            if (ayarlar.AktifSaglayici == AiSaglayiciTipi.OpenAi && !string.IsNullOrWhiteSpace(ayarlar.OpenAiApiKey))
            {
                hariciApiHazir = true;
                return new OpenAiProvider(ayarlar.OpenAiApiKey, ayarlar.OpenAiModel);
            }

            hariciApiHazir = false;
            return new LocalFallbackAiProvider();
        }

        // Üyenin ölçüm, hedef ve sağlık bilgilerine göre kişisel spor programı ürettiğimiz metot.
        public async Task<AiYanitDto> KisiselProgramUretAsync(int uyeId, AiProgramTipi programTipi, string ekNotlar = "")
        {
            Uye uye;
            VucutOlcumu sonOlcum;
            int son30Giris;

            // Üyenin profil, son vücut ölçümü ve katılım verilerini çektiğimiz kısım.
            using (var db = new GymDbContext())
            {
                uye = db.Uyeler
                    .Include(u => u.VucutOlcumleri)
                    .Include(u => u.GirisCikisKayitlari)
                    .FirstOrDefault(u => u.Id == uyeId);

                if (uye == null)
                    return new AiYanitDto { BasariliMi = false, Icerik = "Seçilen üye bulunamadı." };

                sonOlcum = uye.VucutOlcumleri.OrderByDescending(v => v.OlcumTarihi).FirstOrDefault();
                son30Giris = uye.GirisCikisKayitlari.Count(g => g.GirisZamani >= DateTime.Today.AddDays(-30));
            }

            // Yapay zekaya gönderilecek üye bilgilerini ve prompt metnini hazırladığımız blok.
            var sistem = "Sen FitPulse Spor Salonu'nun deneyimli spor fizyoloğu ve sertifikalı kişisel antrenörüsün. " +
                         "Yanıtlarını düzenli, uygulanabilir, Türkçe ve sağlık notlarına dikkat ederek oluştur.";

            var istek = new StringBuilder();
            istek.AppendLine("[PROGRAM_URET]");
            istek.AppendLine($"İstenen Program Tipi: {programTipi}");
            istek.AppendLine($"Üye: {uye.AdSoyad} | Yaş: {uye.Yas} | Cinsiyet: {uye.Cinsiyet}");
            istek.AppendLine($"Fitness Hedefi: {uye.Hedef}");
            istek.AppendLine($"Sağlık Notu: {(string.IsNullOrWhiteSpace(uye.SaglikNotu) ? "Bilinen rahatsızlık yok" : uye.SaglikNotu)}");
            istek.AppendLine($"Son 30 Günlük Salon Katılımı: {son30Giris} gün");

            if (sonOlcum != null)
            {
                istek.AppendLine($"Son Vücut Ölçümü ({sonOlcum.OlcumTarihi:dd.MM.yyyy}): Boy {sonOlcum.BoyCm} cm, Kilo {sonOlcum.KiloKg} kg, " +
                                 $"Yağ %{sonOlcum.YagOrani}, Kas {sonOlcum.KasKutlesiKg} kg, BKİ {sonOlcum.Bki} ({sonOlcum.BkiKategori}), BMR {sonOlcum.Bmr} kcal");
            }
            if (!string.IsNullOrWhiteSpace(ekNotlar))
                istek.AppendLine($"Antrenör / Üye Ek Notu: {ekNotlar}");

            var yanit = await GuvenliCagirAsync(sistem, istek.ToString()).ConfigureAwait(false);

            // Üretilen programı üyenin geçmiş kayıtlarına veritabanına kaydettiğimiz blok.
            try
            {
                using (var db = new GymDbContext())
                {
                    db.AiProgramKayitlari.Add(new AiProgramKaydi
                    {
                        UyeId = uye.Id,
                        SaglayiciAdi = yanit.SaglayiciAdi,
                        ProgramTipi = programTipi,
                        Baslik = $"{uye.AdSoyad} - {programTipi} ({DateTime.Today:dd.MM.yyyy})",
                        PromptOzeti = $"Hedef: {uye.Hedef}, Sağlık: {uye.SaglikNotu}",
                        UretilenIcerik = yanit.Icerik
                    });
                    db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AiCoachService), ex);
            }

            return yanit;
        }

        // Canlı dashboard ve ML.NET verilerini toplayıp yöneticinin sorusunu yanıtladığımız metot.
        public async Task<AiYanitDto> YoneticiSorusuSorAsync(string soru)
        {
            if (string.IsNullOrWhiteSpace(soru))
                return new AiYanitDto { BasariliMi = false, Icerik = "Lütfen bir soru yazın." };

            var ozet = _dashboardService.OzetGetir();
            var churnList = _churnService.TumUyelerIcinTahminYap();
            var kritikSayisi = churnList.Count(c => c.RiskSeviyesi == ChurnRiskSeviyesi.Kritik || c.RiskSeviyesi == ChurnRiskSeviyesi.Yuksek);
            var enPopulerPaket = ozet.PaketDagilimi.FirstOrDefault()?.PaketAdi ?? "Belirsiz";

            var sistem = "Sen FitPulse Spor Salonu işletme analisti ve yapay zeka asistanısın. " +
                         "Aşağıdaki güncel salon verilerine dayanarak yöneticiye net, veriye dayalı Türkçe cevap ver.";

            var baglam = new StringBuilder();
            baglam.AppendLine("GÜNCEL SALON METRİKLERİ:");
            baglam.AppendLine($"- Toplam Üye: {ozet.ToplamUyeSayisi} | Aktif Üyelik: {ozet.AktifUyelikSayisi} | Dondurulmuş: {ozet.DondurulmusUyelikSayisi}");
            baglam.AppendLine($"- Bu Ayki Gelir: {ozet.BuAykiGelir:N2} ₺ | Toplam Gelir: {ozet.ToplamGelir:N2} ₺");
            baglam.AppendLine($"- Bugünkü Salon Girişi: {ozet.BugunkuGirisSayisi} | Şu An Salonda: {ozet.SuAnSalondaSayisi} üye");
            baglam.AppendLine($"- 10 Gün İçinde Bitecek Üyelik: {ozet.YaklasanBitimSayisi}");
            baglam.AppendLine($"- ML.NET Yüksek/Kritik Kayıp Riskli Üye Sayısı: {kritikSayisi}");
            baglam.AppendLine($"- En Çok Tercih Edilen Paket: {enPopulerPaket}");
            baglam.AppendLine();
            baglam.AppendLine($"YÖNETİCİ SORUSU: {soru}");

            return await GuvenliCagirAsync(sistem, baglam.ToString()).ConfigureAwait(false);
        }

        // Seçili yapay zeka sağlayıcısının çalışıp çalışmadığını test ettiğimiz metot.
        public async Task<IslemSonucu<string>> BaglantiTestiAsync(AiAyarlariDto ayarlar)
        {
            try
            {
                var provider = AktifSaglayiciOlustur(ayarlar, out bool harici);
                var sonuc = await provider.YanitUretAsync(
                    "Kısa test yanıtı ver.",
                    "Merhaba, FitPulse bağlantı testi. Tek cümle Türkçe yanıt ver.").ConfigureAwait(false);

                string not = harici
                    ? $"Bağlantı başarılı ({provider.SaglayiciAdi}): {sonuc}"
                    : $"Yerel akıllı motor etkin ({provider.SaglayiciAdi}). Bulut API için Ayarlar'dan API anahtarı girebilirsiniz.";
                return IslemSonucu<string>.Basarili(sonuc, not);
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AiCoachService), ex);
                return IslemSonucu<string>.Hatali("Bağlantı başarısız: " + ex.Message);
            }
        }

        // Daha önce üretilmiş yapay zeka programlarını veritabanından listelediğimiz metot.
        public List<AiProgramKaydi> GecmisProgramlariGetir(int? uyeId = null)
        {
            using (var db = new GymDbContext())
            {
                IQueryable<AiProgramKaydi> q = db.AiProgramKayitlari.Include(a => a.Uye);
                if (uyeId.HasValue) q = q.Where(a => a.UyeId == uyeId.Value);
                return q.OrderByDescending(a => a.OlusturmaTarihi).ToList();
            }
        }

        // Bulut API hata verirse otomatik yerel motora düşerek kesintisiz yanıt ürettiğimiz metot.
        private async Task<AiYanitDto> GuvenliCagirAsync(string sistem, string istek)
        {
            var ayarlar = AyarYoneticisi.Yukle();
            var saglayici = AktifSaglayiciOlustur(ayarlar, out bool hariciApiHazir);

            if (hariciApiHazir)
            {
                try
                {
                    var cevap = await saglayici.YanitUretAsync(sistem, istek).ConfigureAwait(false);
                    return new AiYanitDto
                    {
                        BasariliMi = true,
                        SaglayiciAdi = saglayici.SaglayiciAdi,
                        YedekMotorKullanildiMi = false,
                        Icerik = cevap,
                        BilgiNotu = $"{saglayici.SaglayiciAdi} üzerinden canlı yanıt üretildi."
                    };
                }
                catch (Exception ex)
                {
                    LogYoneticisi.HataYaz(nameof(AiCoachService), ex);
                    var yedek = new LocalFallbackAiProvider();
                    var yedekCevap = await yedek.YanitUretAsync(sistem, istek).ConfigureAwait(false);
                    return new AiYanitDto
                    {
                        BasariliMi = true,
                        SaglayiciAdi = yedek.SaglayiciAdi,
                        YedekMotorKullanildiMi = true,
                        Icerik = yedekCevap,
                        BilgiNotu = $"Bulut API erişilemedi ({ex.Message}). Yerel Akıllı Motor ile kesintisiz yanıt üretildi."
                    };
                }
            }

            var yerelCevap = await saglayici.YanitUretAsync(sistem, istek).ConfigureAwait(false);
            return new AiYanitDto
            {
                BasariliMi = true,
                SaglayiciAdi = saglayici.SaglayiciAdi,
                YedekMotorKullanildiMi = true,
                Icerik = yerelCevap,
                BilgiNotu = "Yerel Akıllı Motor kullanıldı. Canlı Gemini/OpenAI yanıtı için Ayarlar ekranından API anahtarı ekleyebilirsiniz."
            };
        }
    }
}
