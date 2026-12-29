# 🏋️ FitPulse Gym Manager — Akıllı Spor Salonu Üyelik ve Yönetim Sistemi

**YMH219 — Nesne Tabanlı Programlama (2. Sınıf) Dönem Projesi**  
Fırat Üniversitesi · Teknoloji Fakültesi · Yazılım Mühendisliği Bölümü

FitPulse Gym Manager; **C#**, **Visual Studio 2026**, **`.NET 10` (`net10.0-windows`)**, **DevExpress 26.2.3 WinForms (WXI Windows 11 Fluent + DirectX + SVG İkonlar)**, **SQLite + Entity Framework Core 10**, **çevrimdışı ML.NET 4 (FastTree)** ve **Google Gemini / OpenAI API** teknolojileriyle 4 katmanlı nesne tabanlı mimaride geliştirilmiş kapsamlı bir masaüstü spor salonu otomasyonudur.

---

## ✨ Öne Çıkan Özellikler

- **Rol Tabanlı Güvenli Giriş:** SHA-256 + Salt parola özetleme ile **Yönetici**, **Resepsiyon** ve **Antrenör** yetki profilleri.
- **Canlı Dashboard (DevExpress Charts & Gauge):** 5 KPI kartı, 6 aylık gelir trendi (`SplineArea`), paket dağılımı (`Doughnut`), son 7 gün yoğunluk (`Bar`), anlık salon doluluk göstergesi (`GaugeControl`) ve süresi yaklaşan üyelikler uyarı tablosu.
- **Üye & Polimorfik Üyelik Yönetimi:** Fotoğraflı üye profili, `Standart / VIP / Öğrenci / Kurumsal` kategorilerine göre çok biçimli indirim & hak hesabı, **üyelik dondurma (süre otomatik uzar)**, yenileme ve iptal.
- **Ödeme & Kasa Takibi:** Tarih ve ödeme yöntemi filtreleri, alt toplamlar, tek tıkla resmi **PDF Tahsilat Makbuzu**.
- **Turnike Giriş-Çıkış (Check-In / Check-Out):** Süresi dolmuş veya dondurulmuş üyelere otomatik geçiş engeli, anlık salonda bulunanlar sayacı ve içeride kalınan süre hesabı.
- **Grup Dersleri & PT Takvimi (`SchedulerControl`):** Günlük/haftalık/aylık etkileşimli ders takvimi ve kontenjan kontrollü üye kaydı.
- **Vücut Ölçüm & BKİ/BMR Takibi:** Mifflin-St Jeor denklemiyle otomatik BKİ ve BMR hesabı + zaman serisi kilo & yağ oranı grafiği.
- **Hibrit Yapay Zeka Merkezi:**
  - **ML.NET (Çevrimdışı):** `FastTree` ikili sınıflandırma ile üye kayıp (churn) riski tahmini, `Accuracy / AUC / F1` metrikleri ve aksiyon önerileri.
  - **Bulut LLM (Gemini / OpenAI) + Yerel Akıllı Fallback:** Üye ölçümlerine ve sağlık notlarına göre kişiselleştirilmiş antrenman/beslenme planı üretimi ve doğal dilde yönetici sohbet asistanı.
- **4 Resmi PDF Raporu (`XtraReports` + `PdfViewer`):** Üye Sözleşmesi, Tahsilat Makbuzu, Aylık Finansal Özet, Vücut Gelişim & AI Koç Karnesi.
- **Tek Dosya Kurulum Paketi (`FitPulseGym_Setup.exe`):** Harici veritabanı kurulumu gerektirmeden başka Windows bilgisayarlarda doğrudan çalışır.

---

## 🧱 Mimari ve OOP İlkeleri

Proje 4 bağımsız katmandan oluşur:

```text
FitPulseGym/
├── FitPulseGym.sln
├── src/
│   ├── FitPulse.Entities/     # Soyut sınıflar (BaseEntity, Kisi), somut varlıklar, enumlar, DTO'lar
│   ├── FitPulse.DataAccess/   # EF Core SQLite GymDbContext (11 tablo), GenericRepository<T>, UnitOfWork, Seeder
│   ├── FitPulse.Business/     # Servisler, polimorfik fiyat stratejileri, özel istisnalar, ML.NET & AI Providers
│   └── FitPulse.UI/           # DevExpress 26.2.3 WXI RibbonForm, SVG ikonlar, 10 modül, 4 XtraReports PDF, PdfViewer
├── installer/                 # FitPulseGym_Setup.exe kurulum sihirbazı projesi ve derleme betiği
└── docs/                      # YMH219 proje raporu, UML diyagramları, ekran görüntüleri, örnek PDF'ler
```

- **Soyutlama & Kalıtım:** `BaseEntity -> Kisi -> {Uye, Antrenor, Personel}`, `FitPulseRaporBase -> 4 XtraReport`, `BaseModuleControl -> 10 Modül`
- **Çok Biçimlilik (Polymorphism):** `IUyelikFiyatStratejisi` (`Standart`, `VIP`, `Öğrenci`, `Kurumsal`) ve `IAiProvider` (`GeminiAiProvider`, `OpenAiProvider`, `LocalFallbackAiProvider`)
- **Kapsülleme (Encapsulation):** Property setter doğrulamaları ve kontrollü domain metodları (`Uyelik.Dondur`, `Uyelik.Yenile`, `VucutOlcumu.MetrikleriHesapla`)
- **Generic & Koleksiyonlar:** `IRepository<T>`, `IslemSonucu<T>`, `List<T>`, `Dictionary<K,V>`, LINQ
- **Özel İstisna Yönetimi:** `GymDomainException`, `DogrulamaException`, `UyelikGecersizException`, `KontenjanDoluException`, `AiServisException`

---

## 🚀 Kurulum ve Çalıştırma

### Ön Koşullar
- Windows 10 / 11 (x64) ve **`.NET 10 Desktop Runtime`**
- Geliştirme için: **Visual Studio 2026** + **DevExpress 26.2.3** (Unified Installer / yerel NuGet akışı)

### Kaynak Koddan Çalıştırma
```powershell
git clone <repo-url>
cd FitPulseGym
dotnet restore FitPulseGym.sln
dotnet build FitPulseGym.sln -c Release
.\src\FitPulse.UI\bin\Release\net10.0-windows\FitPulse.UI.exe
```

### Hazır Kurulum (Setup `.exe`)
`installer\build-setup.ps1` çalıştırılarak üretilen `FitPulseGym_Setup.exe` ile herhangi bir Windows bilgisayara tek tıkla kurulabilir. SQLite veritabanı ilk açılışta `%LocalAppData%\FitPulseGym\fitpulse.db` konumunda otomatik oluşur ve gerçekçi demo verileri yüklenir.

### Hazır Demo Hesapları

| Rol | Kullanıcı Adı | Parola |
|---|---|---|
| Sistem Yöneticisi | `admin` | `1234` |
| Resepsiyon | `resepsiyon` | `1234` |
| Antrenör | `antrenor` | `1234` |

---

## 🔐 Yapay Zeka ve Güvenlik Notu

- **ML.NET Kayıp Riski Tahmini** tamamen çevrimdışı çalışır; API anahtarı veya internet gerektirmez.
- **Google Gemini / OpenAI** canlı yanıtları için uygulama içinden **Ayarlar → Yapay Zeka API ve Görünüm** sekmesinden kendi API anahtarınızı girebilirsiniz.
- API anahtarları yalnızca yerel `%LocalAppData%\FitPulseGym\ai-settings.json` dosyasında saklanır ve `.gitignore` ile sürüm kontrolünden hariç tutulmuştur.
