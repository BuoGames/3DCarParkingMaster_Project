using System.Collections.Generic;
using UnityEngine;

namespace UIAnimKit.EditorTools
{
    public enum ElemKind { Title, Label, Star, Button, Pill, Icon, Close }
    public enum ColorRole { Title, Text, Primary, Secondary, Accent, Star, Pill, OnPrimary, OnSecondary, OnAccent }
    public enum EffectChoice { None, Confetti, GoldSparkles, FallingStars, Sunburst, CoinRain, Snow }

    /// <summary>Şablondaki tek bir eleman. Konum/boyut panel merkezine göre, canvas biriminde (y yukarı).</summary>
    public sealed class ElemSpec
    {
        public string Name;
        public ElemKind Kind;
        public Vector2 Pos, Size;
        public string Text;
        public ColorRole Role;
        public ColorRole TextRole;
        public float Rot;
        public float Font = 40f;
        public int CountTo;           // > 0 ise yazı sayarak artar (UICountUp)
        public string CountFormat = "{0}";
    }

    public sealed class PanelSpec
    {
        public string Id, Name, Description;
        public Vector2 Size;
        public List<ElemSpec> Elems = new List<ElemSpec>();
        public string DefaultAnim;                                   // önerilen panel animasyonu (preset sınıf adı)
        public EffectChoice[] DefaultEffects = new EffectChoice[0];
        public bool HasBackground = true;                            // panel zemini + çerçeve
        public bool IsPopup = true;                                  // UIPanel (Open/Close + dim) eklenebilir
        public bool StarRating;                                      // UIStarRating eklenebilir
        public string Behavior;                                      // "toast" | "confirm" | "progress": ilgili runtime bileşeni bağlanır
        public bool AutoAnim = true;                                 // Auto Setup ile çocuklara animasyon eklensin mi
        public string Group = "Genel";                               // galeride filtre grubu
        public string Dock = "center";                               // otomatik oluşturulurken konum: center | top
    }

    public sealed class PanelTheme
    {
        public string Name;
        public Color PanelBg, PanelBorder, Title, Text, Primary, OnPrimary, Secondary, OnSecondary, Accent, OnAccent, Star, Pill;
        public float BorderWidth = 5f;

        public Color Get(ColorRole r)
        {
            switch (r)
            {
                case ColorRole.Title: return Title;
                case ColorRole.Text: return Text;
                case ColorRole.Primary: return Primary;
                case ColorRole.Secondary: return Secondary;
                case ColorRole.Accent: return Accent;
                case ColorRole.Star: return Star;
                case ColorRole.Pill: return Pill;
                case ColorRole.OnPrimary: return OnPrimary;
                case ColorRole.OnSecondary: return OnSecondary;
                default: return OnAccent;
            }
        }
    }

    /// <summary>
    /// Hazır panel şablonları ve temalar. Yeni şablon eklemek için BuildTemplates'e bir PanelSpec eklemek yeterli;
    /// hem önizleme hem oluşturucu aynı veriyi kullanır.
    /// </summary>
    public static class PanelLibrary
    {
        public static readonly List<PanelTheme> Themes = BuildThemes();
        public static readonly List<PanelSpec> Templates = BuildTemplates();

        static Color H(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }

        static List<PanelTheme> BuildThemes()
        {
            return new List<PanelTheme>
            {
                new PanelTheme { Name = "Modern", BorderWidth = 4f,
                    PanelBg = H("#1F2A3A"), PanelBorder = H("#3FA79C"), Title = H("#FFFFFF"), Text = H("#AEB9C7"),
                    Primary = H("#3FA79C"), OnPrimary = H("#FFFFFF"), Secondary = H("#E2B659"), OnSecondary = H("#2A2110"),
                    Accent = H("#E2B659"), OnAccent = H("#2A2110"), Star = H("#FFD166"), Pill = H("#2B394D") },

                new PanelTheme { Name = "Candy", BorderWidth = 6f,
                    PanelBg = H("#FFF1F7"), PanelBorder = H("#FF7EB6"), Title = H("#D6336C"), Text = H("#7A4A63"),
                    Primary = H("#FF5CA8"), OnPrimary = H("#FFFFFF"), Secondary = H("#7C5CFF"), OnSecondary = H("#FFFFFF"),
                    Accent = H("#FF9F1C"), OnAccent = H("#FFFFFF"), Star = H("#FFC400"), Pill = H("#FFD9EA") },

                new PanelTheme { Name = "Vintage", BorderWidth = 6f,
                    PanelBg = H("#F1E5CB"), PanelBorder = H("#5B3A29"), Title = H("#5B3A29"), Text = H("#6B513D"),
                    Primary = H("#B5651D"), OnPrimary = H("#FBF3E1"), Secondary = H("#5E7D5A"), OnSecondary = H("#FBF3E1"),
                    Accent = H("#8C2F2B"), OnAccent = H("#FBF3E1"), Star = H("#C9962B"), Pill = H("#E3D2AE") },

                new PanelTheme { Name = "Neon", BorderWidth = 4f,
                    PanelBg = H("#0E0F1A"), PanelBorder = H("#00E5FF"), Title = H("#00E5FF"), Text = H("#9AA4C7"),
                    Primary = H("#FF2E93"), OnPrimary = H("#FFFFFF"), Secondary = H("#00E5FF"), OnSecondary = H("#06222B"),
                    Accent = H("#B8FF2E"), OnAccent = H("#10210A"), Star = H("#FFE600"), Pill = H("#1B1D33") },

                new PanelTheme { Name = "Ocean", BorderWidth = 4f,
                    PanelBg = H("#0F2A43"), PanelBorder = H("#4FC3F7"), Title = H("#FFFFFF"), Text = H("#9CC3E0"),
                    Primary = H("#1E88E5"), OnPrimary = H("#FFFFFF"), Secondary = H("#26C6DA"), OnSecondary = H("#04262B"),
                    Accent = H("#FFCA28"), OnAccent = H("#2A2005"), Star = H("#FFD54F"), Pill = H("#164266") },

                new PanelTheme { Name = "Forest", BorderWidth = 5f,
                    PanelBg = H("#1B3A2A"), PanelBorder = H("#8BC34A"), Title = H("#F1F8E9"), Text = H("#A5C9A1"),
                    Primary = H("#43A047"), OnPrimary = H("#FFFFFF"), Secondary = H("#FFB300"), OnSecondary = H("#2A1E00"),
                    Accent = H("#FFB300"), OnAccent = H("#2A1E00"), Star = H("#FFD54F"), Pill = H("#25503A") },

                new PanelTheme { Name = "Sunset", BorderWidth = 5f,
                    PanelBg = H("#3A1F3D"), PanelBorder = H("#FF7043"), Title = H("#FFE0B2"), Text = H("#D1A3C8"),
                    Primary = H("#FF7043"), OnPrimary = H("#FFFFFF"), Secondary = H("#AB47BC"), OnSecondary = H("#FFFFFF"),
                    Accent = H("#FFCA28"), OnAccent = H("#2A2005"), Star = H("#FFD54F"), Pill = H("#502B54") },

                new PanelTheme { Name = "Royal", BorderWidth = 6f,
                    PanelBg = H("#2B1B4D"), PanelBorder = H("#FFC107"), Title = H("#FFD54F"), Text = H("#C5B3E6"),
                    Primary = H("#7E57C2"), OnPrimary = H("#FFFFFF"), Secondary = H("#FFC107"), OnSecondary = H("#2B1B00"),
                    Accent = H("#FFC107"), OnAccent = H("#2B1B00"), Star = H("#FFD54F"), Pill = H("#3B2A66") }
            };
        }

