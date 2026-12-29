# FIRAT ÜNİVERSİTESİ
## TEKNOLOJİ FAKÜLTESİ — YAZILIM MÜHENDİSLİĞİ BÖLÜMÜ

### YMH219 – NESNE TABANLI PROGRAMLAMA
**Dersi Proje Uygulaması ve Dokümantasyonu**

---

**Proje Adı:** FitPulse Gym Manager — Akıllı Spor Salonu Üyelik ve Yönetim Sistemi  
**Geliştiren:** [Öğrenci Numarası] [Ad SOYAD]  
**Proje Yürütücüleri:** Dr. Öğr. Üyesi V. Cem BAYDOĞAN · Arş. Gör. Beyzanur DURMUŞ  
**Tarih:** ARALIK – 2026  

---

## ÖNSÖZ VE TEŞEKKÜR

Bu dönem projesi, Nesne Tabanlı Programlama dersi boyunca edinilen teorik ve pratik yazılım mühendisliği kavramlarını gerçek dünya problemi olan spor salonu üyelik ve işletme yönetimi üzerinde bütünsel biçimde uygulamak amacıyla geliştirilmiştir. Çalışma süresince desteklerini esirgemeyen değerli hocalarıma, aileme ve arkadaşlarıma teşekkür ederim. Bu projeyi gerçekleştirme aşamasında yararlandığım tüm kaynakları ve yapay zeka araçlarını ilgili bölümlerde şeffaf biçimde bildirdiğimi taahhüt ederim.

---

## 1. GİRİŞ

### 1.1. Projenin Tanıtılması
**FitPulse Gym Manager**, modern spor salonlarının üye kayıt, abonelik/dondurma, ödeme/kasa, turnike giriş-çıkış, grup dersi takvimi, vücut ölçüm/BKİ takibi ve resmi PDF raporlama süreçlerini tek bir masaüstü platformda birleştiren, **Hibrit Yapay Zeka (ML.NET + Bulut LLM)** destekli bir yönetim sistemidir.

### 1.2. Projenin Amacı
- Kağıt/Excel tabanlı dağınık spor salonu takip süreçlerini ilişkisel veritabanı ve doğrulanmış iş kurallarıyla dijitalleştirmek,
- Nesne Tabanlı Programlama (soyutlama, kapsülleme, kalıtım, çok biçimlilik, arayüzler, generic yapılar, istisna yönetimi ve katmanlı mimari) ilkelerini görünür ve sürdürülebilir biçimde uygulamak,
- Makine öğrenmesi (ML.NET) ile üyeliğini yenilememe riski yüksek üyeleri erken tespit ederek işletmeye karar desteği sağlamak,
- Üyelerin fiziksel ölçümlerine ve sağlık notlarına göre kişiselleştirilmiş antrenman/beslenme planları üretmek.

### 1.3. Projenin Kapsamı
Uygulama 10 ana modül, 11 ilişkili veritabanı tablosu, 3 kullanıcı rolü (Yönetici, Resepsiyon, Antrenör), 4 resmi DevExpress PDF raporu, çevrimdışı ML.NET tahmin motoru, Google Gemini / OpenAI API entegrasyonu ve bağımsız Windows kurulum paketi (`FitPulseGym_Setup.exe`) içermektedir.

### 1.4. Kullanılan Teknolojiler
| Alan | Teknoloji / Sürüm | Açıklama |
|---|---|---|
| Geliştirme Ortamı & Dil | Visual Studio 2026, C#, `.NET 10` (`net10.0-windows`, `x64`) | Modern WinForms masaüstü uygulaması |
| Arayüz & Raporlama | DevExpress 26.2.3 (`Win.Design`, `BonusSkins`, `WXI Fluent`, `DirectX`, `Charts`, `Gauges`, `Scheduler`, `Reporting`, `PdfViewer`) | Kurumsal masaüstü UI, SVG ikonlar, canlı tema/palet, grafik, takvim ve PDF motoru |
| Veritabanı & ORM | SQLite + Entity Framework Core 10.0 | Kurulumsuz, taşınabilir 11 tablolu ilişkisel veritabanı |
| Yerel Yapay Zeka | Microsoft.ML 4.0 + `Microsoft.ML.FastTree` | Çevrimdışı üye kayıp riski (Churn) sınıflandırması |
| Bulut Yapay Zeka | Google Gemini API & OpenAI API (`HttpClient`) + Yerel Fallback | AI Kişisel Antrenör & Doğal Dil Yönetici Asistanı |
| Sürüm Kontrolü & Dağıtım | Git & GitHub, Özel Windows Setup Sihirbazı (`.exe`) | Aşamalı commit geçmişi ve tek tık kurulum |

