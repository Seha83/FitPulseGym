# 🎤 FitPulse Gym Manager — Sunum Çalışma ve Hoca Soru-Cevap Rehberi

Bu rehber, **YMH219 Nesne Tabanlı Programlama** proje sunumuna ve canlı demoya en güçlü şekilde hazırlanmanız için hazırlanmıştır. Tüm bilgiler doğrudan kendi proje kodunuzdaki gerçek sınıflara, dosyalara ve bileşenlere dayanır.

---

## 1. İdeal Sunum Akışı ve Zaman Planı (~10 Dakika)

| Bölüm | Süre | Slaytlar | Ne Anlatacaksınız? |
|---|---:|---|---|
| **1. Giriş & Problem** | 1 dk | Slayt 1–2 | Projenin adı, amacı, spor salonlarındaki manuel takip sorunları ve FitPulse'ın çözümü |
| **2. Teknoloji & 4 Katmanlı Mimari** | 1,5 dk | Slayt 3–4 | Visual Studio 2026, C#, `.NET 10`, DevExpress 26.2.3, SQLite + EF Core 10, ML.NET 4, Gemini/OpenAI ve 4 katmanlı çözüm yapısı |
| **3. Yapım Aşamaları (Git Süreci)** | 1 dk | Slayt 5 | 7 fazlı aşamalı geliştirme, 12 anlamlı Git commit geçmişi ve karşılaşılan 3 gerçek teknik sorun + çözümleri |
| **4. OOP İlkeleri (En Kritik Bölüm)** | 1,5 dk | Slayt 6 | Soyutlama, kalıtım, kapsülleme, çok biçimlilik, arayüzler, generic yapılar ve özel istisnalar |
| **5. Veritabanı (11 Tablo ER)** | 1 dk | Slayt 7 | SQLite + EF Core 10, 1-N ve M-N (`GrupDersi`–`DersKaydi`–`Uye`) ilişkiler, otomatik seed veri |
| **6. DevExpress 26.2 Bileşenleri** | 1,5 dk | Slayt 8–9 | Kullanılan 30+ DevExpress bileşeni (4 kategori), WXI Windows 11 teması, SVG ikonlar, Charts, Gauge, Scheduler, XtraReports, PdfViewer |
| **7. Hibrit Yapay Zeka & PDF / Setup** | 1,5 dk | Slayt 10–12 | Çevrimdışı ML.NET FastTree (%92,31 doğruluk) + Gemini/OpenAI AI Koç + 4 resmi PDF + `FitPulseGym_Setup.exe` |
| **8. Canlı Demo + Kapanış** | 3 dk | Slayt 13–14 | Uygulamayı canlı açıp temel senaryoları akıcı biçimde çalıştırma |

---

## 2. Hocanın Kesin Soracağı Soru: DevExpress'te Hangi Bileşenleri Kullandın?

> **Sunum İpucu:** Hoca *"DevExpress'te hangi bileşenleri kullandın?"* diye sorduğunda tek tek ezberden saymak yerine **4 ana grupta** sayarsanız çok profesyonel görünürsünüz:

### A) Ana Kabuk, Navigasyon ve Modern Tema (WXI 26.2)
| DevExpress Bileşeni | Kullanıldığı Yer | Ne İşe Yarıyor? |
|---|---|---|
| `RibbonForm` & `RibbonControl` | `AnaForm.cs` | Office 2019 stilinde üst şerit menü ve yerleşik komut arama kutusu (`ShowSearchItem = true`) |
| `RibbonStatusBar` & `BarStaticItem` | `AnaForm.cs` | Alt durum çubuğunda aktif kullanıcı/rol, açık modül adı ve canlı saat |
| `AccordionControl` | `AnaForm.cs` | Sol tarafta gruplanmış, SVG ikonlu modern dikey navigasyon menüsü |
| `SkinDropDownButtonItem` & `SkinPaletteDropDownButtonItem` | `AnaForm.cs` | Çalışma anında **WXI**, **Office 2019**, **The Bezier** temalarını ve `Darkness / Freshness` renk paletlerini canlı değiştirme |
| `XtraForm` & `XtraUserControl` | Tüm formlar ve 10 modül | Tüm modüllerin türediği `BaseModuleControl : XtraUserControl` taban yapısı |
| `XtraTabControl`, `SplitContainerControl`, `PanelControl` | `UyeDetayForm`, `Uyelikler`, `GirisCikis`, `DersTakvimi`, `Olcumler`, `YapayZeka`, `Ayarlar` | Sekmeli ekran düzeni, bölünmüş paneller ve WXI yuvarlatılmış KPI kartları |