        // ---- Eleman kısayolları ----
        static ElemSpec Title(string name, string text, float x, float y, float w, float h, float font)
        { return new ElemSpec { Name = name, Kind = ElemKind.Title, Text = text, Pos = new Vector2(x, y), Size = new Vector2(w, h), Font = font, Role = ColorRole.Title }; }

        static ElemSpec Label(string name, string text, float x, float y, float w, float h, float font, ColorRole role = ColorRole.Text)
        { return new ElemSpec { Name = name, Kind = ElemKind.Label, Text = text, Pos = new Vector2(x, y), Size = new Vector2(w, h), Font = font, Role = role }; }

        static ElemSpec Counter(ElemSpec e, int to, string format) { e.CountTo = to; e.CountFormat = format; return e; }

        static ElemSpec Star(string name, float x, float y, float size, float rot)
        { return new ElemSpec { Name = name, Kind = ElemKind.Star, Pos = new Vector2(x, y), Size = new Vector2(size, size), Rot = rot, Role = ColorRole.Star }; }

        static ElemSpec Btn(string name, string text, float x, float y, float w, float h, bool primary, float font = 44f)
        {
            return new ElemSpec
            {
                Name = name, Kind = ElemKind.Button, Text = text, Pos = new Vector2(x, y), Size = new Vector2(w, h), Font = font,
                Role = primary ? ColorRole.Primary : ColorRole.Secondary,
                TextRole = primary ? ColorRole.OnPrimary : ColorRole.OnSecondary
            };
        }

        static ElemSpec Pill(string name, float x, float y, float w, float h, ColorRole role = ColorRole.Pill, string text = null, float font = 28f, ColorRole textRole = ColorRole.Text)
        { return new ElemSpec { Name = name, Kind = ElemKind.Pill, Text = text, Pos = new Vector2(x, y), Size = new Vector2(w, h), Role = role, TextRole = textRole, Font = font }; }

        static ElemSpec Icon(string name, float x, float y, float size, string text, float font, ColorRole role = ColorRole.Accent, ColorRole textRole = ColorRole.OnAccent)
        { return new ElemSpec { Name = name, Kind = ElemKind.Icon, Text = text, Pos = new Vector2(x, y), Size = new Vector2(size, size), Font = font, Role = role, TextRole = textRole }; }

        static ElemSpec Close(string name, float x, float y, float size)
        { return new ElemSpec { Name = name, Kind = ElemKind.Close, Text = "X", Pos = new Vector2(x, y), Size = new Vector2(size, size), Font = 40f, Role = ColorRole.Accent, TextRole = ColorRole.OnAccent }; }

        static ElemSpec AdBadge(float x, float y)
        { return Pill("Badge_Ad", x, y, 84, 44, ColorRole.Accent, "AD", 26f, ColorRole.OnAccent); }

        static PanelSpec Spec(string id, string name, float w, float h, string anim, string desc, params EffectChoice[] fx)
        { return new PanelSpec { Id = id, Name = name, Size = new Vector2(w, h), DefaultAnim = anim, Description = desc, DefaultEffects = fx }; }

