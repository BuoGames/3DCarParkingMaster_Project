# UIAnimKit v1.0 - Hızlı Başlangıç

Kod tabanlı (Animator'sız), mobil için GC-free UI animasyon kiti. Unity 6 (6000+) için.

## Kurulum
`Assets/UIAnimKit` klasörünü projeye kopyala (ya da UPM zip'ini Package Manager > Add package from disk ile ekle).
Pencere: **Tools > UIAnimKit > Open UIAnimKit**

## Pencere sekmeleri
- **Animation Presets:** 130+ hazır animasyon, hover önizleme, hız/zaman çubuğu/ease grafiği, kendi preset'ini kaydetme
- **Auto Setup:** seçili panelin çocuklarına otomatik animasyon + sıralı açılış, sahnede oynat
- **Panel Templates:** 30 hazır panel, 8 tema, 6 efekt, animasyonlu önizleme; seçim yoksa otomatik Canvas + Panel oluşturur
- **Selected Object:** seçili objenin tüm animasyonlarını yönet (düzenle, değiştir, sırala, sahnede oynat)
- **UI Optimize:** mobil için gereksiz UI maliyetlerini bul ve düzelt
- **Sprite Tools:** sprite sheet kesme, Auto 9-Slice, Sprite → UI, Frame Anim

## Runtime bileşenleri
UIAnimBase presetleri, AnimSequence, UIPanel, ButtonFeedback, UIStarRating, UICountUp, UIShine, UISunburst, UIConfetti,
UICollectFly, UIProgressBar, UIToast, UIConfirmDialog, UIFrameAnim, UITextFX, UITransition, AnimHooks (ses/haptik).

## Doğrulama (v1.0)
Kod, Unity 6000.0 referans kaynağına karşı Roslyn ile anlamsal olarak denetlendi (Editor ortamı ve oyun build simülasyonu: 0 hata),
mantık testleri geçti (ease, döngü zamanlaması, sprite kesme, 9-slice, şablon verisi, Impact matematiği).
Unity Editor'ün kendisinde (pencere davranışı, importer, sahne) çalıştırma testi yapılamadı.

---

# UIAnimKit

Kod tabanlı, Animator kullanmayan, mobil için GC-free UI animasyon sistemi.

## UIAnimKit penceresi
Menü: Tools > UIAnimKit > Open UIAnimKit (üç sekme: Animation Presets, Auto Setup, Panel Templates)

### Animation Presets sekmesi
- Kartın üstüne gel: önizleme oynar
- Tıkla: yan panelde ayarlar (süre, ease, loop, başlangıç değerleri)
- Çift tıkla veya 'Seçili Objeye Ekle': Hierarchy'de seçili obje(ler)e eklenir (Ctrl+Z geri alır)
- Yıldız: favori

## Hızlı test
1. Bir UI Image / panel / TMP text seç.
2. Add Component > UIAnimKit menüsünden bir preset seç (veya galeriden ekle).
3. Play'e bas. Play On Enable açık olduğu için obje aktif olunca oynar.
4. Component'in sağ üstündeki ⋮ menüsünden Play / Play Reverse / Reset To Origin deneyebilirsin.

## Koddan kullanım
    var anim = panel.GetComponent<UIAnimBase>();
    anim.Play();          // açılış
    anim.PlayReverse();   // kapanış (aynı preset tersten)
    anim.Completed += () => panel.SetActive(false);

## Yeni preset yazmak
    public class MyAnim : UIAnimBase {
        protected override void Reset() { SetDefaults(0.4f, Ease.OutBack); }
        protected override void OnApply(IAnimTarget t, float e) {
            t.SetScale(Vector3.LerpUnclamped(Vector3.zero, t.OriginScale, e));
        }
    }

## Notlar
- Aynı objede birden fazla preset aynı özelliği (örn. scale) sürerse birbirine karışır. Birleşik preset kullan.
- Hedef modu: GameObject (uGUI, TMP, world) veya UIToolkit (UIDocument + element name).

## Paketleme
Menü: Tools > UIAnimKit > Export .unitypackage
Çıkan .unitypackage'ı istediğin oyun projesine import edebilirsin.

## Auto Setup sekmesi (hızlı kurulum)
1. Hierarchy'de paneli seç (örn. WinPanel).
2. Pencere çocukları tarar: Button, Title, Text, Star, Icon olarak sınıflar ve uygun preset önerir.
3. İstediğin preset'i değiştir, Uygula'ya bas. Panel animasyonu + sıralı açılış (AnimSequence) + buton efekti tek Undo adımında eklenir.

## Sequence (Stagger)
AnimSequence: çocuk animasyonlarını sırayla ve gecikmeli başlatır.
    panel.GetComponent<AnimSequence>().Play();         // açılış
    panel.GetComponent<AnimSequence>().PlayReverse();  // kapanış (sıra da tersine döner)
    seq.Completed += () => panel.SetActive(false);
Elemanların Play On Enable ayarı kapalı olmalı (Auto Setup bunu yapar).

## Button Feedback
Add Component > UIAnimKit > Button Feedback. Basınca küçülür, bırakınca zıplar. EventTrigger gerekmez.

## Ses ve Haptik
Her preset ve Button Feedback'te start/end için AudioClip ve haptik (Light/Medium/Heavy) alanı var.
Kendi ses sistemini bağlamak için:
    AnimHooks.SoundHandler = (clip, vol) => MyAudio.PlaySfx(clip, vol);
    AnimHooks.HapticHandler = type => MyHaptics.Play(type);
Ayarlar menüsü için: AnimHooks.SoundEnabled = false; AnimHooks.HapticsEnabled = false;
Android'de VIBRATE izninin manifest'te olduğunu kontrol et.

Satırın üstüne gelince o animasyon mini önizlemede oynar. Sağdaki önizleme, panelinin gerçek yerleşimiyle sıralı açılışı gösterir.

## Panel Templates sekmesi
Hazır Win / Fail / Event / Reward / Pause panelleri. Hierarchy'de bir panel (Canvas içinde) seç, şablon + tema + efekt seç, "Seçili Panele Oluştur"a bas.
- Yıldızlar, Continue, Restart, Claim, Watch Ad, Home, ödül, sayaç gibi alt objeler oluşturulur (TextMeshPro varsa TMP, yoksa legacy Text).
- Temalar: Modern, Candy, Vintage, Neon. Yeni tema/şablon eklemek için PanelModel.cs içindeki PanelLibrary'ye ekle.
- Efektler: Confetti, Gold Sparkles, Falling Stars (UIConfetti: ParticleSystem gerektirmez, her Canvas modunda çalışır, GC üretmez).
- Sprite'lar (yuvarlak kutu, daire, yıldız) koddan üretilip Assets/UIAnimKit/Generated altına kaydedilir.
- "Animasyonları da ekle" açıksa Auto Setup de otomatik uygulanır.

## Mevcut animasyonu değiştirme
Bir objede (veya panelde) animasyon varken Animation Presets veya Auto Setup'tan farklı bir animasyon uygulayınca eskisi silinip yenisi gelir.
- Ayar: "Mevcut animasyonun yerine geçir" (iki sekmede de var, açık gelir, kalıcıdır). Kapatırsan eski davranış: üst üste ekler.
- Eski animasyon bir panelin sıralı açılışında (AnimSequence) ise yenisi aynı sıraya girer; Play On Enable ayarı da korunur.
- Auto Setup'ta animasyonlu objeler "Mevcut: ..." etiketiyle listelenir. Dropdown'dan farklı preset seçince satır otomatik işaretlenir.
- Hepsi tek Undo adımıdır.

---
# v0.6 yenilikleri

## Pencere sekmeleri (Tools > UIAnimKit > Open UIAnimKit)
1. Animation Presets: galeri, hover önizleme, hız ve zaman çubuğu, ease eğrisi grafiği, "Preset Olarak Kaydet" (My Presets)
2. Auto Setup: panel taraması, satır ve sıralı önizleme, "Sahnede Oynat"
3. Panel Templates: 13 şablon (Win, Fail, Event, Reward, Pause, Settings, Shop Offer, Daily Reward, Rate Us, No Internet, Loading, Tutorial Hint, Currency Bar), 4 tema, 5 efekt, telefon/tablet önizlemesi, Skin
4. Selected Object: seçili objenin tüm animasyonları; süre/gecikme düzenle, değiştir, sil, sırayı değiştir (AnimSequence), bileşen ekle, sahnede oynat
5. UI Optimize: gereksiz Raycast Target, Pixel Perfect, Outline/Shadow, Mask, çok Canvas tespiti ve tek tıkla düzeltme

## Sahnede canlı önizleme
Auto Setup ve Selected Object sekmelerindeki "Sahnede Oynat": Play'e basmadan gerçek objede oynatır, bitince objeyi eski haline döndürür.
Parçacık/ses/haptik bileşenleri (UIConfetti, UICollectFly...) sadece Play modunda çalışır.

## My Presets
Bir preset'in ayarlarını değiştir > "Preset Olarak Kaydet". Dosyalar Assets/UIAnimKit/MyPresets altında JSON olarak durur;
projeler arasında bu klasörü kopyalayarak paylaşabilirsin.

## Ekrana göre ofsetler
Custom Motion ve büyük kaydırmalı hazır preset'lerde "Offset Space = Screen Percent": -65 = ekran genişliğinin %65'i. Her çözünürlükte aynı görünür.

## Runtime bileşenleri
- UIPanel: Open() / Close() / Toggle(), karartma (dim), geri tuşu (Android Back/Esc). UIPanel.BackPressed() ile kendi input'una bağlayabilirsin.
  (Yeni Input System kullanıyorsan Esc otomatik algılanmaz; kendi input'undan UIPanel.BackPressed() çağır.)
- UIStarRating: yıldızları sırayla açar. GetComponent<UIStarRating>().Play(2)
- UICountUp: sayıyı sayarak artırır. GetComponent<UICountUp>().Play(1250)
- UIShine: buton üzerinden geçen parlama
- UISunburst: arkada dönen ışık hüzmesi (tek mesh)
- UIConfetti: Confetti / Gold Sparkles / Falling Stars
- UICollectFly: coin/gem uçuşu. Play(kaynakRect, hedefRect). Hedef varışta zıplar.
- UITextFX (TextMeshPro): Typewriter, CharPop, Wave
- UITransition: UITransition.LoadScene("Game", TransitionType.CircleWipe); Run(...) ile kendi akışına bağla

## Skin
Project > Create > UIAnimKit > Skin (veya Panel Templates > Yeni Skin Oluştur). Kendi sprite ve fontlarını koy; şablonlar onlarla oluşur.

## UPM paketi
UIAnimKit_v0.6_UPM.zip içindeki klasör bir Unity Package Manager paketidir:
Window > Package Manager > + > Add package from disk > package.json.
Git deposuna koyarsan "Add package from git URL" ile her projeye eklenir ve güncellemeyi tek tıkla alırsın.

---
# v0.7 yenilikleri

## Sprite Tools sekmesi
Project'te sprite/texture seç, Hierarchy'de hedef paneli seç: sekme ikisini de hatırlar.
- **Slicer:** Sprite sheet'i otomatik (alfa ile ayrı duran görselleri bulur) veya grid ile keser. Önizlemede yanlış kesilen alana tıklayıp hariç tutarsın.
  Ad ön eki, hane sayısı, pivot, mobil import ayarları (mip kapalı, Read/Write kapalı). "Mevcut adları koru" açıkken yeniden kesince eski sprite adları ve referansları bozulmaz.
- **Auto 9-Slice:** Border değerlerini görselden tahmin eder (birbirinin aynı orta sütun/satırlar, yoksa köşe yuvarlaklığı). Önizlemede kılavuz çizgiler, değerler elle düzenlenir.
- **Sprite → UI:** Seçili sprite'ları hedef panele Image olarak dizer (üst üste, yatay, dikey, grid). Ölçek, en büyük kenar sınırı, buton olarak oluşturma.
- **Frame Anim:** Sprite'lardan kare kare animasyon (UIFrameAnim). Doğal sıralama (Frame_2 < Frame_10), FPS, döngü, canlı önizleme.

## UIFrameAnim
Image veya SpriteRenderer üzerinde Animator'sız flipbook. Kod: GetComponent<UIFrameAnim>().Play();

## Progress Bar / Toast / Confirm Dialog
Panel Templates sekmesinde hazır şablonlar:
- UIProgressBar: bar.SetValue(0.7f); bar.AddValue(-0.1f); yumuşak dolum, hasar çubuğu, yüzde yazısı, gradyan, dolunca vurgu.
- UIToast: UIToast.Show("Item collected!"); mesajlar sıraya girer.
- UIConfirmDialog: UIConfirmDialog.Ask("Çıkış", "Emin misin?", () => Application.Quit());
  Dialog sahnede başlangıçta kapalı oluşturulur, Ask() açar. Aynı objede UIPanel varsa onun animasyonu kullanılır.


## Gereksinim
Sprite Slicer ve 9-Slice, Unity'nin Sprite Editor veri API'sini (2D Sprite paketi) reflection ile kullanır; paket yoksa kit yine derlenir, sadece bu iki özellik devre dışı kalır ve sekmede uyarı görünür.

---
# v0.8 yenilikleri

## ~100 yeni animasyon preset'i (toplam 130+)
Yeni kategoriler: Slide, Zoom, Fade, Bounce, Elastic, Rotate, Impact. Win/Fail, Event, Popup, Button, Text, Reward ve Loop kategorilerine de yenileri eklendi.
- **Impact** (yeni tür, `ImpactAnim`): işlem sonunda obje başladığı haline döner. Punch, Jelly, Squash Stretch, Rubber Band, Shake (X/Y/Heavy/Soft), Swing, Wobble, Tada, Heartbeat, Hop, Blink, Flash, Flicker. Loop'ta Idle Heartbeat ve Idle Jelly.
- Custom Impact ile kendi sarsıntı/salınım ayarını yapabilirsin: Scale Punch, Shake, Rotation, Alpha Dip, Frequency, Damping, Rectify.
- Büyük kaydırmalı preset'ler ekran yüzdesiyle çalışır (her çözünürlükte aynı görünür).

## Sprite Tools notları
- İki yol dener: 2D Sprite paketinin API'si, yoksa Unity'nin eski spritesheet API'si. Sekmedeki "Tanı" butonu hangisinin bulunduğunu gösterir.
- Texture henüz Sprite değilse 9-Slice / Sprite → UI / Frame Anim sekmelerinde "Sprite (Single) Yap" butonu çıkar.
- Her işlemin sonucu sekmenin üstünde kalıcı olarak yazar.


---
# v0.9 yenilikleri

## Panel Templates
- **30 şablon** (16 önceki + 14 yeni): Level Start, Revive Offer, Chest Open, Spin Wheel, Starter Bundle, Season Pass, Player Profile, Leaderboard, Tutorial Dialog, Rewarded Ad Offer, HUD Top Bar, Achievement, Update Required, Notification Banner.
  Grup filtresi: Oyun / Ödül ve Mağaza / Genel.
- **8 tema** (Modern, Candy, Vintage, Neon + Ocean, Forest, Sunset, Royal) ve **6 efekt** (Sunburst, Confetti, Gold Sparkles, Falling Stars + Coin Rain, Snow).
- **Animasyonlu önizleme:** Karta gelince şablonun açılış animasyonu ve elemanların sıralı animasyonları oynar. Yan panelde de sürekli döner;
  "ANİMASYON" bölümünden panel animasyonunu değiştirebilir, ters (kapanış) oynatabilir, hangi elemana hangi preset'in gideceğini görebilirsin.
  Seçtiğin panel animasyonu "Panel Oluştur" ile aynen uygulanır.
- **Seçim gerekmez:** Hierarchy'de bir panel seçiliyse içine kurar. Hiçbir şey seçili değilse (ya da seçili obje bir Canvas ise) otomatik yeni bir Panel oluşturur;
  sahnede Canvas yoksa Canvas (1080x1920 Scale With Screen Size) ve EventSystem'i de oluşturur. Üste yaslanan şablonlar (HUD, banner...) ekranın üstüne konur.


## Ses
Preset'lerde, Button Feedback'te ve diğer bileşenlerde ses (AudioClip) ve haptik alanları Inspector'dan elle atanır.
Kendi ses sistemini AnimHooks.SoundHandler ile bağlayabilirsin.
