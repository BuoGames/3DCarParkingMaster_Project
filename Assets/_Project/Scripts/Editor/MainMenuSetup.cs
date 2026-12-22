#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

namespace AracPark
{
    /// <summary>
    /// Menü: "Araç Park > Main Menu Kur". Mockup düzeninde bir ana menü Canvas'ı kurar
    /// (profil, coin/gem, yan butonlar, PLAY, alt menü) ve MainMenuController'a bağlar.
    /// Görseller yer tutucu; kendi sprite'larını Image'lere atayarak değiştirebilirsin.
    /// </summary>
    public static class MainMenuSetup
    {
        static readonly Color CBlue   = Hex("2E6FD6");
        static readonly Color CBlue2  = Hex("3C86E0");
        static readonly Color CGreen  = Hex("57B223");
        static readonly Color CGreen2 = Hex("6CC72E");
        static readonly Color CCoin   = Hex("F2B21C");
        static readonly Color CGem    = Hex("9B45DD");
        static readonly Color CRed    = Hex("E23B2E");
        static readonly Color CWhite  = Hex("FFFFFF");
        static readonly Color CDark   = Hex("16324F");
        static readonly Color CBG     = Hex("BFE3F5");

        static Sprite _round, _circle;

        [MenuItem("Araç Park/Main Menu Kur")]
        public static void Build()
        {
            _round = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            _circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var go = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 0.5f;
            var ctrl = go.AddComponent<MainMenuController>();
            var root = go.transform;

            // Arka plan (yer tutucu)
            var bg = Panel(root, "Background", new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, CBG, false);
            bg.offsetMin = Vector2.zero; bg.offsetMax = Vector2.zero;

            // Başlık
            var title = Label(root, "Title", "CAR PARKING", 84, TextAnchor.MiddleCenter, CWhite,
                new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(1000, 150));
            title.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            // ---------- Profil (sol üst) ----------
            var prof = Panel(root, "Profile", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(430, 120), CDark, true);
            var av = Panel(prof, "Avatar", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(84, 84), CBlue2, false);
            av.GetComponent<Image>().sprite = _circle;
            ctrl.nameText = Label(prof, "Name", "Player", 30, TextAnchor.LowerLeft, CWhite, new Vector2(0, 1), new Vector2(118, -16), new Vector2(280, 40)).GetComponent<TextMeshProUGUI>();
            var badge = Panel(prof, "LvlBadge", new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(118, 18), new Vector2(54, 44), CCoin, false);
            badge.GetComponent<Image>().sprite = _circle;
            ctrl.levelBadgeText = Label(badge, "Lvl", "12", 26, TextAnchor.MiddleCenter, CDark, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54, 44)).GetComponent<TextMeshProUGUI>();
            var xpBg = Panel(prof, "XPBg", new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0.5f), new Vector2(182, 18), new Vector2(222, 26), Hex("0E2238"), true);
            var xpFill = Panel(xpBg, "XPFill", new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero, CCoin, true);
            xpFill.offsetMin = Vector2.zero; xpFill.offsetMax = Vector2.zero;
            var xpImg = xpFill.GetComponent<Image>(); xpImg.type = Image.Type.Filled; xpImg.fillMethod = Image.FillMethod.Horizontal; xpImg.fillOrigin = 0; xpImg.fillAmount = 0.45f;
            ctrl.xpBar = xpImg;

            // ---------- Para (sağ üst) ----------
            var coinPill = Pill(root, "Coins", new Vector2(1, 1), new Vector2(-470, -42), new Vector2(230, 64), CDark, _circle, CCoin, "12,500", out var coinTxt, out var coinPlus);
            ctrl.coinText = coinTxt;
            var gemPill = Pill(root, "Gems", new Vector2(1, 1), new Vector2(-230, -42), new Vector2(190, 64), CDark, _circle, CGem, "0", out var gemTxt, out var gemPlus);
            ctrl.gemText = gemTxt;
            var gear = CircleButton(root, "Settings", new Vector2(1, 1), new Vector2(-55, -55), 72, CBlue2, "⚙");

