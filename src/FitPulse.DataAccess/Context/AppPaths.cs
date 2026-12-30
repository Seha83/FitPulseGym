using System;
using System.IO;

namespace FitPulse.DataAccess.Context
{
    // Uygulamanın veritabanı, yedek, model, log ve rapor klasör yollarını tek merkezden yöneten yardımcı sınıftır.
    public static class AppPaths
    {
        // Kullanıcının yerel uygulama verileri altında FitPulseGym ana veri klasörünü oluşturup yolunu döner.
        public static string BaseDataDirectory
        {
            get
            {
                var root = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "FitPulseGym");
                Directory.CreateDirectory(root);
                return root;
            }
        }

        // SQLite veritabanı dosyasının tam dosya yolunu verir.
        public static string DatabaseFilePath => Path.Combine(BaseDataDirectory, "fitpulse.db");

        // Veritabanı yedeklerinin saklanacağı klasörü oluşturup yolunu döner.
        public static string BackupDirectory
        {
            get
            {
                var dir = Path.Combine(BaseDataDirectory, "backups");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        // Eğitilen makine öğrenmesi modellerinin kaydedileceği klasörü oluşturup yolunu döner.
        public static string ModelsDirectory
        {
            get
            {
                var dir = Path.Combine(BaseDataDirectory, "models");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        // Uygulama çalışma ve hata günlüklerinin tutulacağı klasörü oluşturup yolunu döner.
        public static string LogsDirectory
        {
            get
            {
                var dir = Path.Combine(BaseDataDirectory, "logs");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        // Dışa aktarılan PDF ve rapor dosyalarının kaydedileceği klasörü oluşturup yolunu döner.
        public static string ReportsDirectory
        {
            get
            {
                var dir = Path.Combine(BaseDataDirectory, "reports");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        // Yapay zeka ayarlarının saklandığı JSON dosyasının tam yolunu verir.
        public static string AiSettingsFilePath => Path.Combine(BaseDataDirectory, "ai-settings.json");

        // Entity Framework Core tarafından kullanılacak SQLite bağlantı dizesini oluşturur.
        public static string ConnectionString => $"Data Source={DatabaseFilePath}";
    }
}