        static List<PanelSpec> BuildTemplates()
        {
            var list = new List<PanelSpec>();

            // ---------------------------------------------------------------- Win
            var win = Spec("win", "Win Panel", 780, 1000, "WinPanelPop",
                "Başlık, 3 yıldız (sırayla açılır), sayarak artan ödül, Watch Ad x2, Continue ve Restart.",
                EffectChoice.Sunburst, EffectChoice.Confetti);
            win.StarRating = true;
            win.Elems.AddRange(new[]
            {
                Title("Title", "LEVEL COMPLETE", 0, 400, 680, 110, 64),
                Star("Star_1", -200, 225, 170, 12), Star("Star_2", 0, 265, 220, 0), Star("Star_3", 200, 225, 170, -12),
                Pill("Reward_Bg", 0, 45, 380, 110),
                Icon("Reward_Icon", -125, 45, 72, "$", 36),
                Counter(Label("Reward_Text", "+250", 40, 45, 200, 100, 56, ColorRole.Accent), 250, "+{0}"),
                Btn("Btn_WatchAd", "WATCH AD  x2", 0, -120, 560, 120, false),
                AdBadge(215, -70),
                Btn("Btn_Continue", "CONTINUE", 0, -275, 560, 120, true),
                Btn("Btn_Restart", "RESTART", 0, -405, 260, 80, false, 32f)
            });
            list.Add(win);

            // ---------------------------------------------------------------- Fail
            var fail = Spec("fail", "Fail Panel", 780, 960, "FailPanelDrop", "Başlık, mesaj, Revive (Watch Ad), Restart ve Home.");
            fail.Elems.AddRange(new[]
            {
                Title("Title", "LEVEL FAILED", 0, 370, 680, 110, 64),
                Icon("Fail_Icon", 0, 170, 200, "X", 110),
                Label("Message", "So close! Try again?", 0, 15, 640, 70, 38),
                Btn("Btn_Revive", "REVIVE  (WATCH AD)", 0, -130, 560, 120, false),
                AdBadge(215, -80),
                Btn("Btn_Restart", "RESTART", 0, -280, 560, 120, true),
                Btn("Btn_Home", "HOME", 0, -400, 260, 80, false, 32f)
            });
            list.Add(fail);

            // ---------------------------------------------------------------- Event
            var ev = Spec("event", "Event Panel", 780, 1040, "EventSlideLeft",
                "Başlık, sayaç, 3 ödül, Claim, Watch Ad ve kapat butonu.", EffectChoice.FallingStars);
            ev.Elems.AddRange(new[]
            {
                Title("Title", "SPECIAL EVENT", 0, 440, 600, 110, 60),
                Close("Btn_Close", 335, 450, 84),
                Label("Subtitle", "Collect rewards before time runs out!", 0, 330, 660, 70, 32),
                Pill("Timer_Bg", 0, 235, 330, 84),
                Label("Timer_Text", "02:15:30", 0, 235, 300, 80, 44, ColorRole.Accent),
                Icon("Reward_1", -225, 60, 160, "x100", 36, ColorRole.Accent, ColorRole.OnAccent),
                Icon("Reward_2", 0, 60, 160, "x5", 40, ColorRole.Primary, ColorRole.OnPrimary),
                Icon("Reward_3", 225, 60, 160, "x1", 40, ColorRole.Secondary, ColorRole.OnSecondary),
                Btn("Btn_Claim", "CLAIM", 0, -170, 560, 120, true),
                Btn("Btn_WatchAd", "WATCH AD", 0, -310, 560, 120, false),
                AdBadge(215, -260)
            });
            list.Add(ev);

            // ---------------------------------------------------------------- Reward
            var reward = Spec("reward", "Reward Popup", 700, 940, "PopupPop",
                "Büyük ödül ikonu, sayarak artan miktar, Claim ve Claim x2 (Watch Ad).",
                EffectChoice.Sunburst, EffectChoice.GoldSparkles);
            reward.Elems.AddRange(new[]
            {
                Title("Title", "YOU GOT!", 0, 380, 600, 110, 70),
                Icon("Reward_Icon", 0, 150, 280, "$", 150),
                Counter(Label("Reward_Text", "x500", 0, -70, 500, 110, 76, ColorRole.Accent), 500, "x{0}"),
                Btn("Btn_Claim", "CLAIM", 0, -230, 520, 120, true),
                Btn("Btn_WatchAd", "CLAIM x2", 0, -370, 520, 110, false),
                AdBadge(200, -320)
            });
            list.Add(reward);

            // ---------------------------------------------------------------- Pause
            var pause = Spec("pause", "Pause Panel", 700, 960, "PopupPop", "Resume, Restart, Home ve ses/haptik butonları.");
            pause.Elems.AddRange(new[]
            {
                Title("Title", "PAUSED", 0, 385, 600, 110, 70),
                Btn("Btn_Resume", "RESUME", 0, 170, 520, 120, true),
                Btn("Btn_Restart", "RESTART", 0, 20, 520, 120, false),
                Btn("Btn_Home", "HOME", 0, -130, 520, 120, false),
                Btn("Btn_Sound", "SOUND", -140, -300, 240, 90, false, 32f),
                Btn("Btn_Haptic", "HAPTIC", 140, -300, 240, 90, false, 32f)
            });
            list.Add(pause);

            // ---------------------------------------------------------------- Settings
            var settings = Spec("settings", "Settings", 700, 900, "PopupPop", "Ses, müzik, haptik satırları, dil ve gizlilik.");
            settings.Elems.AddRange(new[]
            {
                Title("Title", "SETTINGS", 0, 370, 600, 100, 60),
                Close("Btn_Close", 305, 385, 80),
                Pill("Row_Sound_Bg", 0, 200, 580, 100),
                Label("Row_Sound_Text", "SOUND", -130, 200, 260, 80, 38, ColorRole.Title),
                Btn("Btn_Sound", "ON", 190, 200, 170, 70, true, 32f),
                Pill("Row_Music_Bg", 0, 70, 580, 100),
                Label("Row_Music_Text", "MUSIC", -130, 70, 260, 80, 38, ColorRole.Title),
                Btn("Btn_Music", "ON", 190, 70, 170, 70, true, 32f),
                Pill("Row_Haptic_Bg", 0, -60, 580, 100),
                Label("Row_Haptic_Text", "HAPTIC", -130, -60, 260, 80, 38, ColorRole.Title),
                Btn("Btn_Haptic", "ON", 190, -60, 170, 70, true, 32f),
                Btn("Btn_Language", "LANGUAGE: EN", 0, -210, 580, 100, false, 36f),
                Btn("Btn_Privacy", "PRIVACY POLICY", 0, -340, 360, 80, false, 28f)
            });
            list.Add(settings);

            // ---------------------------------------------------------------- Shop / Offer
            var shop = Spec("shop", "Shop Offer", 780, 1040, "PopupPop",
                "Özel teklif: ürün ikonu, indirim rozeti, fiyatlar ve satın alma butonu.", EffectChoice.GoldSparkles);
            shop.Elems.AddRange(new[]
            {
                Title("Title", "SPECIAL OFFER", 0, 440, 640, 110, 60),
                Close("Btn_Close", 335, 450, 84),
                Icon("Item_Icon", 0, 210, 300, "x1000", 64),
                Pill("Badge_Discount", 190, 330, 170, 64, ColorRole.Accent, "-50%", 34f, ColorRole.OnAccent),
                Label("Item_Desc", "+ NO ADS FOREVER", 0, 20, 660, 70, 40),
                Label("Old_Price", "$9.99", -100, -70, 220, 60, 34),
                Label("New_Price", "$4.99", 110, -70, 280, 90, 56, ColorRole.Accent),
                Btn("Btn_Buy", "BUY NOW", 0, -250, 560, 120, true),
                Btn("Btn_Later", "NO THANKS", 0, -400, 280, 80, false, 32f)
            });
            list.Add(shop);

            // ---------------------------------------------------------------- Daily Reward
            var daily = Spec("daily", "Daily Reward", 780, 1120, "PopupPop", "7 günlük ödül takvimi, Claim ve Claim x2.");
            daily.Elems.AddRange(new[]
            {
                Title("Title", "DAILY REWARD", 0, 490, 640, 110, 60),
                Close("Btn_Close", 335, 500, 84),
                Icon("Day_1", -270, 260, 150, "D1", 40, ColorRole.Accent, ColorRole.OnAccent),
                Icon("Day_2", -90, 260, 150, "D2", 40, ColorRole.Primary, ColorRole.OnPrimary),
                Icon("Day_3", 90, 260, 150, "D3", 40, ColorRole.Secondary, ColorRole.OnSecondary),
                Icon("Day_4", 270, 260, 150, "D4", 40, ColorRole.Accent, ColorRole.OnAccent),
                Icon("Day_5", -180, 60, 150, "D5", 40, ColorRole.Primary, ColorRole.OnPrimary),
                Icon("Day_6", 0, 60, 150, "D6", 40, ColorRole.Secondary, ColorRole.OnSecondary),
                Icon("Day_7", 180, 60, 170, "D7", 44, ColorRole.Accent, ColorRole.OnAccent),
                Btn("Btn_Claim", "CLAIM", 0, -210, 560, 120, true),
                Btn("Btn_WatchAd", "CLAIM x2", 0, -350, 560, 120, false),
                AdBadge(215, -300),
                Label("Footer", "Come back tomorrow for more!", 0, -480, 640, 60, 30)
            });
            list.Add(daily);

            // ---------------------------------------------------------------- Rate Us
            var rate = Spec("rate", "Rate Us", 700, 800, "PopupPop", "5 yıldız, Rate Us ve Maybe Later.");
            rate.Elems.AddRange(new[]
            {
                Title("Title", "ENJOYING THE GAME?", 0, 300, 620, 100, 52),
                Star("Star_1", -240, 120, 110, 0), Star("Star_2", -120, 120, 110, 0), Star("Star_3", 0, 120, 110, 0),
                Star("Star_4", 120, 120, 110, 0), Star("Star_5", 240, 120, 110, 0),
                Label("Message", "Tap a star to rate us!", 0, -20, 600, 70, 34),
                Btn("Btn_Rate", "RATE US", 0, -170, 520, 120, true),
                Btn("Btn_Later", "MAYBE LATER", 0, -300, 320, 80, false, 32f)
            });
            list.Add(rate);

            // ---------------------------------------------------------------- No Internet
            var noNet = Spec("nonet", "No Internet", 700, 700, "PopupPop", "Uyarı ikonu, mesaj ve Retry.");
            noNet.Elems.AddRange(new[]
            {
                Title("Title", "NO CONNECTION", 0, 250, 600, 100, 52),
                Icon("Warn_Icon", 0, 60, 180, "!", 100),
                Label("Message", "Please check your internet and try again.", 0, -100, 600, 100, 32),
                Btn("Btn_Retry", "RETRY", 0, -230, 480, 110, true)
            });
            list.Add(noNet);

            // ---------------------------------------------------------------- Loading
            var loading = Spec("loading", "Loading", 700, 460, "PopupPop", "Başlık, ilerleme çubuğu ve ipucu yazısı.");
            loading.IsPopup = false;
            loading.Elems.AddRange(new[]
            {
                Title("Title", "LOADING", 0, 150, 500, 90, 56),
                Pill("Loading_Bg", 0, 10, 560, 44),
                Pill("Loading_Fill", -112, 10, 336, 44, ColorRole.Primary),
                Label("Tip", "Tip: Collect stars for bonus rewards!", 0, -110, 620, 80, 30)
            });
            list.Add(loading);

            // ---------------------------------------------------------------- Tutorial hint
            var tutorial = Spec("tutorial", "Tutorial Hint", 600, 320, "IdlePulse", "Dokunma ikonu ve ipucu yazısı (zemin yok).");
            tutorial.HasBackground = false;
            tutorial.IsPopup = false;
            tutorial.Elems.AddRange(new[]
            {
                Icon("Tap_Icon", 0, 60, 120, "TAP", 30),
                Label("Hint", "Tap to continue", 0, -90, 520, 70, 38, ColorRole.Title)
            });
            list.Add(tutorial);

            // ---------------------------------------------------------------- Currency bar
            var bar = Spec("currency", "Currency Bar", 900, 120, "FadeInAnim", "Coin ve gem sayaçları (Collect Fly hedefi olarak kullan).");
            bar.HasBackground = false;
            bar.IsPopup = false;
            bar.Elems.AddRange(new[]
            {
                Pill("Coin_Bg", -210, 0, 380, 90),
                Icon("Coin_Icon", -340, 0, 70, "$", 36),
                Label("Coin_Text", "1,250", -190, 0, 220, 80, 44, ColorRole.Title),
                Pill("Gem_Bg", 210, 0, 380, 90),
                Icon("Gem_Icon", 80, 0, 70, "G", 36, ColorRole.Primary, ColorRole.OnPrimary),
                Label("Gem_Text", "85", 230, 0, 220, 80, 44, ColorRole.Title)
            });
            list.Add(bar);

            // ---------------------------------------------------------------- Toast
            var toast = Spec("toast", "Toast", 700, 140, null, "Kısa bildirim mesajı. Kod: UIToast.Show(\"Mesaj\");");
            toast.HasBackground = false;
            toast.IsPopup = false;
            toast.AutoAnim = false;
            toast.Behavior = "toast";
            toast.Elems.AddRange(new[]
            {
                Pill("Toast_Bg", 0, 0, 700, 120),
                Label("Toast_Text", "Item collected!", 0, 0, 620, 100, 40, ColorRole.Title)
            });
            list.Add(toast);

            // ---------------------------------------------------------------- Confirm dialog
            var confirm = Spec("confirm", "Confirm Dialog", 700, 520, "PopupPop",
                "Onay penceresi. Kod: UIConfirmDialog.Ask(\"Başlık\", \"Mesaj\", () => ...);");
            confirm.Behavior = "confirm";
            confirm.Elems.AddRange(new[]
            {
                Title("Title", "ARE YOU SURE?", 0, 190, 600, 90, 52),
                Label("Message", "Do you really want to quit?", 0, 50, 600, 140, 36),
                Btn("Btn_Cancel", "CANCEL", -165, -160, 300, 110, false, 40f),
                Btn("Btn_Confirm", "YES", 165, -160, 300, 110, true, 40f)
            });
            list.Add(confirm);

            // ---------------------------------------------------------------- Progress bar
            var progress = Spec("progress", "Progress Bar", 700, 120, null, "Yumuşak dolan ilerleme çubuğu. Kod: bar.SetValue(0.7f);");
            progress.HasBackground = false;
            progress.IsPopup = false;
            progress.AutoAnim = false;
            progress.Behavior = "progress";
            progress.Elems.AddRange(new[]
            {
                Pill("Bar_Bg", 0, 0, 620, 56),
                Pill("Bar_Fill", -124, 0, 372, 56, ColorRole.Primary),
                Label("Bar_Label", "60%", 0, 0, 200, 56, 30, ColorRole.Title)
            });
            list.Add(progress);

            // ================================================================ Yeni şablonlar
            // ---------------------------------------------------------------- Level start
            var levelStart = Spec("levelstart", "Level Start", 780, 1000, "PopupPop", "Level numarası, hedefler, hamle sayısı, booster slotları ve Start.");
            levelStart.Elems.AddRange(new[]
            {
                Title("Title", "LEVEL 12", 0, 410, 640, 110, 64),
                Close("Btn_Close", 335, 430, 84),
                Label("Goal_Title", "GOALS", 0, 290, 500, 60, 34),
                Icon("Goal_1", -200, 165, 130, "x20", 34, ColorRole.Accent, ColorRole.OnAccent),
                Icon("Goal_2", 0, 165, 130, "x15", 34, ColorRole.Primary, ColorRole.OnPrimary),
                Icon("Goal_3", 200, 165, 130, "x10", 34, ColorRole.Secondary, ColorRole.OnSecondary),
                Label("Moves", "MOVES: 25", 0, 40, 500, 70, 40, ColorRole.Title),
                Icon("Booster_1", -180, -100, 110, "+", 50, ColorRole.Pill, ColorRole.Title),
                Icon("Booster_2", 0, -100, 110, "+", 50, ColorRole.Pill, ColorRole.Title),
                Icon("Booster_3", 180, -100, 110, "+", 50, ColorRole.Pill, ColorRole.Title),
                Btn("Btn_Start", "START", 0, -300, 560, 130, true, 56f)
            });
            list.Add(levelStart);

            // ---------------------------------------------------------------- Revive offer
            var revive = Spec("revive", "Revive Offer", 780, 960, "PopupPop", "Geri sayım, reklamla devam et ve vazgeç butonları.");
            revive.Elems.AddRange(new[]
            {
                Title("Title", "CONTINUE?", 0, 370, 600, 110, 64),
                Icon("Timer_Ring", 0, 150, 260, "5", 140),
                Label("Message", "Watch an ad to revive!", 0, -50, 640, 80, 38),
                Btn("Btn_Revive", "REVIVE  (FREE)", 0, -190, 560, 130, true, 48f),
                AdBadge(215, -135),
                Btn("Btn_NoThanks", "NO THANKS", 0, -350, 300, 80, false, 32f)
            });
            list.Add(revive);

            // ---------------------------------------------------------------- Chest open
            var chest = Spec("chest", "Chest Open", 780, 1000, "PopupPop", "Sandık, ödül önizlemesi, Open ve Open x2 (reklam).", EffectChoice.GoldSparkles);
            chest.Elems.AddRange(new[]
            {
                Title("Title", "TREASURE CHEST", 0, 410, 680, 110, 60),
                Icon("Chest_Icon", 0, 190, 300, "CHEST", 56),
                Icon("Reward_1", -200, -50, 130, "x50", 34, ColorRole.Accent, ColorRole.OnAccent),
                Icon("Reward_2", 0, -50, 130, "x5", 40, ColorRole.Primary, ColorRole.OnPrimary),
                Icon("Reward_3", 200, -50, 130, "x1", 40, ColorRole.Secondary, ColorRole.OnSecondary),
                Btn("Btn_Open", "OPEN", 0, -240, 560, 130, true, 56f),
                Btn("Btn_WatchAd", "OPEN x2", 0, -385, 560, 110, false),
                AdBadge(215, -335)
            });
            list.Add(chest);

            // ---------------------------------------------------------------- Spin wheel
            var spin = Spec("spin", "Spin Wheel", 780, 1100, "PopupPop", "8 dilimli çark, işaretçi, Spin ve bedava dönüş (reklam).", EffectChoice.GoldSparkles);
            var spinElems = new List<ElemSpec>
            {
                Title("Title", "LUCKY SPIN", 0, 480, 640, 110, 60),
                Close("Btn_Close", 335, 490, 84),
                Icon("Wheel", 0, 120, 520, "", 0, ColorRole.Secondary, ColorRole.OnSecondary)
            };
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                bool even = i % 2 == 0;
                spinElems.Add(Icon("Slot_" + (i + 1), Mathf.Cos(a) * 190f, 120f + Mathf.Sin(a) * 190f, 96f,
                    even ? "x10" : "x50", 28f, even ? ColorRole.Accent : ColorRole.Primary, even ? ColorRole.OnAccent : ColorRole.OnPrimary));
            }
            spinElems.Add(Icon("Hub", 0, 120, 120, "SPIN", 30, ColorRole.Pill, ColorRole.Title));
            spinElems.Add(Icon("Pointer", 0, 410, 70, "V", 36, ColorRole.Primary, ColorRole.OnPrimary));
            spinElems.Add(Btn("Btn_Spin", "SPIN", 0, -250, 560, 130, true, 56f));
            spinElems.Add(Btn("Btn_WatchAd", "FREE SPIN", 0, -395, 560, 110, false));
            spinElems.Add(AdBadge(215, -345));
            spin.Elems.AddRange(spinElems);
            list.Add(spin);