### B) Veri Gridleri, Grafikler, Gösterge ve Takvim
| DevExpress Bileşeni | Kullanıldığı Yer | Ne İşe Yarıyor? |
|---|---|---|
| `GridControl` & `GridView` | Tüm liste ekranları (9 modül) | Anlık arama (`FindPanel`), sürükle-bırak gruplama (`GroupPanel`), `RowStyle` ile durum/risk renklendirme, alt toplam (`Footer Summary`), tek tıkla `ExportToPdf()` ve `ExportToXlsx()` |
| `ChartControl` | `DashboardModule.cs`, `OlcumlerModule.cs` | **4 farklı grafik türü:** `SplineArea` (6 aylık gelir trendi), `Doughnut` (paket dağılımı), `Bar` (son 7 gün yoğunluk), `Line` (üye kilo & yağ oranı zaman serisi) |
| `GaugeControl` (`CircularGauge`, `ArcScaleComponent`, `ArcScaleRange`) | `DashboardModule.cs` | Yeşil-Sarı-Kırmızı bölgeli anlık salon doluluk göstergesi |
| `SchedulerControl` & `SchedulerDataStorage` | `DersTakvimiModule.cs` | Günlük (`Day`), Haftalık (`WorkWeek`) ve Aylık (`Month`) görünümlü etkileşimli grup dersi & PT takvimi |

### C) Resmi PDF Raporlama ve Belge Görüntüleme
| DevExpress Bileşeni | Kullanıldığı Yer | Ne İşe Yarıyor? |
|---|---|---|
| `XtraReport` (`XRPanel`, `XRTable`, `XRLabel`, `XRLine`, `XRPageInfo`, `DXPaperKind.A4`) | `FitPulseReports.cs` | `FitPulseRaporBase` soyut şablonundan türeyen **4 resmi PDF raporu**: Üye Sözleşmesi, Tahsilat Makbuzu, Aylık Finansal Özet, Vücut Gelişim & AI Karnesi |
| `PdfViewer` | `RaporlarModule.cs` | Üretilen `.pdf` raporlarını harici program açmadan doğrudan uygulama içinde canlı önizleme |

### D) Editörler, Bildirimler ve Vektör İkonlar
| DevExpress Bileşeni | Kullanıldığı Yer | Ne İşe Yarıyor? |
|---|---|---|
| `TextEdit`, `MemoEdit`, `SpinEdit`, `DateEdit`, `ComboBoxEdit`, `CheckEdit` | Tüm giriş/ekleme formları | Maskeli/parola girişi, sayısal sınırlandırma (`MinValue`/`MaxValue`), tarih seçimi |
| `LookUpEdit` & `SearchLookUpEdit` | `Uyelikler`, `Odemeler`, `GirisCikis`, `DersTakvimi`, `Olcumler`, `YapayZeka`, `Raporlar` | İlişkisel üye/paket/antrenör seçimi ve turnikede anlık aramalı üye bulma |
| `PictureEdit` | `UyeDetayForm.cs` | Üye profil fotoğrafı yükleme ve `Zoom` modunda önizleme |
| `SimpleButton`, `LabelControl` | Tüm ekranlar | Tutarlı renklendirilmiş aksiyon butonları ve başlıklar |
| `AlertControl` & `XtraMessageBox` | `AnaForm.cs`, `AppSessionAndHelpers.cs` | Açılışta sağ altta süresi yaklaşan üyelik ve yüksek churn riski bildirimi + kullanıcı onay/uyarı pencereleri |
| `BonusSkins`, `UserLookAndFeel`, `WindowsFormsSettings`, `ImageResourceCache` | `Program.cs`, `AnaForm.cs` | **WXI** Windows 11 teması ve DevExpress gömülü **SVG vektör ikonları** |

