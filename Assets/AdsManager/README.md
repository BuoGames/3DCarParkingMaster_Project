# Ads Manager — Unity Reklam SDK Yöneticisi

Unity (6000+) için reklam ağı SDK'lerini tek pencereden yöneten bir editör aracı.
SDK'leri otomatik bulur, import eder, güncel olup olmadığını kontrol eder; Ad ID'lerini,
test modunu ve reklam birimlerini tek yerden yönetir.

---

## Kurulum

1. `AdsManager` klasörünü projendeki **`Assets/`** altına kopyala.
   (Yani: `Assets/AdsManager/...`)
2. Unity derlemeyi bitirince üst menüden **`Tools > Ads Manager`** ile pencereyi aç
   (kısayol: `Ctrl/Cmd + Shift + A`).
3. İlk açılışta ayar dosyası otomatik oluşturulur:
   `Assets/AdsManager/Resources/AdsManagerSettings.asset`

> Standart bir Unity projesinde `.asmdef` gerekmez. Projen baştan sona assembly
> definition kullanıyorsa, `Editor` klasörüne bir editor asmdef ekleyebilirsin.

---

## Sekmeler

| Sekme | Ne yapar |
|-------|----------|
| **Dashboard** | Ana ekran: SDK durumları, import/update, proje durumu, global ayarlar, hızlı Ad ID'leri. |
| **Ad Networks** | Her ağın detay kartı: kurulum yöntemi, sürümler, import/update/remove, doküman linkleri. |
| **Ad Units** | Reklam birimlerini ekle/düzenle/sil (ağ, format, platform, canlı + test ID). |
| **Mediation** | Yönetici ağ seçimi (AdMob / AppLovin / ironSource) ve adapter durumları. |
| **Settings** | Test modu, build tipi, platformlar, test cihazları, GDPR/ATT izinleri. |
| **Tools** | Yeniden tarama, EDM4U Force Resolve, config export/import, init script üretimi. |
| **Logs** | Tüm import/güncelleme/hata kayıtları. |

---

## Nasıl çalışıyor?

### SDK tespiti (kurulu mu?)
Üç yöntemle kontrol edilir, biri bile tutarsa "kurulu" sayılır:
- `Packages/manifest.json` içindeki UPM paket adı (örn. Unity Ads, LevelPlay)
- Reflection ile tip kontrolü (örn. `GoogleMobileAds.Api.MobileAds`)
- Proje içindeki bilinen klasör (örn. `Assets/GoogleMobileAds`)

### Sürüm kontrolü
- **GitHub** repo'su olan SDK'ler (AdMob, AppLovin) → en son release (`releases/latest`)
- **UPM** paketleri (Unity Ads, LevelPlay) → Package Manager registry
- Kurulu sürüm ≠ son sürüm ise kartta **"Update Available"** görünür.

### Import (kurulum)
SDK'ler 3 farklı yoldan kurulur:
- **`.unitypackage` indir** (AdMob, AppLovin MAX) → GitHub'dan indirilip otomatik import edilir.
- **Package Manager** (Unity Ads, ironSource/LevelPlay) → tek tıkla eklenir.
- **Manuel** (Mintegral, Chartboost, Pangle) → "Open Page" ile indirme/doküman sayfası açılır.
  (Bu ağlar genelde mediation adapter'ı olarak, yöneticinin arayüzünden eklenir.)

> **"Import All Missing"** sadece otomatik kurulabilen (unitypackage + UPM) SDK'leri sırayla kurar.

---

## Oyun kodundan erişim

Ayarlara ve ID'lere runtime'da şöyle erişebilirsin:

```csharp
using AdsManagerTool;

var s = AdsManagerSettings.Instance;
string bannerId = s.bannerId;
bool test = s.testMode;
```

**Tools > Generate** ile AdMob için örnek bir başlatma scripti üretebilirsin
(`Assets/AdsManager/Generated/AdsInitializer.cs`). AdMob kurulduktan sonra
Player Settings > Scripting Define Symbols'a `ADSMANAGER_ADMOB` ekleyip aktif et.

---

## Yeni bir SDK eklemek

`Editor/Core/SdkRegistry.cs` dosyasına bir `SdkDefinition` eklemen yeterli:

```csharp
new SdkDefinition {
    id = "yeniag",
    displayName = "Yeni Ağ",
    packageLabel = "com.yeniag.sdk",
    iconChar = "Y",
    iconColor = new Color(0.5f, 0.3f, 0.9f),
    installMethod = InstallMethod.DownloadUnityPackage, // veya UnityPackageManager / OpenUrl
    githubRepo = "owner/repo",            // sürüm + indirme için
    typeFullName = "YeniAg.Sdk",          // tespit için (opsiyonel)
    folderMarkers = new[] { "YeniAg" },   // tespit için (opsiyonel)
    docsUrl = "https://..."
},
```

---

## Notlar & uyarılar

- **GitHub/indirme linkleri** zamanla değişebilir. Bir link eskiyse `SdkRegistry.cs`
  içinde ilgili alanı güncellemen yeterli; başka yere dokunman gerekmez.
- GitHub API'nin saatlik limiti vardır (giriş yapmadan 60 istek/saat). Araç, versiyon
  kontrolünü oturumda bir kez otomatik yapar; "Check Updates" ile elle tetikleyebilirsin.
- `.unitypackage` indirmeleri `Library/AdsManagerDownloads/` altına kaydedilir
  (Tools > Open ile açılır).
- Android bağımlılıkları için SDK'ler **EDM4U (External Dependency Manager)** kullanır;
  kurulumdan sonra **Tools > Resolve** ile çözebilirsin.