            // ---------- Sol butonlar ----------
            var daily = SideButton(root, "DailyReward", "Daily\nReward", new Vector2(0, 0.5f), new Vector2(80, 150), CBlue, true);
            var miss  = SideButton(root, "Missions", "Missions", new Vector2(0, 0.5f), new Vector2(80, 0), CBlue, true);
            var events = SideButton(root, "Events", "Events", new Vector2(0, 0.5f), new Vector2(80, -150), CBlue, true);

            // ---------- Sağ butonlar ----------
            var shop = SideButton(root, "Shop", "Shop", new Vector2(1, 0.5f), new Vector2(-80, 150), CBlue, false);
            var garage = SideButton(root, "Garage", "Garage", new Vector2(1, 0.5f), new Vector2(-80, 0), CBlue, false);
            var spin = SideButton(root, "LuckySpin", "Lucky\nSpin", new Vector2(1, 0.5f), new Vector2(-80, -150), CBlue, true);

            // ---------- Araç 3D önizleme ----------
            var showGo = new GameObject("CarShowcase", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(CarShowcase));
            var showRt = (RectTransform)showGo.transform;
            showRt.SetParent(root, false);
            showRt.anchorMin = showRt.anchorMax = new Vector2(0.5f, 0.5f);
            showRt.pivot = new Vector2(0.5f, 0.5f);
            showRt.anchoredPosition = new Vector2(0, 70);
            showRt.sizeDelta = new Vector2(620, 360);
            showGo.GetComponent<RawImage>().color = Color.white;