---

## 3. OOP İlkeleri Haritası (Hoca "Kodu Göster" Derse Nereyi Açacaksın?)

| OOP Kavramı | Projedeki Gerçek Sınıf & Dosya | Hocaya Söyleyeceğiniz Net Cümle |
|---|---|---|
| **Soyut Sınıflar (Abstract)** | `BaseEntity`, `Kisi` (`FitPulse.Entities/Abstract/`), `UyelikStratejiBase`, `BaseModuleControl`, `FitPulseRaporBase` | *"Tekrarlanan alan ve davranışları 5 farklı soyut sınıfta topladım; örneğin `Kisi` sınıfından doğrudan nesne üretilemez, alt sınıflar `RolBilgisiGetir()` metodunu ezmek zorundadır."* |
| **Kalıtım (Inheritance)** | `BaseEntity` → `Kisi` → `Uye`, `Antrenor`, `Personel`; `XtraReport` → `FitPulseRaporBase` → 4 PDF raporu | *"Üye, Antrenör ve Personel sınıfları ortak kimlik/iletişim/yaş ve doğrulama kurallarını `Kisi` sınıfından miras alır."* |
| **Çok Biçimlilik (Polymorphism)** | 1) `IUyelikFiyatStratejisi` (`Standart`, `VIP`, `Öğrenci`, `Kurumsal`) · 2) `IAiProvider` (`GeminiAiProvider`, `OpenAiProvider`, `LocalFallbackAiProvider`) · 3) `Kisi.RolBilgisiGetir()` & `OzetBilgiGetir()` | *"Üyelik başlatırken `if/else` yığını yazmak yerine `UyelikStratejiFabrikasi` ile pakete uygun strateji nesnesini üretiyorum; her sınıf kendi indirim ve dondurma hakkını çok biçimli hesaplıyor. Aynı şekilde AI tarafında `IAiProvider` üzerinden Gemini, OpenAI veya Yerel Motor tek arayüzden çalışıyor."* |
| **Kapsülleme (Encapsulation)** | `Kisi` (`_tcKimlikNo`, `_ad`, `_eposta`), `Uyelik` (`Dondur()`, `Aktiflestir()`, `Yenile()`, `IptalEt()`), `VucutOlcumu` (`BoyCm`/`KiloKg` aralık kontrolü + `MetrikleriHesapla()`), `Antrenor` (negatif maaş reddi) | *"Veri alanlarını private backing field ve doğrulayıcı setter'larla korudum; ayrıca üyelik dondurma gibi durum geçişlerini dışarıdan rastgele değiştirmek yerine `Uyelik.Dondur()` gibi iş kuralı içeren metodlarla kapsülledim."* |
| **Arayüzler (Interfaces)** | `IEntity`, `IDogrulanabilir`, `IRepository<T>`, `IUnitOfWork`, `IUyelikFiyatStratejisi`, `IAiProvider`, 12 servis arayüzü (`IUyeService`, `IChurnPredictionService` vb.) | *"Katmanlar arası bağımlılığı azaltmak için tüm servisleri ve AI/fiyat sağlayıcılarını arayüzler üzerinden soyutladım."* |
| **Generic & Koleksiyonlar** | `IRepository<T> where T : BaseEntity`, `GenericRepository<T>`, `IslemSonucu<T>`, `List<T>`, `Dictionary<Type, object>`, `Dictionary<string, BaseModuleControl>`, LINQ | *"Tüm CRUD işlemleri için tek bir `GenericRepository<T>` ve tüm servis dönüşleri için `IslemSonucu<T>` generic sarmalayıcı sınıfını yazdım."* |
| **İstisna Yönetimi** | `GymDomainException` → `DogrulamaException`, `UyelikGecersizException`, `KontenjanDoluException`, `AiServisException` + `LogYoneticisi` | *"İş kuralı ihlalleri için özel exception hiyerarşisi tanımladım; hatalar `try/catch` ile yakalanıp kullanıcıya anlaşılır `XtraMessageBox` olarak gösterilir ve `%LocalAppData%\FitPulseGym\logs\` altına loglanır."* |
| **Katmanlı Mimari** | `FitPulse.Entities` → `FitPulse.DataAccess` → `FitPulse.Business` → `FitPulse.UI` | *"Arayüz doğrudan veritabanına erişmez; her katman yalnızca bir alt katmanın soyutlamalarını kullanır."* |