            // ---------------------------------------------------------------- Offer bundle
            var bundle = Spec("bundle", "Starter Bundle", 780, 1040, "PopupPop", "3 ürünlük paket, indirim rozeti, fiyat ve satın alma.", EffectChoice.GoldSparkles);
            bundle.Elems.AddRange(new[]
            {
                Title("Title", "STARTER PACK", 0, 440, 640, 110, 60),
                Close("Btn_Close", 335, 450, 84),
                Icon("Item_1", -230, 215, 190, "x500", 44, ColorRole.Accent, ColorRole.OnAccent),
                Icon("Item_2", 0, 215, 190, "x20", 48, ColorRole.Primary, ColorRole.OnPrimary),
                Icon("Item_3", 230, 215, 190, "x3", 52, ColorRole.Secondary, ColorRole.OnSecondary),
                Pill("Badge_Discount", 250, 365, 170, 64, ColorRole.Accent, "-70%", 34f, ColorRole.OnAccent),
                Label("Value", "VALUE $29.99", 0, 50, 640, 70, 36),
                Label("Price", "$4.99", 0, -60, 500, 110, 76, ColorRole.Accent),
                Btn("Btn_Buy", "BUY", 0, -230, 560, 130, true, 56f),
                Btn("Btn_Later", "NO THANKS", 0, -390, 280, 80, false, 32f)
            });
            list.Add(bundle);

