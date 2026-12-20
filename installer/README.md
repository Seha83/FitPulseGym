# FitPulse Gym Manager — Setup (.exe) Kurulum Paketi

Bu klasör, YMH219 dönem projesi Bölüm 5 gereksinimi doğrultusunda **FitPulseGym_Setup.exe** tek dosya Windows kurulum sihirbazının kaynak kodlarını ve derleme betiğini içerir.

## Kurulum Dosyasını Yeniden Üretmek İçin

PowerShell üzerinden proje kökünden çalıştırın:

```powershell
powershell -ExecutionPolicy Bypass -File .\installer\build-setup.ps1
```

Çıktı dosyası: `installer\output\FitPulseGym_Setup.exe`

> Not: Derlenen büyük `.exe` ve `.zip` paketleri GitHub boyut sınırlarını korumak amacıyla `.gitignore` ile sürüm kontrolünden hariç tutulmuştur; yerel bilgisayarda doğrudan üretilip teslim klasörüne veya GitHub Releases bölümüne eklenebilir.