---

## 4. Yapım Aşamaları ve Karşılaşılan Gerçek Zorluklar

Sunumda *"Projeyi nasıl geliştirdin, hangi sorunlarla karşılaştın?"* sorusuna şu gerçek hikâyeyi anlatmanız çok güçlü etki bırakır:

1. **7 Fazlı Geliştirme ve 12 Anlamlı Git Commit:**
   - Önce 4 katmanlı çözüm + `.gitignore` ve `Entities` domain hiyerarşisi kuruldu.
   - Ardından EF Core SQLite `GymDbContext` (11 ilişkili tablo), `GenericRepository<T>`, `UnitOfWork` ve 26 üyeli gerçekçi `DatabaseSeeder` yazıldı.
   - İş katmanında polimorfik fiyat stratejileri, SHA-256+Salt parola güvenliği ve özel exception'lar eklendi.
   - Hibrit AI katmanı (**ML.NET FastTree** + **Gemini/OpenAI + Yerel Fallback**) geliştirildi.
   - DevExpress arayüz modülleri, 4 resmi `XtraReports` PDF raporu ve `FitPulseGym_Setup.exe` kurulum paketi tamamlandı.
   - Son aşamada proje en güncel **DevExpress 26.2.3 (WXI)** ve **`.NET 10` + `EF Core 10` + `ML.NET 4`** sürümüne yükseltilip uçtan uca `--selftest` ile doğrulandı.
2. **Karşılaşılan 3 Gerçek Teknik Sorun ve Çözümlerimiz:**
   - **Sorun 1 — EF Core SQLite `decimal` Sıralama Hatası:** SQLite veritabanı motoru `ORDER BY decimal` ifadesini SQL tarafında desteklemediği için çalışma zamanında `NotSupportedException` oluştu. *Çözüm:* Veriyi çekip LINQ-to-Objects üzerinde sıralayarak giderdik.
   - **Sorun 2 — DevExpress 26.2 + `.NET 10` API & DPI Geçişi:** Raporlarda `System.Drawing.Printing.PaperKind` yerine `DevExpress.Drawing.Printing.DXPaperKind`, takvimde `SchedulerStorage` yerine `SchedulerDataStorage`, DPI tarafında `ApplicationHighDpiMode=PerMonitorV2` kullanılarak 0 hatayla geçiş yapıldı.
   - **Sorun 3 — AI API Güvenliği ve İnternetsiz Demo Riski:** API anahtarlarının GitHub'a sızmaması için ayarlar `%LocalAppData%\FitPulseGym\ai-settings.json` içine taşındı (`.gitignore` ile hariç); ayrıca sunum sırasında internet veya API anahtarı olmasa bile çökmemesi için hem tamamen çevrimdışı çalışan **ML.NET FastTree** modeli hem de **`LocalFallbackAiProvider`** eklendi.

---

## 5. 3 Dakikalık Kusursuz Canlı Demo Senaryosu

Uygulamayı açtığınızda hiç paniklemeden şu sırayı takip edin:

1. **Giriş Ekranı (`0:00 – 0:20`):**
   - `GirisForm` üzerinde önce yanlış şifre deneyip hata mesajını gösterin, sonra **Yönetici (`admin / 1234`)** ile giriş yapın.
   - Sağ altta açılan DevExpress **`AlertControl`** akıllı bildirimini (süresi yaklaşanlar + yüksek churn riski) gösterin.