            // ---------------------------------------------------------------- Season pass
            var season = Spec("season", "Season Pass", 780, 1100, "PopupPop", "Sezon seviyesi, ilerleme çubuğu, ücretsiz ve premium ödül sıraları.");
            season.Elems.AddRange(new[]
            {
                Title("Title", "SEASON PASS", 0, 490, 640, 110, 60),
                Close("Btn_Close", 335, 500, 84),
                Label("Level", "LEVEL 7", 0, 385, 400, 70, 40, ColorRole.Accent),
                Pill("Bar_Bg", 0, 305, 620, 50),
                Pill("Bar_Fill", -110, 305, 400, 50, ColorRole.Primary),
                Label("Bar_Label", "7 / 10", 0, 305, 200, 50, 28, ColorRole.Title),
                Label("Free_Title", "FREE", -300, 205, 150, 40, 26),
                Icon("Free_1", -240, 130, 130, "x100", 32, ColorRole.Accent, ColorRole.OnAccent),
                Icon("Free_2", -80, 130, 130, "x5", 40, ColorRole.Accent, ColorRole.OnAccent),
                Icon("Free_3", 80, 130, 130, "x1", 40, ColorRole.Accent, ColorRole.OnAccent),
                Icon("Free_4", 240, 130, 130, "BOX", 30, ColorRole.Accent, ColorRole.OnAccent),
                Label("Premium_Title", "PREMIUM", -280, -10, 190, 40, 26),
                Icon("Premium_1", -240, -85, 130, "x300", 32, ColorRole.Secondary, ColorRole.OnSecondary),
                Icon("Premium_2", -80, -85, 130, "x20", 36, ColorRole.Secondary, ColorRole.OnSecondary),
                Icon("Premium_3", 80, -85, 130, "x5", 40, ColorRole.Secondary, ColorRole.OnSecondary),
                Icon("Premium_4", 240, -85, 130, "SKIN", 28, ColorRole.Secondary, ColorRole.OnSecondary),
                Btn("Btn_Premium", "GET PREMIUM", 0, -290, 560, 120, true),
                Btn("Btn_Claim", "CLAIM ALL", 0, -425, 560, 110, false)
            });
            list.Add(season);

