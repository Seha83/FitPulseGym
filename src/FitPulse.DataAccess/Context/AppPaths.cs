using System;
using System.IO;

namespace FitPulse.DataAccess.Context
{
    // Veritabanı, yedek, rapor, log ve yapay zeka dosya yollarını %LocalAppData%\FitPulseGym altında yönettiğimiz sınıf.
    public static class AppPaths
    {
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

        public static string DatabaseFilePath => Path.Combine(BaseDataDirectory, "fitpulse.db");

        public static string BackupDirectory
        {
            get
            {
                var dir = Path.Combine(BaseDataDirectory, "backups");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string ModelsDirectory
        {
            get
            {
                var dir = Path.Combine(BaseDataDirectory, "models");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string LogsDirectory
        {
            get
            {
                var dir = Path.Combine(BaseDataDirectory, "logs");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string ReportsDirectory
        {
            get
            {
                var dir = Path.Combine(BaseDataDirectory, "reports");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string AiSettingsFilePath => Path.Combine(BaseDataDirectory, "ai-settings.json");

        public static string ConnectionString => $"Data Source={DatabaseFilePath}";
    }
}