---

## 2. PROJE PLANI

### 2.1. Sistemin Kullanıcıları
| Rol | Hesap (Demo) | Yetki Kapsamı |
|---|---|---|
| **Sistem Yöneticisi** | `admin / 1234` | Tüm modüller, finansal raporlar, paket/antrenör/personel yönetimi, veritabanı yedekleme ve AI API ayarları |
| **Resepsiyon Personeli** | `resepsiyon / 1234` | Dashboard, üye CRUD, üyelik başlatma/dondurma/yenileme, ödeme tahsilatı, turnike giriş-çıkış, ders kaydı |
| **Antrenör (PT)** | `antrenor / 1234` | Üye profili (salt okunur), vücut ölçüm & BKİ grafiği, ders takvimi, AI kişisel program üretimi ve PDF karne |

### 2.2. GANT İş Akış Diyagramı (Zaman Planı)

| Faz | Görev / İş Paketi | Hafta 1 | Hafta 2 | Hafta 3 | Hafta 4 | Hafta 5 | Hafta 6 |
|---|---|---:|---:|---:|---:|---:|---:|
| **Faz 1** | Gereksinim Analizi, ER ve UML Tasarımı, Solution & Entities | ████ | ██ | | | | |
| **Faz 2** | EF Core SQLite 11 Tablo, GenericRepository, UnitOfWork, Seeder | | ████ | ██ | | | |
| **Faz 3** | İş Mantığı Servisleri, Polimorfik Stratejiler, Özel İstisnalar | | | ████ | ██ | | |
| **Faz 4** | Hibrit AI: ML.NET FastTree Churn & Gemini/OpenAI Sağlayıcılar | | | | ████ | | |
| **Faz 5** | DevExpress 26.2 WXI RibbonForm, Dashboard ve 10 Modül Arayüzü | | | | ██ | ████ | |
| **Faz 6** | DevExpress XtraReports (4 PDF) ve PdfViewer Entegrasyonu | | | | | ██ | ██ |
| **Faz 7** | Uçtan Uca Test, Setup `.exe`, GitHub & YMH219 Raporu | | | | | | ████ |

### 2.3. İşlevsel İhtiyaçlar (Olmazsa Olmazlar)
1. Rol tabanlı kimlik doğrulama (SHA-256 + Salt parola koruması).
2. Üye, Antrenör, Üyelik Paketi, Üyelik, Ödeme, Grup Dersi ve Vücut Ölçümü üzerinde tam CRUD işlemleri.
3. Paket kategorisine göre çok biçimli indirim ve dondurma hakkı hesaplaması; üyelik dondurulduğunda bitiş tarihinin otomatik uzatılması.
4. Turnike girişinde süresi dolmuş veya dondurulmuş üyelerin otomatik engellenmesi; süresi ≤ 7 gün kalan üyelere hatırlatma uyarısı.
5. Grup derslerinde kontenjan aşımının engellenmesi (`KontenjanDoluException`).
6. Vücut ölçümlerinde otomatik BKİ ve Mifflin-St Jeor BMR hesabı.
7. ML.NET ile tüm aktif üyeler için kayıp riski tahmini ve yeniden model eğitimi.
8. AI Koç ile kişiselleştirilmiş antrenman/beslenme planı ve yönetici sohbet asistanı.
9. 4 farklı kurumsal `.pdf` raporunun üretimi ve uygulama içi önizlemesi.

### 2.4. İşlevsel Olmayan İhtiyaçlar (İlave Özellikler)
- **Güvenlik:** Parolalar düz metin tutulmaz; AI API anahtarları kaynak kodda yer almaz (`%LocalAppData%\FitPulseGym\ai-settings.json`, `.gitignore` ile hariç).
- **Taşınabilirlik:** SQLite sayesinde harici veritabanı kurulumu gerekmez; `FitPulseGym_Setup.exe` ile hedef bilgisayarda doğrudan çalışır.
- **Kesintisizlik:** Harici AI API anahtarı girilmemiş veya internet yoksa `LocalFallbackAiProvider` devreye girer.
- **Kullanılabilirlik:** DevExpress canlı tema değiştirici (`SkinRibbonGalleryBarItem`), tablolarda anlık arama, gruplama, Excel/PDF aktarım ve popup uyarılar (`AlertControl`).