            // ---------------------------------------------------------------- Profile
            var profile = Spec("profile", "Player Profile", 700, 1000, "PopupPop", "Avatar, isim, seviye, istatistikler, düzenle ve paylaş.");
            profile.Elems.AddRange(new[]
            {
                Title("Title", "PROFILE", 0, 420, 500, 100, 56),
                Close("Btn_Close", 305, 430, 80),
                Icon("Avatar", 0, 245, 200, "YOU", 50, ColorRole.Primary, ColorRole.OnPrimary),
                Label("Name", "PlayerName", 0, 90, 600, 80, 48, ColorRole.Title),
                Label("Level", "Level 24", 0, 10, 400, 60, 34, ColorRole.Accent),
                Pill("Stat_1_Bg", -175, -120, 300, 140),
                Label("Stat_1_Label", "WINS", -175, -85, 280, 50, 28),
                Label("Stat_1_Value", "128", -175, -145, 280, 70, 48, ColorRole.Title),
                Pill("Stat_2_Bg", 175, -120, 300, 140),
                Label("Stat_2_Label", "BEST", 175, -85, 280, 50, 28),
                Label("Stat_2_Value", "9,450", 175, -145, 280, 70, 48, ColorRole.Title),
                Btn("Btn_Edit", "EDIT PROFILE", 0, -300, 520, 110, false, 38f),
                Btn("Btn_Share", "SHARE", 0, -420, 520, 100, true, 38f)
            });
            list.Add(profile);