2. **Dashboard & Canlı Tema (`0:20 – 0:50`):**
   - 5 KPI kartı, 3 `ChartControl` (Gelir `SplineArea`, Paket `Doughnut`, 7 Gün `Bar`) ve `GaugeControl` doluluk göstergesini gösterin.
   - Üst Ribbon'daki **Renk Paleti** butonundan anlık olarak **`Darkness` (Karanlık Tema)** ve tekrar **`Default`/`Freshness`** geçişini gösterin *(Hocalar canlı tema değişimini çok sever!)*.
3. **Üye + Polimorfik Üyelik + Dondurma + Turnike İş Kuralı (`0:50 – 1:45`):**
   - **Üyeler** ekranından bir üyenin profilini çift tıklayarak 5 sekmeli `UyeDetayForm` kartını gösterin.
   - **Üyelikler ve Paketler** → **+ Yeni Üyelik Başlat** diyerek `VIP` ve `Öğrenci` paketlerini değiştirip polimorfik indirim hesabının (%10 / %20) canlı güncellendiğini gösterin.
   - Bir aktif üyeliği **Dondur** (ör. 10 gün) → bitiş tarihinin otomatik +10 gün uzadığını gösterin.
   - **Turnike Giriş-Çıkış** ekranına geçip o dondurulmuş üyeyi seçip **Giriş Yap** deyin → sistemin `UyelikGecersizException` ile geçişi nasıl engellediğini canlı kanıtlayın!
4. **Ders Takvimi & Vücut Ölçümü (`1:45 – 2:10`):**
   - **Grup Dersleri ve Takvim** (`SchedulerControl`) ekranında Günlük/Haftalık/Aylık geçişi gösterin.
   - **Vücut Ölçüm ve BKİ** ekranında `Eren Aydın`'ın 3 aylık kilo & yağ oranı çizgi grafiğini ve otomatik hesaplanan BKİ/BMR değerlerini gösterin.
5. **Hibrit Yapay Zeka (`2:10 – 2:45`):**
   - **Yapay Zeka Merkezi → ML.NET Kayıp Riski** sekmesinde kırmızı işaretli yüksek riskli üyeleri ve `Doğruluk %92,31 / AUC %89,43` metriklerini gösterin, **"ML.NET Modelini Yeniden Eğit"** butonuna basıp canlı eğitimi kanıtlayın.
   - **AI Kişisel Antrenör** sekmesinden bir üye seçip **AI Program Üret** diyerek üyenin BKİ ve sağlık notuna özel program üretin.
   - **AI Yönetici Asistanı** sekmesinden hazır bir soru butonuna tıklayıp canlı veritabanı metrikleriyle yanıt alın.
6. **Resmi PDF Raporlar (`2:45 – 3:00`):**
   - **Resmi PDF Raporlar** sekmesinde **Aylık Finansal PDF** veya **Gelişim & AI Karne PDF** butonuna tıklayıp gömülü **`PdfViewer`** üzerinde canlı PDF önizlemesini göstererek demoyu tamamlayın!

---

## 6. Hoca Soruları ve Nokta Atışı Cevaplar (15 Kritik Soru)

1. **Soru: Neden Microsoft Access değil de SQLite + Entity Framework Core seçtin?**
   - *Cevap:* Yönergede Access yasaktı. SQLite seçmemin sebebi harici veritabanı sunucusu kurulumu gerektirmemesi; böylece `FitPulseGym_Setup.exe` ile hocanın veya başka bir kullanıcının bilgisayarına kurulduğunda `%LocalAppData%\FitPulseGym\fitpulse.db` dosyası otomatik oluşup tüm 11 tablo anında çalışıyor. Ayrıca EF Core 10 kullandığım için tek satır sağlayıcı değişikliğiyle SQL Server veya PostgreSQL'e taşınabilir.
