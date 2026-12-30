using System;
using System.IO;
using FitPulse.DataAccess.Context;
using FitPulse.Entities.DTOs;
using Newtonsoft.Json;

namespace FitPulse.Business.Utilities
{
    // Uygulamadaki bilgi ve hata kayıtlarını günlük log dosyasına yazan yardımcı sınıf.
    public static class LogYoneticisi
    {
        private static readonly object _kilit = new object();

        public static void BilgiYaz(string kaynak, string mesaj) => Yaz("INFO", kaynak, mesaj);

        public static void HataYaz(string kaynak, Exception ex)
        {
            Yaz("ERROR", kaynak, $"{ex?.Message} | {ex?.InnerException?.Message}");
        }

        // Bilgi ve hata satırlarını günün log dosyasına kilitli (thread-safe) şekilde yazdığımız metot.
        private static void Yaz(string seviye, string kaynak, string mesaj)
        {
            try
            {
                lock (_kilit)
                {
                    var dosya = Path.Combine(AppPaths.LogsDirectory, $"fitpulse-{DateTime.Today:yyyyMMdd}.log");
                    var satir = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{seviye}] [{kaynak}] {mesaj}{Environment.NewLine}";
                    File.AppendAllText(dosya, satir);
                }
            }
            catch
            {
            }
        }
    }

    // Yapay zeka API anahtarları ve tema ayarlarını yerel JSON dosyasında saklayan sınıf.
    public static class AyarYoneticisi
    {
        // Kayıtlı yapay zeka ve tema ayarlarını yerel JSON dosyasından okuduğumuz metot.
        public static AiAyarlariDto Yukle()
        {
            try
            {
                if (!File.Exists(AppPaths.AiSettingsFilePath))
                    return new AiAyarlariDto();

                var json = File.ReadAllText(AppPaths.AiSettingsFilePath);
                return JsonConvert.DeserializeObject<AiAyarlariDto>(json) ?? new AiAyarlariDto();
            }
            catch (Exception ex)
            {
                LogYoneticisi.HataYaz(nameof(AyarYoneticisi), ex);
                return new AiAyarlariDto();
            }
        }

        // Güncel ayarları yerel JSON dosyasına kaydettiğimiz metot.
        public static void Kaydet(AiAyarlariDto ayarlar)
        {
            var json = JsonConvert.SerializeObject(ayarlar ?? new AiAyarlariDto(), Formatting.Indented);
            File.WriteAllText(AppPaths.AiSettingsFilePath, json);
        }
    }

    // SQLite veritabanının yedeğini alma ve yedekten geri yükleme işlemlerini yapan sınıf.
    public static class VeritabaniYedekYoneticisi
    {
        // Mevcut veritabanı dosyasını tarih damgalı yedek dosyasına kopyaladığımız metot.
        public static string YedekAl(string hedefDosya = null)
        {
            if (!File.Exists(AppPaths.DatabaseFilePath))
                throw new FileNotFoundException("Veritabanı dosyası henüz oluşturulmamış.");

            var hedef = string.IsNullOrWhiteSpace(hedefDosya)
                ? Path.Combine(AppPaths.BackupDirectory, $"fitpulse_yedek_{DateTime.Now:yyyyMMdd_HHmmss}.db")
                : hedefDosya;

            File.Copy(AppPaths.DatabaseFilePath, hedef, true);
            LogYoneticisi.BilgiYaz(nameof(VeritabaniYedekYoneticisi), $"Yedek alındı: {hedef}");
            return hedef;
        }

        // Seçilen yedek dosyasını aktif veritabanının üzerine geri yüklediğimiz metot.
        public static void YedektenGeriYukle(string kaynakDosya)
        {
            if (string.IsNullOrWhiteSpace(kaynakDosya) || !File.Exists(kaynakDosya))
                throw new FileNotFoundException("Seçilen yedek dosyası bulunamadı.");

            File.Copy(kaynakDosya, AppPaths.DatabaseFilePath, true);
            LogYoneticisi.BilgiYaz(nameof(VeritabaniYedekYoneticisi), $"Yedek geri yüklendi: {kaynakDosya}");
        }
    }
}