            // ---------------------------------------------------------------- Leaderboard
            var board = Spec("leaderboard", "Leaderboard", 700, 1080, "PopupPop", "İlk 5 sıra: sıra numarası, isim, skor ve Close.");
            var boardElems = new List<ElemSpec>
            {
                Title("Title", "LEADERBOARD", 0, 470, 600, 110, 56),
                Close("Btn_Close", 305, 480, 80)
            };
            string[] names = { "Alex", "Mia", "Leo", "Zoe", "Sam" };
            string[] scores = { "12,450", "11,980", "10,720", "9,860", "9,310" };
            ColorRole[] rankRoles = { ColorRole.Accent, ColorRole.Secondary, ColorRole.Primary, ColorRole.Pill, ColorRole.Pill };
            ColorRole[] rankText = { ColorRole.OnAccent, ColorRole.OnSecondary, ColorRole.OnPrimary, ColorRole.Title, ColorRole.Title };
            for (int i = 0; i < 5; i++)
            {
                float y = 300f - i * 140f;
                boardElems.Add(Pill("Row_" + (i + 1) + "_Bg", 0, y, 620, 110));
                boardElems.Add(Icon("Rank_" + (i + 1), -250, y, 80, (i + 1).ToString(), 40, rankRoles[i], rankText[i]));
                boardElems.Add(Label("Name_" + (i + 1), names[i], -40, y, 300, 80, 36, ColorRole.Title));
                boardElems.Add(Label("Score_" + (i + 1), scores[i], 210, y, 200, 80, 36, ColorRole.Accent));
            }
            boardElems.Add(Btn("Btn_Close2", "CLOSE", 0, -425, 400, 100, true, 40f));
            board.Elems.AddRange(boardElems);
            list.Add(board);

            // ---------------------------------------------------------------- Tutorial dialog
            var tutDialog = Spec("tutdialog", "Tutorial Dialog", 780, 520, "PopupSlideUp", "Rehber karakter, konuşma balonu, Next ve Skip.");
            tutDialog.Elems.AddRange(new[]
            {
                Icon("Guide", -280, 110, 180, "BOT", 44, ColorRole.Primary, ColorRole.OnPrimary),
                Pill("Bubble_Bg", 90, 110, 520, 260),
                Label("Bubble_Text", "Tap the glowing button to start!", 90, 110, 470, 200, 34, ColorRole.Title),
                Btn("Btn_Skip", "SKIP", -200, -170, 200, 80, false, 30f),
                Btn("Btn_Next", "NEXT", 150, -170, 300, 100, true, 44f)
            });
            list.Add(tutDialog);