            // ---------- PLAY ----------
            var playGo = TextButton(root, "PlayButton", "PLAY", 56, new Vector2(0.5f, 0.5f), new Vector2(0, -210), new Vector2(520, 150), CGreen, CWhite, _round);
            var playSub = Label(playGo.transform, "Sub", "Level 47", 30, TextAnchor.LowerCenter, CWhite, new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(400, 40)).GetComponent<TextMeshProUGUI>();
            // PLAY yazısını yukarı al
            playGo.transform.Find("Label").GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 14);
            ctrl.playLevelText = playSub;

            // ---------- Alt menü (4 ikon) ----------
            var navStats = CircleButton(root, "Nav_Stats", new Vector2(0.5f, 0), new Vector2(-240, 70), 86, CBlue2, "≡");
            var navTrophy = CircleButton(root, "Nav_Trophy", new Vector2(0.5f, 0), new Vector2(-80, 70), 86, CBlue2, "🏆");
            var navCars = CircleButton(root, "Nav_Cars", new Vector2(0.5f, 0), new Vector2(80, 70), 86, CBlue2, "🚗");
            var navStar = CircleButton(root, "Nav_Star", new Vector2(0.5f, 0), new Vector2(240, 70), 86, CBlue2, "★");

            // ---------- Bağlantılar ----------
            Click(playGo, ctrl.OnPlay);
            Click(gear, ctrl.OnSettings);
            Click(daily, ctrl.OnDailyReward);
            Click(miss, ctrl.OnMissions);
            Click(events, ctrl.OnEvents);
            Click(shop, ctrl.OnShop);
            Click(garage, ctrl.OnGarage);
            Click(spin, ctrl.OnLuckySpin);
            Click(coinPlus, ctrl.OnAddCoins);
            Click(gemPlus, ctrl.OnAddGems);
            Click(navStats, ctrl.OnLeaderboard);
            Click(navTrophy, ctrl.OnTrophies);
            Click(navCars, ctrl.OnCars);
            Click(navStar, ctrl.OnStars);

            Selection.activeGameObject = go;
            Debug.Log("Araç Park: Main Menu kuruldu. Sahneyi 'MainMenu' olarak kaydet; PLAY için Game sahnesini Build Settings'e ekle.");
        }

        // ============ yardımcılar ============
        static RectTransform Panel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color, bool rounded)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = color;
            if (rounded && _round != null) { img.sprite = _round; img.type = Image.Type.Sliced; }
            return rt;
        }

        static GameObject Label(Transform parent, string name, string text, int size, TextAnchor anchor, Color color, Vector2 pivotAnchor, Vector2 pos, Vector2 dim)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = pivotAnchor; rt.pivot = pivotAnchor;
            rt.anchoredPosition = pos; rt.sizeDelta = dim;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = color;
            t.alignment = ToTMP(anchor);
            t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return go;
        }

        static TextAlignmentOptions ToTMP(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                default: return TextAlignmentOptions.Center;
            }
        }

        static GameObject TextButton(Transform parent, string name, string label, int size, Vector2 anchor, Vector2 pos, Vector2 dim, Color bg, Color fg, Sprite sprite)
        {
            var rt = Panel(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), pos, dim, bg, true);
            var go = rt.gameObject;
            go.AddComponent<Button>().targetGraphic = go.GetComponent<Image>();
            var lbl = Label(rt, "Label", label, size, TextAnchor.MiddleCenter, fg, new Vector2(0.5f, 0.5f), Vector2.zero, dim);
            lbl.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            return go;
        }

        static GameObject SideButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Color bg, bool badge)
        {
            var rt = Panel(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(128, 128), bg, true);
            var go = rt.gameObject;
            go.AddComponent<Button>().targetGraphic = go.GetComponent<Image>();
            Label(rt, "Label", label, 24, TextAnchor.LowerCenter, CWhite, new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(140, 44)).GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            if (badge)
            {
                var b = Panel(rt, "Badge", new Vector2(1, 1), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-6, -6), new Vector2(34, 34), CRed, false);
                b.GetComponent<Image>().sprite = _circle;
                Label(b, "!", "!", 24, TextAnchor.MiddleCenter, CWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34, 34)).GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            }
            return go;
        }

        static GameObject CircleButton(Transform parent, string name, Vector2 anchor, Vector2 pos, float d, Color bg, string glyph)
        {
            var rt = Panel(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(d, d), bg, false);
            rt.GetComponent<Image>().sprite = _circle;
            var go = rt.gameObject;
            go.AddComponent<Button>().targetGraphic = go.GetComponent<Image>();
            Label(rt, "Glyph", glyph, Mathf.RoundToInt(d * 0.42f), TextAnchor.MiddleCenter, CWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(d, d));
            return go;
        }

        static GameObject Pill(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Sprite circle, Color iconColor, string value, out TMP_Text valueText, out GameObject plus)
        {
            var rt = Panel(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), pos, size, bg, true);
            var icon = Panel(rt, "Icon", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(48, 48), iconColor, false);
            icon.GetComponent<Image>().sprite = circle;
            valueText = Label(rt, "Value", value, 30, TextAnchor.MiddleLeft, CWhite, new Vector2(0, 0.5f), new Vector2(64, 0), new Vector2(size.x - 120, 48)).GetComponent<TextMeshProUGUI>();
            valueText.fontStyle = FontStyles.Bold;
            var p = Panel(rt, "Plus", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(44, 44), CGreen, false);
            p.GetComponent<Image>().sprite = circle;
            p.gameObject.AddComponent<Button>().targetGraphic = p.GetComponent<Image>();
            Label(p, "+", "+", 30, TextAnchor.MiddleCenter, CWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44, 44)).GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            plus = p.gameObject;
            return rt.gameObject;
        }

        static void Click(GameObject go, UnityEngine.Events.UnityAction action)
        {
            var btn = go.GetComponent<Button>();
            if (btn == null) btn = go.AddComponent<Button>();
            UnityEventTools.AddPersistentListener(btn.onClick, action);
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    }
}
#endif