### 2.5. UML Diyagramları

#### 2.5.1. Use-Case (Kullanım Senaryosu) Diyagramı
```mermaid
flowchart LR
    ADM(["Yönetici"])
    RES(["Resepsiyon"])
    ANT(["Antrenör"])

    UC1("Sisteme Rol Tabanlı Giriş")
    UC2("Üye & Üyelik / Dondurma Yönetimi")
    UC3("Ödeme Tahsilatı & PDF Makbuz")
    UC4("Turnike Giriş-Çıkış Kontrolü")
    UC5("Grup Dersi & Takvim Yönetimi")
    UC6("Vücut Ölçümü & BKİ Takibi")
    UC7("ML.NET Kayıp Riski Analizi")
    UC8("AI Antrenman/Beslenme Planı")
    UC9("Finansal PDF Rapor & Yedekleme")

    ADM --> UC1 & UC2 & UC3 & UC4 & UC5 & UC6 & UC7 & UC8 & UC9
    RES --> UC1 & UC2 & UC3 & UC4 & UC5
    ANT --> UC1 & UC5 & UC6 & UC8
```

#### 2.5.2. Class (Sınıf) Diyagramı
```mermaid
classDiagram
    class BaseEntity {
        <<abstract>>
        +int Id
        +DateTime OlusturmaTarihi
        +bool AktifMi
        +Dogrula() List~string~
    }
    class Kisi {
        <<abstract>>
        +string Ad
        +string Soyad
        +string TcKimlikNo
        +string Telefon
        +int Yas
        +RolBilgisiGetir()* string
        +OzetBilgiGetir() string
    }
    class Uye {
        +string UyeKodu
        +FitnessHedefi Hedef
        +string SaglikNotu
        +RolBilgisiGetir() string
    }
    class Antrenor {
        +string UzmanlikAlani
        +decimal TabanMaas
        +decimal SaatlikPtUcreti
        +AylikKazancHesapla(int) decimal
    }
    class Personel {
        +string KullaniciAdi
        +KullaniciRolu Rol
        +RolBilgisiGetir() string
    }
    class Uyelik {
        +DateTime BaslangicTarihi
        +DateTime BitisTarihi
        +UyelikDurumu Durum
        +Dondur(int, string)
        +Aktiflestir()
        +Yenile(int, decimal)
    }
    class IUyelikFiyatStratejisi {
        <<interface>>
        +IndirimOraniGetir() decimal
        +NetTutarHesapla(decimal) decimal
    }
    class IAiProvider {
        <<interface>>
        +string SaglayiciAdi
        +YanitUretAsync(string, string) Task~string~
    }
    BaseEntity <|-- Kisi
    BaseEntity <|-- Uyelik
    Kisi <|-- Uye
    Kisi <|-- Antrenor
    Kisi <|-- Personel
    Uye "1" --> "*" Uyelik
    IUyelikFiyatStratejisi <|.. StandartUyelikStratejisi
    IUyelikFiyatStratejisi <|.. VipUyelikStratejisi
    IUyelikFiyatStratejisi <|.. OgrenciUyelikStratejisi
    IUyelikFiyatStratejisi <|.. KurumsalUyelikStratejisi
    IAiProvider <|.. GeminiAiProvider
    IAiProvider <|.. OpenAiProvider
    IAiProvider <|.. LocalFallbackAiProvider
```

#### 2.5.3. Activity (Aktivite) Diyagramı — Turnike Giriş Kontrol Süreci
```mermaid
flowchart TD
    S(["Başla"]) --> A["Üye Seçilir / Taranır"]
    A --> B{"Üye şu an zaten salonda mı?"}
    B -- "Evet" --> R1["Uyarı: Zaten içeride"] --> E(["Bitir"])
    B -- "Hayır" --> C{"Aktif üyelik mevcut mu?"}
    C -- "Hayır / Süresi Dolmuş" --> R2["UyelikGecersizException: Giriş Reddedildi"] --> E
    C -- "Dondurulmuş" --> R3["Uyarı: Üyelik Dondurulmuş"] --> E
    C -- "Evet (Aktif)" --> D["GirisCikisKaydi SQLite'a Eklenir"]
    D --> F{"Kalan gün <= 7 mi?"}
    F -- "Evet" --> G["Giriş Onaylandı + Yenileme Hatırlatması"] --> E
    F -- "Hayır" --> H["Giriş Onaylandı (Kalan Gün Gösterilir)"] --> E
```

