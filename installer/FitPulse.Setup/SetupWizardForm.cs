using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FitPulse.Setup
{
    // Kurulum uygulamasının başlangıç noktasını ve ekran görüntüsü alma yardımcı metodunu barındıran sınıftır.
    internal static class Program
    {
        // Masaüstü kurulum sihirbazını başlatır veya komut satırı parametresiyle önizleme görselleri üretir.
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Yakalama parametresi verilmişse kurulum adımlarının ekran görüntülerini kaydedip uygulamayı sonlandırır.
            if (args != null && args.Length >= 2 && args[0] == "--capture")
            {
                CaptureSetupScreens(args[1]);
                return;
            }

            Application.Run(new SetupWizardForm());
        }

        // Kurulum sihirbazının ilk üç adımını görünmez konumda açıp PNG görseli olarak hedef klasöre kaydeder.
        private static void CaptureSetupScreens(string dir)
        {
            Directory.CreateDirectory(dir);
            // Sihirbaz formunu ekran dışında açarak her adımın görüntüsünü çizdirir.
            using (var f = new SetupWizardForm())
            {
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-3000, -3000);
                f.ShowInTaskbar = false;
                f.Show();
                // Kurulumun ilk üç adımını sırayla ekrana yükleyip resmini alır.
                for (int step = 0; step < 3; step++)
                {
                    f.ShowStepForPreview(step);
                    Application.DoEvents();
                    // Formun anlık görüntüsünü bitmap üzerine çizip PNG dosyası olarak kaydeder.
                    using (var bmp = new Bitmap(f.Width, f.Height))
                    {
                        f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                        bmp.Save(Path.Combine(dir, $"setup_adim_{step + 1}.png"), ImageFormat.Png);
                    }
                }
                f.Close();
            }
        }
    }

    // FitPulse uygulamasını kullanıcının bilgisayarına adım adım kuran WinForms kurulum sihirbazı formudur.
    public class SetupWizardForm : Form
    {
        // Kurulum adımını, arayüz kontrollerini ve kurulan program dosyasının yolunu tutan alanları tanımlar.
        private int _step;
        private Panel _contentPanel;
        private Button _btnBack, _btnNext, _btnCancel;
        private TextBox _txtPath;
        private CheckBox _chkDesktop, _chkStartMenu, _chkLaunch;
        private ProgressBar _progress;
        private Label _lblStatus;
        private string _installedExe;

        // Kurulum penceresinin boyut, başlık ve görünüm ayarlarını yapıp ilk adımı ekrana yükler.
        public SetupWizardForm()
        {
            Text = "FitPulse Gym Manager v2.0 — Kurulum Sihirbazı";
            ClientSize = new Size(640, 420);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9.5f);

            BuildShell();
            RenderStep(0);
        }

        // Belirtilen kurulum adımını dışarıdan önizleme amacıyla ekranda gösterir.
        public void ShowStepForPreview(int step) => RenderStep(step);

        // Kurulum sihirbazının sabit üst başlık, alt buton çubuğu ve orta içerik alanını oluşturur.
        private void BuildShell()
        {
            // Üst kısımda uygulama adı ve sürüm bilgilerini gösteren koyu renkli başlık panelini oluşturur.
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(22, 14, 22, 10)
            };

            header.Controls.Add(new Label
            {
                Text = "FITPULSE GYM MANAGER — KURULUM SİHİRBAZI",
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI Bold", 13f),
                AutoSize = true,
                Location = new Point(22, 14)
            });

            header.Controls.Add(new Label
            {
                Text = "Akıllı Spor Salonu Üyelik ve Yönetim Sistemi (Sürüm 2.0 • .NET 10 + DevExpress 26.2 + ML.NET 4)",
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 8.8f),
                AutoSize = true,
                Location = new Point(22, 44)
            });

            // Alt kısımda Geri, İleri ve İptal butonlarını taşıyan gezinme çubuğunu oluşturur.
            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 56,
                BackColor = Color.FromArgb(241, 245, 249),
                Padding = new Padding(14)
            };

            // Kurulumdan çıkmak için İptal butonunu oluşturur ve kapatma olayını bağlar.
            _btnCancel = new Button { Text = "İptal", Width = 95, Height = 32, Location = new Point(528, 12) };
            _btnCancel.Click += (s, e) => Close();

            // Bir sonraki adıma geçmek veya kurulumu başlatmak için İleri butonunu yapılandırır.
            _btnNext = new Button
            {
                Text = "İleri >",
                Width = 110,
                Height = 32,
                Location = new Point(408, 12),
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _btnNext.Click += async (s, e) => await NextClickedAsync();

            // Önceki kurulum adımına dönmek için Geri butonunu oluşturur ve tıklama olayını bağlar.
            _btnBack = new Button { Text = "< Geri", Width = 95, Height = 32, Location = new Point(304, 12), Enabled = false };
            _btnBack.Click += (s, e) => { if (_step > 0 && _step < 2) RenderStep(_step - 1); };

            footer.Controls.AddRange(new Control[] { _btnBack, _btnNext, _btnCancel });

            // Her adımda içeriği değişecek olan orta paneli oluşturup tüm panelleri forma ekler.
            _contentPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(26, 20, 26, 16) };

            Controls.Add(_contentPanel);
            Controls.Add(header);
            Controls.Add(footer);
        }

        // Seçilen adım numarasına göre orta panelin içeriğini ve alt butonların durumunu günceller.
        private void RenderStep(int step)
        {
            _step = step;
            _contentPanel.Controls.Clear();

            // İlk adımda hoş geldiniz mesajını ve uygulamanın temel özellik listesini gösterir.
            if (step == 0)
            {
                _btnBack.Enabled = false;
                _btnNext.Text = "İleri >";
                _btnNext.Enabled = true;

                _contentPanel.Controls.Add(new Label
                {
                    Text = "FitPulse Gym Manager Kurulumuna Hoş Geldiniz",
                    Font = new Font("Segoe UI Bold", 13f),
                    ForeColor = Color.FromArgb(15, 23, 42),
                    AutoSize = true,
                    Location = new Point(26, 20)
                });

                _contentPanel.Controls.Add(new Label
                {
                    Text = "Bu sihirbaz FitPulse Gym Manager masaüstü uygulamasını bilgisayarınıza kuracaktır.\n\n" +
                           "Kurulum içeriği ve teknik özellikler:\n" +
                           "  • DevExpress 26.2 WXI Modern Masaüstü Arayüzü (.NET 10 + DirectX)\n" +
                           "  • SQLite + Entity Framework Core 10 (Harici veritabanı sunucusu gerektirmez)\n" +
                           "  • Çevrimdışı ML.NET 4 FastTree Üye Kayıp Riski Tahmin Motoru\n" +
                           "  • Google Gemini / OpenAI AI Koç ve Doğal Dil Yönetici Asistanı\n" +
                           "  • DevExpress 26.2 XtraReports Resmi PDF Raporlama\n\n" +
                           "Devam etmek için 'İleri' butonuna tıklayın.",
                    Font = new Font("Segoe UI", 9.5f),
                    Size = new Size(580, 210),
                    Location = new Point(26, 62)
                });
            }
            // İkinci adımda kurulum klasörü seçimi ile masaüstü ve başlat menüsü kısayol seçeneklerini sunar.
            else if (step == 1)
            {
                _btnBack.Enabled = true;
                _btnNext.Text = "Kurulumu Başlat";
                _btnNext.Enabled = true;

                _contentPanel.Controls.Add(new Label
                {
                    Text = "Kurulum Klasörü ve Kısayol Seçenekleri",
                    Font = new Font("Segoe UI Bold", 12.5f),
                    AutoSize = true,
                    Location = new Point(26, 18)
                });

                _contentPanel.Controls.Add(new Label
                {
                    Text = "Hedef Kurulum Klasörü:",
                    Font = new Font("Segoe UI Semibold", 9.5f),
                    AutoSize = true,
                    Location = new Point(26, 60)
                });

                // Varsayılan kurulum yolunu kullanıcının yerel programlar klasörü olarak belirler.
                var defaultDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", "FitPulseGym");

                _txtPath = new TextBox
                {
                    Text = defaultDir,
                    Location = new Point(26, 86),
                    Width = 465
                };

                // Gözat butonuna tıklandığında kullanıcının hedef klasör seçebilmesi için klasör penceresini açar.
                var btnBrowse = new Button { Text = "Gözat...", Location = new Point(500, 84), Width = 88, Height = 26 };
                btnBrowse.Click += (s, e) =>
                {
                    // Klasör seçme iletişim kutusunu mevcut metin kutusu yoluyla açar.
                    using (var fbd = new FolderBrowserDialog { SelectedPath = _txtPath.Text })
                    {
                        // Kullanıcı klasör seçimini onaylarsa yeni yolu metin kutusuna yazar.
                        if (fbd.ShowDialog() == DialogResult.OK)
                            _txtPath.Text = fbd.SelectedPath;
                    }
                };

                // Masaüstü ve Başlat Menüsü kısayol onay kutularını oluşturup içerik paneline ekler.
                _chkDesktop = new CheckBox { Text = "Masaüstüne FitPulse kısayolu oluştur", Checked = true, AutoSize = true, Location = new Point(26, 134) };
                _chkStartMenu = new CheckBox { Text = "Başlat Menüsüne kısayol ekle", Checked = true, AutoSize = true, Location = new Point(26, 166) };

                _contentPanel.Controls.AddRange(new Control[] { _txtPath, btnBrowse, _chkDesktop, _chkStartMenu });
            }
            // Üçüncü adımda kurulum ilerleme çubuğunu ve anlık durum etiketini ekrana yerleştirir.
            else if (step == 2)
            {
                _btnBack.Enabled = false;
                _btnNext.Enabled = false;

                _contentPanel.Controls.Add(new Label
                {
                    Text = "FitPulse Gym Manager Kuruluyor...",
                    Font = new Font("Segoe UI Bold", 12.5f),
                    AutoSize = true,
                    Location = new Point(26, 26)
                });

                _progress = new ProgressBar { Location = new Point(26, 82), Size = new Size(565, 28), Minimum = 0, Maximum = 100, Value = 10 };
                _lblStatus = new Label { Text = "Uygulama dosyaları çıkartılıyor...", Location = new Point(26, 122), Size = new Size(565, 45) };

                _contentPanel.Controls.AddRange(new Control[] { _progress, _lblStatus });
            }
            // Son adımda kurulumun bittiğini, hazır demo giriş bilgilerini ve hemen başlatma seçeneğini gösterir.
            else if (step == 3)
            {
                _btnBack.Enabled = false;
                _btnCancel.Visible = false;
                _btnNext.Enabled = true;
                _btnNext.Text = "Bitir";

                _contentPanel.Controls.Add(new Label
                {
                    Text = "✔ Kurulum Başarıyla Tamamlandı!",
                    Font = new Font("Segoe UI Bold", 14f),
                    ForeColor = Color.FromArgb(6, 95, 70),
                    AutoSize = true,
                    Location = new Point(26, 28)
                });

                _contentPanel.Controls.Add(new Label
                {
                    Text = $"FitPulse Gym Manager başarıyla kuruldu.\nKurulum konumu: {Path.GetDirectoryName(_installedExe)}\n\n" +
                           "Hazır Demo Giriş Bilgileri:\n  • Yönetici: admin / 1234\n  • Resepsiyon: resepsiyon / 1234\n  • Antrenör: antrenor / 1234",
                    Location = new Point(26, 72),
                    Size = new Size(565, 125)
                });

                _chkLaunch = new CheckBox
                {
                    Text = "FitPulse Gym Manager uygulamasını şimdi başlat",
                    Checked = true,
                    AutoSize = true,
                    Location = new Point(26, 210)
                };
                _contentPanel.Controls.Add(_chkLaunch);
            }
        }

        // İleri veya Bitir butonuna tıklandığında mevcut adıma göre geçiş, kurulum veya başlatma işlemini yürütür.
        private async Task NextClickedAsync()
        {
            // Hoş geldiniz adımındaysa klasör seçimi ekranına geçer.
            if (_step == 0)
            {
                RenderStep(1);
            }
            // Klasör seçimi onaylandıysa kullanıcı tercihlerini okuyup asenkron kurulumu başlatır.
            else if (_step == 1)
            {
                string targetDir = _txtPath.Text.Trim();
                bool createDesktop = _chkDesktop.Checked;
                bool createStart = _chkStartMenu.Checked;
                RenderStep(2);
                await RunInstallAsync(targetDir, createDesktop, createStart);
            }
            // Kurulum tamamlandıysa isteniyorsa uygulamayı çalıştırıp sihirbazı kapatır.
            else if (_step == 3)
            {
                // Uygulamayı başlat kutucuğu işaretliyse kurulan yürütülebilir dosyayı yeni süreç olarak açar.
                if (_chkLaunch != null && _chkLaunch.Checked && File.Exists(_installedExe))
                    Process.Start(new ProcessStartInfo(_installedExe) { UseShellExecute = true });
                Close();
            }
        }

        // Gömülü kurulum arşivini hedef klasöre çıkartır, kısayolları oluşturur ve Windows kaldırma kaydını ekler.
        private async Task RunInstallAsync(string targetDir, bool createDesktop, bool createStart)
        {
            // Dosya kopyalama ve kayıt defteri işlemlerini hata yakalama bloğu içinde güvenli biçimde yürütür.
            try
            {
                // Arayüzün donmaması için dosya çıkartma ve kurulum işlemlerini arka plan iş parçacığında çalıştırır.
                await Task.Run(() =>
                {
                    Directory.CreateDirectory(targetDir);
                    var asm = Assembly.GetExecutingAssembly();
                    // Kurulum dosyasının içine gömülü ZIP paketini bellek akışı olarak açar.
                    using (var stream = asm.GetManifestResourceStream("FitPulse.Setup.Payload.FitPulseApp.zip"))
                    {
                        // Gömülü kurulum paketi bulunamazsa kurulumu durdurmak için hata fırlatır.
                        if (stream == null)
                            throw new InvalidOperationException("Gömülü kurulum paketi (FitPulseApp.zip) bulunamadı.");

                        // ZIP arşivindeki tüm dosya ve klasörleri sırayla okumak için arşivi açar.
                        using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
                        {
                            int total = Math.Max(1, archive.Entries.Count);
                            int done = 0;
                            // Arşivdeki her klasör veya dosyayı hedef dizine çıkartıp ilerleme çubuğunu günceller.
                            foreach (var entry in archive.Entries)
                            {
                                var destPath = Path.Combine(targetDir, entry.FullName);
                                // Girdi bir klasörse hedef konumda klasörü oluşturur.
                                if (string.IsNullOrEmpty(entry.Name))
                                {
                                    Directory.CreateDirectory(destPath);
                                }
                                // Girdi bir dosyaysa üst klasörünü hazırlayıp dosyayı üzerine yazarak çıkartır.
                                else
                                {
                                    Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                                    entry.ExtractToFile(destPath, overwrite: true);
                                }
                                done++;
                                int pct = Math.Min(90, (int)((done * 90.0) / total));
                                // Arka plan iş parçacığından arayüzdeki ilerleme çubuğunu ve durum metnini günceller.
                                Invoke(new Action(() =>
                                {
                                    _progress.Value = pct;
                                    _lblStatus.Text = $"Dosya kopyalanıyor ({done}/{total}): {entry.Name}";
                                }));
                            }
                        }
                    }

                    _installedExe = Path.Combine(targetDir, "FitPulse.UI.exe");

                    // Kullanıcının uygulamayı kolayca kaldırabilmesi için hedef klasöre kaldırma betiği yazar.
                    var uninstallBat = Path.Combine(targetDir, "Uninstall.bat");
                    File.WriteAllText(uninstallBat,
                        $"@echo off\r\nreg delete \"HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\FitPulseGymManager\" /f >nul 2>&1\r\n" +
                        $"del /f /q \"%USERPROFILE%\\Desktop\\FitPulse Gym Manager.lnk\" >nul 2>&1\r\n" +
                        $"rmdir /s /q \"{targetDir}\"\r\n");

                    // Masaüstü kısayolu seçildiyse kullanıcının masaüstüne uygulama kısayolu oluşturur.
                    if (createDesktop)
                    {
                        var desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "FitPulse Gym Manager.lnk");
                        CreateShortcut(desktopLnk, _installedExe, targetDir, "FitPulse Gym Manager");
                    }

                    // Başlat Menüsü seçeneği işaretliyse Programlar menüsüne kısayol klasörü ve kısayol ekler.
                    if (createStart)
                    {
                        var startDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "FitPulse Gym Manager");
                        Directory.CreateDirectory(startDir);
                        CreateShortcut(Path.Combine(startDir, "FitPulse Gym Manager.lnk"), _installedExe, targetDir, "FitPulse Gym Manager");
                    }

                    // Yönetici yetkisi gerektirmeden Windows Program Ekle veya Kaldır listesine kayıt ekler.
                    using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\FitPulseGymManager"))
                    {
                        key?.SetValue("DisplayName", "FitPulse Gym Manager");
                        key?.SetValue("DisplayVersion", "1.0.0");
                        key?.SetValue("Publisher", "FitPulse Software — YMH219");
                        key?.SetValue("InstallLocation", targetDir);
                        key?.SetValue("UninstallString", $"\"{uninstallBat}\"");
                    }

                    // Kurulum tamamlandığında ilerleme çubuğunu yüzde yüze getirip durum yazısını günceller.
                    Invoke(new Action(() =>
                    {
                        _progress.Value = 100;
                        _lblStatus.Text = "Kurulum tamamlandı!";
                    }));
                });

                RenderStep(3);
            }
            // Kurulum sırasında hata oluşursa kullanıcıya uyarı gösterip butonları yeniden etkinleştirir.
            catch (Exception ex)
            {
                MessageBox.Show("Kurulum sırasında hata oluştu:\n" + ex.Message, "Kurulum Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _btnNext.Enabled = true;
                _btnBack.Enabled = true;
            }
        }

        // Windows WScript.Shell bileşenini kullanarak belirtilen konumda .lnk kısayol dosyası oluşturur.
        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string description)
        {
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            // Sistemde WScript.Shell bileşeni bulunamazsa kısayol oluşturmadan metottan çıkar.
            if (shellType == null) return;
            dynamic shell = Activator.CreateInstance(shellType);
            dynamic shortcut = shell.CreateShortcut(shortcutPath);
            shortcut.TargetPath = targetPath;
            shortcut.WorkingDirectory = workingDir;
            shortcut.Description = description;
            shortcut.Save();
        }
    }
}