2. **Soru: Veritabanında kaç tablo var ve Çoka-Çok (M-N) ilişki nerede?**
   - *Cevap:* 11 ilişkili tablo var (`Personeller`, `Uyeler`, `Antrenorler`, `UyelikPaketleri`, `Uyelikler`, `UyelikDondurmalari`, `Odemeler`, `GirisCikisKayitlari`, `VucutOlcumleri`, `GrupDersleri`, `DersKayitlari`, `AiProgramKayitlari` — 12 DbSet). Bir üye birden çok grup dersine, bir grup dersi de birden çok üyeye sahip olduğu için `Uyeler` ↔ `GrupDersleri` arasındaki **Çoka-Çok (M-N)** ilişki `DersKayitlari` ara tablosu ve benzersiz `(GrupDersiId, UyeId)` indeksi ile çözülmüştür.
3. **Soru: Çok biçimliliği (Polymorphism) gerçekten anlamlı bir yerde kullandın mı?**
   - *Cevap:* Evet, üç ayrı yerde kullandım: (1) `IUyelikFiyatStratejisi` arayüzü ve `UyelikStratejiBase` üzerinden `Standart`, `VIP`, `Öğrenci` ve `Kurumsal` paketleri kendi indirim oranını, PT indirimini ve dondurma hakkını hesaplar. (2) `IAiProvider` üzerinden `GeminiAiProvider`, `OpenAiProvider` ve `LocalFallbackAiProvider` aynı arayüzle çalışır. (3) `Kisi` soyut sınıfının `RolBilgisiGetir()` ve `OzetBilgiGetir()` metodları `Uye`, `Antrenor` ve `Personel` sınıflarında ezilir (`override`).
4. **Soru: Kapsülleme (Encapsulation) sadece `{ get; set; }` yazmak mı?**
   - *Cevap:* Hayır. `Kisi` sınıfında backing field'lar (`_tcKimlikNo`, `_eposta`), `Antrenor` ve `Odeme` sınıflarında negatif maaş/tutar atamasını engelleyen setter kontrolleri, `VucutOlcumu`'nda boy/kilo aralık koruması ve `Uyelik` sınıfında durum geçişlerini iş kurallarıyla koruyan `Dondur()`, `Aktiflestir()`, `Yenile()` metodlarıyla gerçek kapsülleme yaptım.
5. **Soru: ML.NET modeli gerçekten makine öğrenmesi mi yapıyor yoksa sabit `if` kuralları mı?**
   - *Cevap:* Gerçek `Microsoft.ML` 4.0 + `FastTree` ikili sınıflandırma (Binary Classification) algoritması kullanıyor. Her üye için 8 sayısal özellik (`KalanGun`, `Son30GunGiris`, `SonGiristenGecenGun`, `DondurmaSayisi`, `ToplamOdemeSayisi`, `Yas`, `PaketKategorisi`, `OlcumKaydiVarMi`) `Concatenate("Features")` ile vektöre dönüştürülüyor, %75 eğitim / %25 test bölünmesiyle eğitilip gerçek `Accuracy` (%92,31), `AUC` (%89,43) ve `F1` (%93,10) metrikleri hesaplanıyor ve model `.zip` dosyası olarak diske kaydediliyor.
6. **Soru: Gemini veya OpenAI API anahtarını koda mı gömdün?**
   - *Cevap:* Hayır, güvenlik kuralı gereği kesinlikle koda ve GitHub'a koymadım. Kullanıcı Ayarlar ekranından kendi anahtarını girdiğinde yalnızca yerel `%LocalAppData%\FitPulseGym\ai-settings.json` dosyasında saklanır ve `.gitignore` ile hariç tutulur.
7. **Soru: İnternet kesilirse veya API anahtarı girilmemişse AI ekranı hata mı veriyor?**
   - *Cevap:* Hayır. `AiCoachService` hata yakalayıp otomatik olarak `LocalFallbackAiProvider` sınıfına geçer (polymorphism + graceful degradation) ve kullanıcıya bilgi notuyla birlikte üyenin gerçek BKİ/hedef/sağlık verilerine göre yanıt üretmeye devam eder.
