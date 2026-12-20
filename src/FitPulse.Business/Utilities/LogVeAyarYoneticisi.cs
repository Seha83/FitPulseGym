using System;
using System.IO;
using FitPulse.DataAccess.Context;
using FitPulse.Entities.DTOs;
using Newtonsoft.Json;

namespace FitPulse.Business.Utilities
{
    public static class LogYoneticisi
    {
        private static readonly object _kilit = new object();

        public static void BilgiYaz(string kaynak, string mesaj) => Yaz("INFO", kaynak, mesaj);

        public static void HataYaz(string kaynak, Exception ex)
        {
            Yaz("ERROR", kaynak, $"{ex?.Message} | {ex?.InnerException?.Message}");
        }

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
                // Log yazma hatası uygulamayı kesintiye uğratmamalıdır.
            }
        }
    }

    /// <summary>
    /// AI API anahtarları ve tema tercihlerini yalnızca yerel %LocalAppData% klasöründe saklar.
    /// Bu dosya kesinlikle kaynak kod deposuna (GitHub) eklenmez.
    /// </summary>
    public static class AyarYoneticisi
    {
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

        public static void Kaydet(AiAyarlariDto ayarlar)
        {
            var json = JsonConvert.SerializeObject(ayarlar ?? new AiAyarlariDto(), Formatting.Indented);
            File.WriteAllText(AppPaths.AiSettingsFilePath, json);
        }
    }

    public static class VeritabaniYedekYoneticisi
    {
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

        public static void YedektenGeriYukle(string kaynakDosya)
        {
            if (string.IsNullOrWhiteSpace(kaynakDosya) || !File.Exists(kaynakDosya))
                throw new FileNotFoundException("Seçilen yedek dosyası bulunamadı.");

            File.Copy(kaynakDosya, AppPaths.DatabaseFilePath, true);
            LogYoneticisi.BilgiYaz(nameof(VeritabaniYedekYoneticisi), $"Yedek geri yüklendi: {kaynakDosya}");
        }
    }
}
