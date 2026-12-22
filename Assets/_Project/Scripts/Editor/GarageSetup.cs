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
    /// Menü: "Araç Park > Garaj Kur". Mockup düzeninde garaj: üst bar, ortada 3D araç + oklar,
    /// altta araç şeridi (GarageController doldurur). İstatistik paneli yok.
    /// </summary>
    public static class GarageSetup
    {
        static readonly Color CBlue   = Hex("2E6FD6");
        static readonly Color CBlue2  = Hex("3C86E0");
        static readonly Color CCoin   = Hex("F2B21C");
        static readonly Color CGem    = Hex("9B45DD");
        static readonly Color CGreen  = Hex("57B223");
        static readonly Color CDark   = Hex("16324F");
        static readonly Color CWhite  = Hex("FFFFFF");
        static readonly Color CBG     = Hex("28415E");
        static readonly Color CStrip  = Hex("16304C");

        static Sprite _round, _circle;

        [MenuItem("Araç Park/Garaj Kur")]
        public static void Build()
        {
            _round = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            _circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var go = new GameObject("GarageCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            var ctrl = go.AddComponent<GarageController>();
            var root = go.transform;

            var bg = Panel(root, "Background", new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, CBG, false);
            bg.offsetMin = Vector2.zero; bg.offsetMax = Vector2.zero;

            // ---- Üst bar ----
            var back = CircleBtn(root, "Back", new Vector2(0, 1), new Vector2(60, -55), 76, CBlue2, "<");
            var coin = Pill(root, "Coins", new Vector2(0.5f, 1), new Vector2(-200, -55), new Vector2(230, 64), CDark, CCoin, "12,500", out var coinTxt, out _);
            var gem = Pill(root, "Gems", new Vector2(0.5f, 1), new Vector2(120, -55), new Vector2(190, 64), CDark, CGem, "0", out var gemTxt, out _);
            CircleBtn(root, "Settings", new Vector2(1, 1), new Vector2(-55, -55), 76, CBlue2, "*");

            // ---- Orta: araç önizleme + oklar + ad ----
            var showGo = new GameObject("CarShowcase", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(CarShowcase));
            var srt = (RectTransform)showGo.transform; srt.SetParent(root, false);
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f); srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0, 90); srt.sizeDelta = new Vector2(900, 540);
            showGo.GetComponent<RawImage>().color = CWhite;

            var leftA = ArrowBtn(root, "ArrowLeft", new Vector2(0.5f, 0.5f), new Vector2(-470, 90), "<");
            var rightA = ArrowBtn(root, "ArrowRight", new Vector2(0.5f, 0.5f), new Vector2(470, 90), ">");
            var carName = Label(root, "CarName", "CAR", 40, TextAlignmentOptions.Center, CWhite, new Vector2(0.5f, 0.5f), new Vector2(0, -210), new Vector2(600, 56));
            carName.fontStyle = FontStyles.Bold;

            // ---- Aksiyon butonu (SEÇ / SATIN AL) ----
            var actGo = new GameObject("ActionButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var art = (RectTransform)actGo.transform; art.SetParent(root, false);
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 0); art.pivot = new Vector2(0.5f, 0);
            art.anchoredPosition = new Vector2(0, 250); art.sizeDelta = new Vector2(420, 96);
            var actBg = actGo.GetComponent<Image>(); actBg.color = CGreen; actBg.sprite = _round; actBg.type = Image.Type.Sliced;
            var actLbl = Label(art, "Label", "SELECT", 40, TextAlignmentOptions.Center, CWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 96));
            actLbl.fontStyle = FontStyles.Bold;

            // ---- Alt şerit (ScrollRect) ----
            var stripBg = Panel(root, "Strip", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(-40, 180), CStrip, true);
            var scroll = stripBg.gameObject.AddComponent<ScrollRect>();
            var viewport = Panel(stripBg, "Viewport", new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(1, 1, 1, 0.02f), false);
            viewport.offsetMin = new Vector2(12, 12); viewport.offsetMax = new Vector2(-12, -12);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0, 0); content.anchorMax = new Vector2(0, 1); content.pivot = new Vector2(0, 0.5f);
            content.anchoredPosition = Vector2.zero;
            var hlg = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16; hlg.childAlignment = TextAnchor.MiddleLeft; hlg.padding = new RectOffset(16, 16, 10, 10);
            hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content; scroll.viewport = viewport; scroll.horizontal = true; scroll.vertical = false; scroll.movementType = ScrollRect.MovementType.Clamped;

            // ---- Bağlantılar ----
            ctrl.showcase = showGo.GetComponent<CarShowcase>();
            ctrl.coinText = coinTxt; ctrl.gemText = gemTxt; ctrl.carNameText = carName;
            ctrl.actionLabel = actLbl; ctrl.actionButtonBg = actBg; ctrl.stripContent = content;

            Click(back, ctrl.OnBack);
            Click(leftA, ctrl.OnPrev);
            Click(rightA, ctrl.OnNext);
            Click(actGo, ctrl.OnAction);

            Selection.activeGameObject = go;
            Debug.Log("Araç Park: Garaj kuruldu. Resources/CarCatalog oluşturup araçları ekle. Sahneyi 'Garage' kaydet, Build Settings'e ekle.");
        }

        // ---- yardımcılar ----
        static RectTransform Panel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color, bool rounded)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.color = color;
            if (rounded && _round != null) { img.sprite = _round; img.type = Image.Type.Sliced; }
            return rt;
        }

        static TextMeshProUGUI Label(Transform parent, string name, string text, int size, TextAlignmentOptions align, Color color, Vector2 anchor, Vector2 pos, Vector2 dim)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = dim;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Overflow; t.raycastTarget = false;
            return t;
        }

        static GameObject CircleBtn(Transform parent, string name, Vector2 anchor, Vector2 pos, float d, Color bg, string glyph)
        {
            var rt = Panel(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(d, d), bg, false);
            rt.GetComponent<Image>().sprite = _circle;
            rt.gameObject.AddComponent<Button>().targetGraphic = rt.GetComponent<Image>();
            Label(rt, "Glyph", glyph, Mathf.RoundToInt(d * 0.44f), TextAlignmentOptions.Center, CWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(d, d)).fontStyle = FontStyles.Bold;
            return rt.gameObject;
        }

        static GameObject ArrowBtn(Transform parent, string name, Vector2 anchor, Vector2 pos, string glyph)
        {
            var rt = Panel(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(96, 96), new Color(0.95f, 0.78f, 0.15f), false);
            rt.GetComponent<Image>().sprite = _circle;
            rt.gameObject.AddComponent<Button>().targetGraphic = rt.GetComponent<Image>();
            Label(rt, "Glyph", glyph, 48, TextAlignmentOptions.Center, CWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 96)).fontStyle = FontStyles.Bold;
            return rt.gameObject;
        }

        static GameObject Pill(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Color iconColor, string value, out TMP_Text valueText, out GameObject plus)
        {
            var rt = Panel(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), pos, size, bg, true);
            var icon = Panel(rt, "Icon", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(48, 48), iconColor, false);
            icon.GetComponent<Image>().sprite = _circle;
            valueText = Label(rt, "Value", value, 30, TextAlignmentOptions.Left, CWhite, new Vector2(0, 0.5f), new Vector2(64, 0), new Vector2(size.x - 120, 48));
            valueText.fontStyle = FontStyles.Bold;
            var p = Panel(rt, "Plus", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(44, 44), CGreen, false);
            p.GetComponent<Image>().sprite = _circle;
            p.gameObject.AddComponent<Button>().targetGraphic = p.GetComponent<Image>();
            Label(p, "Plus", "+", 30, TextAlignmentOptions.Center, CWhite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44, 44)).fontStyle = FontStyles.Bold;
            plus = p.gameObject;
            return rt.gameObject;
        }

        static void Click(GameObject go, UnityEngine.Events.UnityAction action)
        {
            var btn = go.GetComponent<Button>(); if (btn == null) btn = go.AddComponent<Button>();
            UnityEventTools.AddPersistentListener(btn.onClick, action);
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    }
}
#endif