            // ---------------------------------------------------------------- Rewarded ad offer
            var adOffer = Spec("adoffer", "Rewarded Ad Offer", 700, 820, "PopupPop", "Reklam izleyince ödül: ikon, açıklama, Watch Ad ve vazgeç.", EffectChoice.GoldSparkles);
            adOffer.Elems.AddRange(new[]
            {
                Title("Title", "FREE GIFT!", 0, 320, 600, 110, 64),
                Icon("Gift_Icon", 0, 110, 260, "x2", 110),
                Label("Message", "Watch a short ad to double your coins!", 0, -100, 600, 110, 34),
                Btn("Btn_WatchAd", "WATCH AD", 0, -250, 520, 130, true, 50f),
                AdBadge(200, -195),
                Btn("Btn_Later", "NO THANKS", 0, -370, 280, 80, false, 32f)
            });
            list.Add(adOffer);

            // ---------------------------------------------------------------- HUD top bar
            var hud = Spec("hud", "HUD Top Bar", 1000, 140, "SlideFromTop", "Pause, skor, can ve coin göstergesi (zemin yok, ekranın üstüne yaslanır).");
            hud.HasBackground = false;
            hud.IsPopup = false;
            hud.AutoAnim = false;
            hud.Elems.AddRange(new[]
            {
                Btn("Btn_Pause", "II", -430, 0, 100, 100, false, 44f),
                Pill("Score_Bg", -150, 0, 320, 90),
                Label("Score_Text", "12,450", -150, 0, 300, 80, 44, ColorRole.Title),
                Pill("Lives_Bg", 150, 0, 260, 90),
                Icon("Heart_1", 80, 0, 56, "", 0, ColorRole.Primary, ColorRole.OnPrimary),
                Icon("Heart_2", 150, 0, 56, "", 0, ColorRole.Primary, ColorRole.OnPrimary),
                Icon("Heart_3", 220, 0, 56, "", 0, ColorRole.Primary, ColorRole.OnPrimary),
                Pill("Coin_Bg", 390, 0, 200, 90),
                Icon("Coin_Icon", 325, 0, 56, "$", 28),
                Label("Coin_Text", "350", 415, 0, 120, 80, 34, ColorRole.Accent)
            });
            list.Add(hud);

            // ---------------------------------------------------------------- Achievement
            var ach = Spec("achievement", "Achievement", 760, 160, "SlideFromTop", "Başarım bildirimi: ikon, başlık ve açıklama.");
            ach.HasBackground = false;
            ach.IsPopup = false;
            ach.AutoAnim = false;
            ach.Elems.AddRange(new[]
            {
                Pill("Ach_Bg", 0, 0, 760, 150),
                Star("Ach_Star", -300, 0, 100, 0),
                Label("Ach_Title", "ACHIEVEMENT UNLOCKED", 70, 28, 520, 60, 30, ColorRole.Accent),
                Label("Ach_Text", "Win 10 levels in a row", 70, -28, 520, 60, 34, ColorRole.Title)
            });
            list.Add(ach);

            // ---------------------------------------------------------------- Update required
            var update = Spec("update", "Update Required", 700, 700, "PopupPop", "Yeni sürüm uyarısı ve Update butonu.");
            update.Elems.AddRange(new[]
            {
                Title("Title", "UPDATE REQUIRED", 0, 250, 620, 100, 50),
                Icon("Info_Icon", 0, 60, 170, "!", 100, ColorRole.Primary, ColorRole.OnPrimary),
                Label("Message", "A new version is available.", 0, -90, 600, 100, 34),
                Btn("Btn_Update", "UPDATE", 0, -230, 480, 110, true)
            });
            list.Add(update);

            // ---------------------------------------------------------------- Notification banner
            var banner = Spec("banner", "Notification Banner", 900, 130, "SlideFromTop", "Üstte beliren bildirim: ikon, başlık, metin ve kapat.");
            banner.HasBackground = false;
            banner.IsPopup = false;
            banner.AutoAnim = false;
            banner.Elems.AddRange(new[]
            {
                Pill("Banner_Bg", 0, 0, 900, 130),
                Icon("Banner_Icon", -370, 0, 90, "!", 50, ColorRole.Primary, ColorRole.OnPrimary),
                Label("Banner_Title", "NEW MESSAGE", -50, 24, 600, 50, 30, ColorRole.Accent),
                Label("Banner_Text", "Tap to read the details", -50, -24, 600, 50, 30, ColorRole.Title),
                Close("Btn_Close", 385, 0, 70)
            });
            list.Add(banner);

            // ---------------------------------------------------------------- Grup ve konum
            var topDock = new HashSet<string> { "toast", "currency", "hud", "achievement", "banner" };
            var groups = new Dictionary<string, string>
            {
                { "win", "Oyun" }, { "fail", "Oyun" }, { "pause", "Oyun" }, { "levelstart", "Oyun" }, { "revive", "Oyun" },
                { "tutorial", "Oyun" }, { "tutdialog", "Oyun" }, { "hud", "Oyun" }, { "loading", "Oyun" },
                { "reward", "Ödül ve Mağaza" }, { "event", "Ödül ve Mağaza" }, { "shop", "Ödül ve Mağaza" }, { "daily", "Ödül ve Mağaza" },
                { "chest", "Ödül ve Mağaza" }, { "spin", "Ödül ve Mağaza" }, { "bundle", "Ödül ve Mağaza" }, { "season", "Ödül ve Mağaza" },
                { "adoffer", "Ödül ve Mağaza" }, { "currency", "Ödül ve Mağaza" }
            };
            foreach (PanelSpec sp in list)
            {
                if (topDock.Contains(sp.Id)) sp.Dock = "top";
                string g;
                sp.Group = groups.TryGetValue(sp.Id, out g) ? g : "Genel";
            }

            return list;
        }
    }
}