8. **Soru: Parolaları veritabanında nasıl saklıyorsun?**
   - *Cevap:* Düz metin saklamıyorum. `PasswordHasher` sınıfında her kullanıcı için rastgele 16 byte **Salt** üretip **SHA-256** ile özetliyorum (`SifreHash` + `SifreSalt`).
9. **Soru: `GenericRepository<T>` ve `UnitOfWork` neden kullandın?**
   - *Cevap:* Her tablo için aynı Ekle/Güncelle/Sil/Listele kodlarını tekrar yazmamak için `where T : BaseEntity` kısıtlı tek bir `GenericRepository<T>` yazdım; `UnitOfWork` ise aynı `DbContext` üzerinden yapılan değişiklikleri tek `SaveChanges()` işleminde atomik kaydetmeyi sağlar.
10. **Soru: DevExpress'in standart Windows Forms'tan farkı ne oldu projende?**
    - *Cevap:* Standart `DataGridView` yerine `GridControl` ile hazır arama, sürükle-bırak gruplama, alt toplam ve tek tıkla PDF/Excel export kazandık; ayrıca `RibbonControl`, `AccordionControl`, `ChartControl`, `GaugeControl`, `SchedulerControl`, `XtraReport`, `PdfViewer`, `AlertControl` ve WXI canlı tema/palet desteğiyle kurumsal düzeyde bir masaüstü deneyim elde ettik.
11. **Soru: Resmi `.pdf` çıktısını hangi araçla ürettin?**
    - *Cevap:* DevExpress `XtraReport` kullandım. Ortak kurumsal başlık ve sayfa numarası için `FitPulseRaporBase` soyut sınıfını oluşturup 4 farklı raporu (`UyeProfilRaporu`, `OdemeMakbuzuRaporu`, `AylikFinansRaporu`, `GelisimVeAiRaporu`) ondan türettim ve `ExportToPdf()` sonrası `PdfViewer` bileşeninde canlı gösterdim.
12. **Soru: Rol tabanlı yetkilendirme nasıl çalışıyor?**
    - *Cevap:* Giriş yapan `Personel.Rol` değerine (`Yonetici`, `Resepsiyon`, `Antrenor`) göre `AnaForm` ve modüllerdeki menü ve silme/ayar butonları dinamik kısıtlanır. Örneğin Antrenör üye silme veya kasa tahsilatı yapamaz, yalnızca kendi yetkisindeki ölçüm, takvim ve AI koç ekranlarına erişir.
13. **Soru: Üyelik dondurma iş kuralı nasıl çalışıyor?**
    - *Cevap:* `Uyelik.Dondur(gun, neden)` yalnızca `Aktif` üyeliklerde çalışır, paketin kalan dondurma hakkını (`MaxDondurmaGunu - KullanilanDondurmaGunu`) aşarsa hata fırlatır; geçerliyse durumu `Dondurulmus` yapar, `BitisTarihi`'ni dondurulan gün kadar ileri uzatır ve `UyelikDondurmalari` tablosuna tarihçe kaydı düşer.
14. **Soru: Setup `.exe` dosyasını nasıl oluşturdun?**
    - *Cevap:* `installer/FitPulse.Setup` adında özel bir Windows Kurulum Sihirbazı yazdım. `build-setup.ps1` betiği Release çıktılarını sıkıştırıp sihirbazın içine kaynak olarak gömüyor ve tek parça `FitPulseGym_Setup.exe` üretiyor; kurulum sırasında Masaüstü/Başlat kısayolu ve Windows Program Kaldır kaydı oluşturuyor.
15. **Soru: GitHub'da tek seferde mi yükledin, commit geçmişin nasıl?**
    - *Cevap:* Hayır, projeyi mimari katmanlara göre aşamalı geliştirdim: başlangıç çözümü, Entities, DataAccess, Business, AI, UI çekirdek, UI ileri modüller + PDF, test/doğrulama, installer, dokümantasyon ve son olarak `.NET 10 + DevExpress 26.2.3` yükseltmesi şeklinde 12 anlamlı commit geçmişi bulunuyor.