#### 2.5.4. Sequence (Sıralama) Diyagramı — Hibrit AI Süreci
```mermaid
sequenceDiagram
    actor Kullanici as Yönetici / Antrenör
    participant UI as YapayZekaModule
    participant ML as MlNetChurnService
    participant AI as AiCoachService
    participant Provider as IAiProvider (Gemini/OpenAI/Local)
    participant DB as SQLite (GymDbContext)

    Kullanici->>UI: ML.NET Kayıp Riskini Hesapla
    UI->>ML: TumUyelerIcinTahminYap()
    ML->>DB: Üyelik + Giriş + Ödeme + Ölçüm Verisi Oku
    DB-->>ML: Özellik Vektörleri (8 Feature)
    ML-->>UI: Risk % + Risk Seviyesi + Aksiyon Listesi

    Kullanici->>UI: Üyeye AI Program Üret
    UI->>AI: KisiselProgramUretAsync(uyeId, tip)
    AI->>DB: Üye Hedef, BKİ, Yağ%, Sağlık Notu Oku
    AI->>Provider: YanitUretAsync(sistem, bağlam)
    Provider-->>AI: Kişiselleştirilmiş Program Metni
    AI->>DB: AiProgramKaydi Olarak Kaydet
    AI-->>UI: Programı Göster (+ PDF Karne Seçeneği)
```

#### 2.5.5. Interaction (Etkileşim) Diyagramı — Polimorfik Üyelik Başlatma & Tahsilat
```mermaid
flowchart LR
    UI["1: UyeliklerModule (UI)"] -- "1.1: UyelikBaslat(uyeId, paketId)" --> SVC["2: UyelikService (Business)"]
    SVC -- "1.2: Olustur(paket.Kategori)" --> FAC["3: UyelikStratejiFabrikasi"]
    FAC -- "1.3: IUyelikFiyatStratejisi" --> STR["4: Vip/Ogrenci/Kurumsal/Standart Strateji"]
    STR -- "1.4: NetTutar + MaxDondurma" --> SVC
    SVC -- "1.5: Uyelik + Odeme Kaydet" --> DB["5: GymDbContext (SQLite)"]
    DB -- "1.6: IslemSonucu(Uyelik + MakbuzNo)" --> UI
```

---

## 3. PROJE GERÇEKLEŞTİRİLMESİ

### 3.1. Modüllerin ve Tüm Formların Tasarımı
Tüm ekran görüntüleri çalışan uygulamadan canlı olarak yakalanıp `docs/screenshots/` klasörüne kaydedilmiştir:

1. **Sistem Giriş Ekranı (`01_GirisForm.png`):** Rol tabanlı giriş, maskeli parola, hızlı demo rol seçici.
2. **Ana Yönetim Kabuğu (`00_AnaForm_Ribbon.png`):** DevExpress `RibbonControl`, canlı tema seçici (`SkinRibbonGalleryBarItem`), sol `AccordionControl` menü ve durum çubuğu.
3. **Canlı Dashboard (`02_Dashboard.png`):** 5 KPI kartı, 6 aylık gelir `SplineArea` grafiği, paket dağılımı `Doughnut` grafiği, 7 günlük giriş `Bar` grafiği, anlık doluluk `GaugeControl` ve süresi yaklaşan üyelikler tablosu.
4. **Üye Yönetimi (`03_Uyeler.png`) & Üye Profil Kartı (`UyeDetayForm`):** Fotoğraf yükleme, 5 sekmeli üye profili, durum renk etiketleri, Excel/PDF aktarım.
5. **Üyelikler & Paketler (`04_Uyelikler.png`):** Polimorfik fiyat politikası önizlemeli yeni üyelik başlatma, dondurma, aktifleştirme, yenileme ve paket CRUD.
6. **Ödeme & Kasa (`05_Odemeler.png`):** Tarih/yöntem filtreleme, alt toplam ve tek tıkla resmi PDF makbuz.
7. **Turnike Giriş-Çıkış (`06_GirisCikis.png`):** Canlı içeridekiler listesi, çift tıkla çıkış ve süresi dolmuş üye engeli.
8. **Grup Dersleri & Takvim (`07_DersTakvimi.png`):** DevExpress `SchedulerControl` (günlük/haftalık/aylık) ve kontenjan kontrollü ders kaydı.
9. **Vücut Ölçüm & BKİ (`08_Olcumler.png`):** Otomatik BKİ/BMR hesaplama ve üye bazlı kilo/yağ oranı zaman serisi grafiği.
10. **Yapay Zeka Merkezi (`09_YapayZeka.png`):** ML.NET FastTree kayıp riski analizi + AI Kişisel Antrenör + Doğal Dil Yönetici Asistanı.
11. **Sistem & AI Ayarları (`10_Ayarlar.png`):** API anahtarı yapılandırma, bağlantı testi, tema seçimi, SQLite yedekleme/geri yükleme ve personel yönetimi.

