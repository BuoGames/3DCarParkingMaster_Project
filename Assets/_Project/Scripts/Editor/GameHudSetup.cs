#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace AracPark
{
    /// <summary>
    /// Menü: "Araç Park / Game HUD Kur". Game sahnesine üst HUD'u kurar:
    /// hız (mph), süre (geri sayım), level no, Gold/Gem (ikonlarını sen atarsın),
    /// Pause + Settings panelleri. Tüm butonlara UIPressScale (basınca scale) eklenir.
    /// </summary>
    public static class GameHudSetup
    {
        static readonly Color CPanel = new Color(0.10f, 0.13f, 0.18f, 0.96f);
        static readonly Color CPill  = new Color(0.14f, 0.18f, 0.24f, 0.95f);
        static readonly Color CBtn   = new Color(0.20f, 0.24f, 0.30f, 0.95f);
        static readonly Color CGreen = new Color(0.25f, 0.78f, 0.38f, 1f);
        static readonly Color CBlue  = new Color(0.28f, 0.52f, 0.92f, 1f);
        static readonly Color CRed   = new Color(0.86f, 0.33f, 0.30f, 1f);
        static readonly Color CWhite = Color.white;
        static readonly Color CDim   = new Color(0.75f, 0.80f, 0.88f, 1f);

        [MenuItem("Araç Park/Game HUD Kur (Hız + Süre + Level + Pause)")]
        public static void Build()
        {
            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var existing = Object.FindFirstObjectByType<GameHud>();
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var canvasGo = new GameObject("GameTopHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50; // kontrollerin (10) üstünde, Win/Fail (100) altında
            var sc = canvasGo.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1080f, 1920f);
            sc.matchWidthOrHeight = 0.5f;

            var hud = canvasGo.AddComponent<GameHud>();
            var root = canvasGo.transform;

            // --- Gold pill (sol üst) ---
            var coinPill = Box(root, "CoinPill", CPill, TL, TL, TL, new Vector2(24, -24), new Vector2(240, 76));
            var coinIcon = Icon(coinPill, "CoinIcon", new Vector2(14, 0), new Vector2(52, 52), new Color(1f, 0.82f, 0.25f, 1f));
            var coinTxt  = StretchLabel(coinPill, "CoinText", "0", 36, TextAlignmentOptions.Left, CWhite, new Vector2(40, 0), new Vector2(-84, 0));
            coinTxt.fontStyle = FontStyles.Bold;

            // --- Gem pill (Gold'un yanı) ---
            var gemPill = Box(root, "GemPill", CPill, TL, TL, TL, new Vector2(276, -24), new Vector2(240, 76));
            var gemIcon = Icon(gemPill, "GemIcon", new Vector2(14, 0), new Vector2(52, 52), new Color(0.35f, 0.8f, 0.95f, 1f));
            var gemTxt  = StretchLabel(gemPill, "GemText", "0", 36, TextAlignmentOptions.Left, CWhite, new Vector2(40, 0), new Vector2(-84, 0));
            gemTxt.fontStyle = FontStyles.Bold;

            // --- Level + Süre (üst orta) ---
            var levelTxt = Label(root, "LevelText", "Level 1", 34, TextAlignmentOptions.Center, CDim, TC, new Vector2(0, -28), new Vector2(420, 46));
            var timerTxt = Label(root, "TimerText", "02:30", 56, TextAlignmentOptions.Center, CWhite, TC, new Vector2(0, -74), new Vector2(420, 74));
            timerTxt.fontStyle = FontStyles.Bold;

            // --- Pause + Settings (sağ üst) ---
            var pauseBtn    = IconButton(root, "PauseBtn", "II", TR, new Vector2(-24, -24), new Vector2(84, 84), CBtn);
            var settingsBtn = IconButton(root, "SettingsBtn", "≡", TR, new Vector2(-120, -24), new Vector2(84, 84), CBtn);

            // --- Hız (alt orta) ---
            var speedTxt = Label(root, "SpeedText", "0 mph", 60, TextAlignmentOptions.Center, CWhite, BC, new Vector2(0, 44), new Vector2(460, 92));
            speedTxt.fontStyle = FontStyles.Bold;

            // --- Pause paneli ---
            var pausePanel = FullPanel(root, "PausePanel");
            var pBox = Box(pausePanel.transform, "Box", CPanel, MC, MC, MC, Vector2.zero, new Vector2(700, 640));
            Label(pBox, "Title", "DURAKLATILDI", 48, TextAlignmentOptions.Center, CWhite, TC, new Vector2(0, -56), new Vector2(620, 70)).fontStyle = FontStyles.Bold;
            var resumeBtn  = TextButton(pBox, "ResumeBtn",  "DEVAM",          new Vector2(0, 110),  new Vector2(500, 120), CGreen);
            var restartBtn = TextButton(pBox, "RestartBtn", "YENİDEN BAŞLA",  new Vector2(0, -30),  new Vector2(500, 120), CBlue);
            var menuBtn    = TextButton(pBox, "MenuBtn",    "ANA MENÜ",       new Vector2(0, -170), new Vector2(500, 120), CRed);

            // --- Settings paneli (şimdilik boş) ---
            var settingsPanel = FullPanel(root, "SettingsPanel");
            var sBox = Box(settingsPanel.transform, "Box", CPanel, MC, MC, MC, Vector2.zero, new Vector2(760, 820));
            Label(sBox, "Title", "AYARLAR", 48, TextAlignmentOptions.Center, CWhite, TC, new Vector2(0, -56), new Vector2(620, 70)).fontStyle = FontStyles.Bold;
            Label(sBox, "Soon", "(içerik yakında eklenecek)", 28, TextAlignmentOptions.Center, CDim, MC, Vector2.zero, new Vector2(640, 60));
            var closeBtn = TextButton(sBox, "CloseBtn", "KAPAT", new Vector2(0, 0), new Vector2(500, 120), CBtn);
            ((RectTransform)closeBtn.transform).anchorMin = BC; ((RectTransform)closeBtn.transform).anchorMax = BC;
            ((RectTransform)closeBtn.transform).pivot = BC; ((RectTransform)closeBtn.transform).anchoredPosition = new Vector2(0, 70);

            // --- Referanslar ---
            hud.speedText = speedTxt; hud.timerText = timerTxt; hud.levelText = levelTxt;
            hud.coinText = coinTxt; hud.gemText = gemTxt;
            hud.coinIcon = coinIcon; hud.gemIcon = gemIcon;
            hud.pausePanel = pausePanel; hud.settingsPanel = settingsPanel;

            // --- Listener'lar ---
            Wire(pauseBtn, hud.OnPause);
            Wire(settingsBtn, hud.OnSettings);
            Wire(resumeBtn, hud.OnResume);
            Wire(restartBtn, hud.OnRestart);
            Wire(menuBtn, hud.OnMainMenu);
            Wire(closeBtn, hud.OnSettingsClose);

            pausePanel.SetActive(false);
            settingsPanel.SetActive(false);

            Selection.activeGameObject = canvasGo;
            EditorUtility.SetDirty(canvasGo);
            Debug.Log("Araç Park: Game HUD kuruldu. Gold/Gem ikon sprite'larını CoinIcon ve GemIcon Image'lerine ata.");
        }

        // ---------- anchor kısayolları ----------
        static readonly Vector2 TL = new Vector2(0, 1);
        static readonly Vector2 TC = new Vector2(0.5f, 1);
        static readonly Vector2 TR = new Vector2(1, 1);
        static readonly Vector2 MC = new Vector2(0.5f, 0.5f);
        static readonly Vector2 BC = new Vector2(0.5f, 0);

        // ---------- yardımcılar ----------
        static RectTransform Set(GameObject go, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        static Transform Box(Transform parent, string name, Color bg, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            Set(go, parent, aMin, aMax, pivot, pos, size);
            go.GetComponent<Image>().color = bg;
            return go.transform;
        }

        static Image Icon(Transform parent, string name, Vector2 pos, Vector2 size, Color tint)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            // sol-ortaya hizalı (pill içinde)
            Set(go, parent, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), pos, size);
            var img = go.GetComponent<Image>();
            img.color = tint; // sprite atayınca istersen beyaza çek
            return img;
        }

        static TMP_Text Label(Transform parent, string name, string text, int size, TextAlignmentOptions align, Color color,
            Vector2 anchor, Vector2 pos, Vector2 dim)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            Set(go, parent, anchor, anchor, anchor, pos, dim);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Overflow; t.raycastTarget = false;
            return t;
        }

        // Parent'a yapışık (stretch) label — pill içindeki değer yazısı için
        static TMP_Text StretchLabel(Transform parent, string name, string text, int size, TextAlignmentOptions align, Color color, Vector2 pos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            Set(go, parent, Vector2.zero, Vector2.one, MC, pos, sizeDelta);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Overflow; t.raycastTarget = false;
            return t;
        }

        static Button IconButton(Transform parent, string name, string glyph, Vector2 anchor, Vector2 pos, Vector2 size, Color bg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(UIPressScale));
            Set(go, parent, anchor, anchor, anchor, pos, size);
            go.GetComponent<Image>().color = bg;
            var lbl = new GameObject("Glyph", typeof(RectTransform), typeof(TextMeshProUGUI));
            Set(lbl, go.transform, Vector2.zero, Vector2.one, MC, Vector2.zero, Vector2.zero);
            var t = lbl.GetComponent<TextMeshProUGUI>();
            t.text = glyph; t.fontSize = 46; t.color = CWhite; t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = FontStyles.Bold; t.raycastTarget = false;
            return go.GetComponent<Button>();
        }

        static Button TextButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(UIPressScale));
            Set(go, parent, MC, MC, MC, pos, size);
            go.GetComponent<Image>().color = bg;
            var lbl = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            Set(lbl, go.transform, Vector2.zero, Vector2.one, MC, Vector2.zero, Vector2.zero);
            var t = lbl.GetComponent<TextMeshProUGUI>();
            t.text = label; t.fontSize = 40; t.color = CWhite; t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = FontStyles.Bold; t.raycastTarget = false;
            return go.GetComponent<Button>();
        }

        static GameObject FullPanel(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);
            return go;
        }

        static void Wire(Button b, UnityEngine.Events.UnityAction call) => UnityEventTools.AddPersistentListener(b.onClick, call);
    }
}
#endif
