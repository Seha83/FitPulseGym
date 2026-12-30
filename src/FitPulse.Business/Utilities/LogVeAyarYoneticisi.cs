using System;
using System.IO;
using FitPulse.DataAccess.Context;
using FitPulse.Entities.DTOs;
using Newtonsoft.Json;

namespace FitPulse.Business.Utilities
{
    // Uygulamadaki bilgi ve hata olaylarını günlük log dosyalarına yazan yardımcı sınıftır.
    public static class LogYoneticisi
    {
        // Aynı anda birden fazla iş parçacığının log dosyasına yazmasını önleyen kilit nesnesidir.
        private static readonly object _kilit = new object();

        // Bilgi seviyesindeki olayları günlük log dosyasına kaydeder.
        public static void BilgiYaz(string kaynak, string mesaj) => Yaz("INFO", kaynak, mesaj);

        // Oluşan istisna nesnesinin ana ve iç hata mesajlarını hata seviyesinde loglar.
        public static void HataYaz(string kaynak, Exception ex)
        {
            Yaz("ERROR", kaynak, $"{ex?.Message} | {ex?.InnerException?.Message}");
        }

        // Belirtilen seviye, kaynak ve mesajı tarih damgasıyla günlük log dosyasına ekler.
        private static void Yaz(string seviye, string kaynak, string mesaj)
        {
            // Dosya yazma hatasının uygulamayı durdurmaması için işlemi güvenli blokta çalıştırır.
            try
            {
                // Dosya erişim çakışmasını önlemek için yazma işlemini kilit altında gerçekleştirir.
                lock (_kilit)
                {
                    var dosya = Path.Combine(AppPaths.LogsDirectory, $"fitpulse-{DateTime.Today:yyyyMMdd}.log");
                    var satir = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{seviye}] [{kaynak}] {mesaj}{Environment.NewLine}";
                    File.AppendAllText(dosya, satir);
                }
            }
            // Log yazarken oluşan disk veya izin hatalarını uygulamanın akışını bozmamak için yoksayar.
            catch
            {
            }
        }
    }

    // Yapay zeka API anahtarlarını ve yerel uygulama ayarlarını JSON dosyasında saklayan sınıftır.
    public static class AyarYoneticisi
    {
        // Yerel ayar dosyasını okuyarak yapay zeka ayar nesnesini döndürür.
        public static AiAyarlariDto Yukle()
        {
            // Dosya okuma ve dönüştürme sırasında oluşabilecek hataları kontrollü biçimde yakalar.
            try
            {
                // Ayar dosyası henüz oluşturulmamışsa varsayılan boş ayar nesnesi döndürür.
                if (!File.Exists(AppPaths.AiSettingsFilePath))
                    return new AiAyarlariDto();

                // JSON metnini okuyup ayar nesnesine dönüştürür ve boşsa varsayılan ayar döndürür.
                var json = File.ReadAllText(AppPaths.AiSettingsFilePath);
                return JsonConvert.DeserializeObject<AiAyarlariDto>(json) ?? new AiAyarlariDto();
            }
            // Okuma sırasında hata oluşursa olayı loglar ve varsayılan ayarlarla devam eder.
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AyarYoneticisi), ex);
                return new AiAyarlariDto();
            }
        }

        // Verilen yapay zeka ayar nesnesini okunaklı JSON biçiminde yerel dosyaya kaydeder.
        public static void Kaydet(AiAyarlariDto ayarlar)
        {
            // Ayarları girintili JSON metnine çevirip hedef dosyaya yazar.
            var json = JsonConvert.SerializeObject(ayarlar ?? new AiAyarlariDto(), Formatting.Indented);
            File.WriteAllText(AppPaths.AiSettingsFilePath, json);
        }
    }

    // SQLite veritabanı dosyasının yedeklenmesi ve geri yüklenmesini yöneten sınıftır.
    public static class VeritabaniYedekYoneticisi
    {
        // Mevcut veritabanı dosyasının bir kopyasını belirtilen veya varsayılan yedek konumuna alır.
        public static string YedekAl(string hedefDosya = null)
        {
            // Veritabanı dosyası diskte yoksa dosya bulunamadı hatası fırlatır.
            if (!File.Exists(AppPaths.DatabaseFilePath))
                throw new FileNotFoundException("Veritabanı dosyası henüz oluşturulmamış.");

            // Hedef yol verilmemişse zaman damgalı otomatik bir yedek dosya yolu oluşturur.
            var hedef = string.IsNullOrWhiteSpace(hedefDosya)
                ? Path.Combine(AppPaths.BackupDirectory, $"fitpulse_yedek_{DateTime.Now:yyyyMMdd_HHmmss}.db")
                : hedefDosya;

            // Veritabanı dosyasını hedef konuma kopyalar ve işlemi loglar.
            File.Copy(AppPaths.DatabaseFilePath, hedef, true);
            LogYoneticisi.BilgiYaz(nameof(VeritabaniYedekYoneticisi), $"Yedek alındı: {hedef}");
            return hedef;
        }

        // Seçilen yedek dosyasını aktif veritabanı dosyasının üzerine yazarak verileri geri yükler.
        public static void YedektenGeriYukle(string kaynakDosya)
        {
            // Kaynak yedek dosyası geçersizse veya diskte yoksa hata fırlatır.
            if (string.IsNullOrWhiteSpace(kaynakDosya) || !File.Exists(kaynakDosya))
                throw new FileNotFoundException("Seçilen yedek dosyası bulunamadı.");

            // Yedek dosyasını aktif veritabanı konumuna kopyalar ve geri yükleme bilgisini loglar.
            File.Copy(kaynakDosya, AppPaths.DatabaseFilePath, true);
            LogYoneticisi.BilgiYaz(nameof(VeritabaniYedekYoneticisi), $"Yedek geri yüklendi: {kaynakDosya}");
        }
    }
}