### 3.2. Veritabanı Tasarımı (ER Diyagramı — 11 İlişkili Tablo)
```mermaid
erDiagram
    UYELER ||--o{ UYELIKLER : "sahip olur"
    UYELIK_PAKETLERI ||--o{ UYELIKLER : "tanimlar"
    UYELIKLER ||--o{ UYELIK_DONDURMALARI : "dondurulur"
    UYELER ||--o{ ODEMELER : "yapar"
    UYELIKLER ||--o{ ODEMELER : "baglidir"
    PERSONELLER ||--o{ ODEMELER : "tahsil eder"
    UYELER ||--o{ GIRIS_CIKIS_KAYITLARI : "giris yapar"
    UYELER ||--o{ VUCUT_OLCUMLERI : "olculur"
    ANTRENORLER ||--o{ VUCUT_OLCUMLERI : "olcer"
    ANTRENORLER ||--o{ GRUP_DERSLERI : "yonetir"
    GRUP_DERSLERI ||--o{ DERS_KAYITLARI : "icerir"
    UYELER ||--o{ DERS_KAYITLARI : "katilir"
    UYELER ||--o{ AI_PROGRAM_KAYITLARI : "alir"
```

### 3.3. Çıktılar ve Resmi PDF Raporları
DevExpress `XtraReports` ile üretilen ve uygulama içi `PdfViewer` ile önizlenen 4 adet resmi PDF çıktısı (`docs/sample-reports/` altında doğrulanmış örnekler yer alır):
1. `01_Uye_Sozlesme_Raporu.pdf` — Üye kişisel/sağlık bilgileri, üyelik geçmişi tablosu ve ıslak imza alanı.
2. `02_Odeme_Makbuzu.pdf` — Makbuz no, tahsilat tutarı, ödeme yöntemi ve kaşe/imza bloğu.
3. `03_Aylik_Finans_Raporu.pdf` — KPI özeti, son 6 aylık gelir tablosu, paket dağılımı ve son tahsilatlar.
4. `04_Gelisim_ve_AI_Karnesi.pdf` — ML.NET kayıp riski skoru, vücut ölçüm geçmişi ve AI tarafından üretilmiş antrenman/beslenme planı.

---

## 4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER

### 4.1. Proje Planında Sınırlı Kalan Noktalar
- Fiziksel donanım (RFID kart okuyucu / barkod turnike rölesi) entegrasyonu yerine yazılım tabanlı hızlı arama/seçim simülasyonu uygulanmıştır.
- Otomatik SMS/E-posta gönderimi harici ücretli SMTP/SMS ağ geçidi gerektirdiğinden uygulama içi `AlertControl` bildirimleri ve aksiyon listesi olarak sunulmuştur.

### 4.2. Projeye Eklenmesi İçeriği Zenginleştirecek Modüller
- **Üye Mobil Uygulaması (QR Kod Turnike Geçişi):** Üyelerin telefonlarından QR kodla turnike geçişi yapması ve AI programlarını mobilde takip etmesi.
- **Supplement / Vitamin Bar POS & Stok Modülü:** Spor salonu içi ürün satışları ve envanter takibi.
- **Akıllı Dolap Kiralama & Çoklu Şube (Cloud Sync) Desteği.**

---

## 5. PROJE TESLİM VE KURULUM ADIMLARI (SETUP `.exe`)

Proje kaynak kodlarıyla birlikte bağımsız Windows kurulum paketi **`installer/output/FitPulseGym_Setup.exe`** olarak paketlenmiştir. Kurulum adımları ekran görüntüleri (`docs/screenshots/setup_adim_1.png`, `setup_adim_2.png`, `setup_adim_3.png`) ile belgelenmiştir:

1. **Adım 1 — Hoş Geldiniz (`setup_adim_1.png`):** `FitPulseGym_Setup.exe` çalıştırılır, sistem özellikleri incelenip **İleri** butonuna tıklanır.
2. **Adım 2 — Klasör ve Kısayol Seçimi (`setup_adim_2.png`):** Kurulum dizini (varsayılan `%LocalAppData%\Programs\FitPulseGym`) ve Masaüstü/Başlat Menüsü kısayolları seçilip **Kurulumu Başlat** butonuna tıklanır.
3. **Adım 3 — Dosya Çıkartma ve Kayıt (`setup_adim_3.png`):** Uygulama, DevExpress, SQLite ve ML.NET bileşenleri kopyalanır, kısayollar ve Windows Program Kaldır kaydı oluşturulur.
4. **Adım 4 — İlk Çalıştırma:** Uygulama açıldığında veritabanı otomatik oluşturulur; `admin / 1234` ile giriş yapılarak tüm modüller hemen kullanılabilir.

---

## 6. SONUÇ VE DEĞERLENDİRME

- **Genel Değerlendirme:** FitPulse Gym Manager; 4 katmanlı OOP mimarisi, sıfır kurulum gerektiren 11 tablolu SQLite + EF Core 10 veritabanı, modern DevExpress 26.2 WXI görsel bileşenleri (DirectX, SVG ikonlar, canlı palet galerisi), gerçek çalışan ML.NET 4 + Bulut AI hibrit motoru ve 4 resmi PDF çıktısıyla kapsamlı ve canlı demoda kesintisiz çalışan bir masaüstü sistem olmuştur.
- **Karşılaşılan Zorluklar ve Çözümler:**
  1. *DevExpress 26.2 + .NET 10 Yükseltmesi:* `DevExpress.Drawing.Printing.DXPaperKind` rapor API'si, modern `SchedulerDataStorage`, `PerMonitorV2` DPI ayarı ve `WXI` DirectX temasına uyarlama yapılarak sıfır hata ile derlendi.
  2. *EF Core SQLite `decimal` Sıralama Kısıtı:* SQLite sağlayıcısının `ORDER BY decimal` desteklememesi çalışma zamanı testinde tespit edilip LINQ-to-Objects sıralamasıyla giderildi.
  3. *API Anahtarı Güvenliği ve Çevrimdışı Dayanıklılık:* API anahtarları `%LocalAppData%` içine taşındı ve internet/anahtar yokluğunda `LocalFallbackAiProvider` devreye alınarak uygulamanın hata vermesi önlendi.
- **Yapay Zeka Kullanımı Beyanı:** Bu projede yapay zeka hem uygulamanın zorunlu fonksiyonel bileşeni olarak (**ML.NET FastTree** + **Google Gemini / OpenAI API**) hem de geliştirme ve dokümantasyon sürecinde kod inceleme/mimari planlama desteği olarak kullanılmıştır.

---

## 7. KAYNAKLAR

1. Microsoft Learn — *Entity Framework Core & SQLite Documentation*: https://learn.microsoft.com/ef/core
2. Microsoft Learn — *ML.NET Binary Classification (FastTree) Guide*: https://learn.microsoft.com/dotnet/machine-learning/
3. DevExpress WinForms Documentation — *XtraGrid, XtraCharts, XtraGauges, XtraScheduler, XtraReports*: https://docs.devexpress.com/WindowsForms/
4. Google AI for Developers — *Gemini REST API Reference*: https://ai.google.dev/gemini-api/docs
5. OpenAI Platform — *Chat Completions API Reference*: https://platform.openai.com/docs/api-reference
6. Proje GitHub Deposu: *(GitHub'a push ettikten sonra repo bağlantınızı buraya ekleyin)*
