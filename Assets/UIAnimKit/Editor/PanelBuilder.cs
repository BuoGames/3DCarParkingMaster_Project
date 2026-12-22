using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.UI;

namespace UIAnimKit.EditorTools
{
    public sealed class BuildOptions
    {
        public bool ApplyBackground = true;
        public bool AddFeedback = true;
        public bool AddAnimations = true;
        public bool ClearChildren = false;
        public bool AddStarRating = true;
        public bool AddShine = true;
        public bool AddPanelController = true;
        public PresetInfo PanelAnim;        // panel için seçilen animasyon (null + NoPanelAnim=false: şablonun varsayılanı)
        public bool NoPanelAnim;
        public List<EffectChoice> Effects = new List<EffectChoice>();
    }

    /// <summary>Seçili panelin altına şablondaki elemanları (yıldız, buton, yazı...) uGUI olarak oluşturur.</summary>
    static class PanelBuilder
    {
        static readonly Type TmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");

        public static int Build(GameObject panel, PanelSpec spec, PanelTheme theme, BuildOptions o, out string error)
        {
            error = null;
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("UIAnimKit Panel Template");
            int group = Undo.GetCurrentGroup();

            // Hedef yoksa (veya seçili obje bir Canvas ise) otomatik bir Panel objesi oluştur
            if (panel == null) panel = CreatePanelObject(spec, null);
            else if (panel.GetComponent<Canvas>() != null) panel = CreatePanelObject(spec, panel.transform);

            var prt = panel.GetComponent<RectTransform>();
            if (prt == null || panel.GetComponentInParent<Canvas>() == null)
            {
                error = "Panel, bir Canvas içindeki UI objesi (RectTransform) olmalı.";
                Undo.CollapseUndoOperations(group);
                return 0;
            }

            if (o.ClearChildren)
                for (int i = panel.transform.childCount - 1; i >= 0; i--)
                    Undo.DestroyObjectImmediate(panel.transform.GetChild(i).gameObject);

            // Panel çok küçük/sıfır boyutluysa şablon boyutunu ver
            Vector2 size = prt.rect.size;
            if (size.x < 100f || size.y < 60f || (spec.HasBackground && (size.x < 300f || size.y < 300f)))
            {
                Undo.RecordObject(prt, "Panel Size");
                prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0.5f);
                prt.sizeDelta = spec.Size;
                prt.anchoredPosition = Vector2.zero;
                size = spec.Size;
            }
            float k = Mathf.Min(size.x / spec.Size.x, size.y / spec.Size.y);

            int count = 0;
            if (spec.HasBackground && o.ApplyBackground) { ApplyBackground(panel, theme, k); count++; }

            // Elemanlar
            var made = new Dictionary<string, GameObject>();
            foreach (ElemSpec e in spec.Elems)
            {
                // Progress bar'da dolum, arka planın çocuğudur ve sol çıpalı genişlikle büyür
                Transform parent = panel.transform;
                bool inBar = spec.Behavior == "progress" && e.Name == "Bar_Fill" && made.ContainsKey("Bar_Bg");
                if (inBar) parent = made["Bar_Bg"].transform;

                GameObject go = BuildElement(parent, e, theme, k, o);
                if (inBar)
                {
                    var rt = (RectTransform)go.transform;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = new Vector2(0.6f, 1f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    rt.localRotation = Quaternion.identity;
                }
                made[e.Name] = go;
                count++;
            }

            // Efektler (Sunburst arkada, diğerleri en üstte)
            foreach (EffectChoice fx in o.Effects)
            {
                if (fx == EffectChoice.None) continue;
                BuildEffect(panel.transform, fx, spec, theme, k);
                count++;
            }

            count += AttachBehavior(panel, spec, made);

            // Win panelinde yıldızların sırayla açılması
            if (spec.StarRating && o.AddStarRating && panel.GetComponent<UIStarRating>() == null)
            {
                var rating = Undo.AddComponent<UIStarRating>(panel);
                rating.Collect();
                EditorUtility.SetDirty(rating);
                count++;
            }

            // Open/Close + dim + kapat butonlarını bağla
            if (spec.IsPopup && o.AddPanelController)
            {
                var up = panel.GetComponent<UIPanel>();
                if (up == null) { up = Undo.AddComponent<UIPanel>(panel); count++; }
                foreach (string closer in new[] { "Btn_Close", "Btn_Close2", "Btn_Later", "Btn_Resume", "Btn_NoThanks", "Btn_Skip" })
                {
                    GameObject go;
                    if (!made.TryGetValue(closer, out go)) continue;
                    var btn = go.GetComponent<Button>();
                    if (btn != null) UnityEventTools.AddVoidPersistentListener(btn.onClick, up.Close);
                }
            }

            if (o.AddAnimations && spec.AutoAnim)
            {
                var all = PresetCatalog.All.ToList();
                var rows = AutoSetupLogic.Scan(panel, all, false);
                PresetInfo panelPreset = o.NoPanelAnim ? null : (o.PanelAnim != null ? o.PanelAnim : AutoSetupLogic.Find(all, spec.DefaultAnim));
                int replaced;
                count += AutoSetupLogic.Apply(panel, rows, panelPreset, 0.25f, 0.08f, false, true, out replaced);
            }

            // Onay penceresi başlangıçta gizli olmalı; Ask() ile açılır
            if (spec.Behavior == "confirm")
            {
                Undo.RecordObject(panel, "Hide Dialog");
                panel.SetActive(false);
            }

            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = panel;
            return count;
        }

        // ------------------------------------------------------------ Davranış bileşenleri (Toast / Confirm / Progress)
        static int AttachBehavior(GameObject panel, PanelSpec spec, Dictionary<string, GameObject> made)
        {
            switch (spec.Behavior)
            {
                case "toast":
                {
                    var c = Undo.AddComponent<UIToast>(panel);   // RequireComponent CanvasGroup'u da ekler
                    Link(c, "_label", Gfx(made, "Toast_Text"));
                    return 1;
                }
                case "confirm":
                {
                    var c = Undo.AddComponent<UIConfirmDialog>(panel);
                    Link(c, "_title", Gfx(made, "Title"));
                    Link(c, "_message", Gfx(made, "Message"));
                    Link(c, "_confirm", Btn(made, "Btn_Confirm"));
                    Link(c, "_cancel", Btn(made, "Btn_Cancel"));
                    Link(c, "_confirmLabel", LabelOf(made, "Btn_Confirm"));
                    Link(c, "_cancelLabel", LabelOf(made, "Btn_Cancel"));
                    return 1;
                }
                case "progress":
                {
                    var c = Undo.AddComponent<UIProgressBar>(panel);
                    GameObject fill;
                    Link(c, "_fill", made.TryGetValue("Bar_Fill", out fill) ? fill.GetComponent<Image>() : null);
                    Link(c, "_label", Gfx(made, "Bar_Label"));
                    var so = new SerializedObject(c);
                    so.FindProperty("_value").floatValue = 0.6f;
                    so.ApplyModifiedProperties();
                    return 1;
                }
            }
            return 0;
        }

        static UnityEngine.Object Gfx(Dictionary<string, GameObject> m, string n)
        {
            GameObject go;
            return m.TryGetValue(n, out go) ? go.GetComponent<Graphic>() : null;
        }

        static UnityEngine.Object Btn(Dictionary<string, GameObject> m, string n)
        {
            GameObject go;
            return m.TryGetValue(n, out go) ? go.GetComponent<Button>() : null;
        }

        static UnityEngine.Object LabelOf(Dictionary<string, GameObject> m, string n)
        {
            GameObject go;
            if (!m.TryGetValue(n, out go)) return null;
            Transform t = go.transform.Find("Label");
            return t != null ? t.GetComponent<Graphic>() : null;
        }

        static void Link(Component c, string field, UnityEngine.Object value)
        {
            var so = new SerializedObject(c);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) return;
            p.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }

        // ------------------------------------------------------------ Otomatik panel / Canvas
        static GameObject CreatePanelObject(PanelSpec spec, Transform parentOverride)
        {
            Transform parent = parentOverride != null ? parentOverride : FindOrCreateCanvas();
            EnsureEventSystem();

            var go = new GameObject(spec.Name.Replace(" ", ""), typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create " + spec.Name);
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);

            if (spec.Dock == "top")
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -60f);
            }
            else
            {
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
            }
            rt.sizeDelta = spec.Size;
            GameObjectUtility.EnsureUniqueNameForSibling(go);
            return go;
        }

        // Seçili obje bir Canvas'sa onu, değilse sahnedeki ilk uygun Canvas'ı, o da yoksa yeni bir Canvas oluşturur
        static Transform FindOrCreateCanvas()
        {
            GameObject sel = Selection.activeGameObject;
            if (sel != null && !EditorUtility.IsPersistent(sel))
            {
                Canvas c = sel.GetComponentInParent<Canvas>();
                if (c != null) return c.rootCanvas.transform;
            }

            foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID))
                if (c.isRootCanvas && c.renderMode != RenderMode.WorldSpace) return c.transform;

            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(go, "Create Canvas");
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return go.transform;
        }

        static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;

            var go = new GameObject("EventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");

            Type module = null;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            module = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
#endif
            if (module == null) module = typeof(StandaloneInputModule);
            go.AddComponent(module);
        }

        // ------------------------------------------------------------ Arka plan
        static void ApplyBackground(GameObject panel, PanelTheme theme, float k)
        {
            var g = panel.GetComponent<Graphic>();
            var img = g as Image;
            if (g == null) img = Undo.AddComponent<Image>(panel);
            if (img == null) return;

            Undo.RecordObject(img, "Panel Style");
            if (img.sprite == null) { img.sprite = SpriteFactory.RoundedRect(); img.type = Image.Type.Sliced; }
            img.color = theme.PanelBg;

            var ol = panel.GetComponent<Outline>();
            if (ol == null) ol = Undo.AddComponent<Outline>(panel);
            ol.effectColor = theme.PanelBorder;
            ol.effectDistance = new Vector2(theme.BorderWidth, -theme.BorderWidth) * Mathf.Max(0.5f, k);
            ol.useGraphicAlpha = false;
        }

        // ------------------------------------------------------------ Elemanlar
        static GameObject NewRect(string name, Transform parent, Vector2 pos, Vector2 size, float rot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            rt.localRotation = Quaternion.Euler(0f, 0f, rot);
            return go;
        }

        static GameObject BuildElement(Transform parent, ElemSpec e, PanelTheme t, float k, BuildOptions o)
        {
            GameObject go = NewRect(e.Name, parent, e.Pos * k, e.Size * k, e.Rot);
            float font = e.Font * k;

            switch (e.Kind)
            {
                case ElemKind.Title:
                case ElemKind.Label:
                {
                    Graphic g = AddText(go, e.Text, font, t.Get(e.Role), e.Kind == ElemKind.Title);
                    if (e.CountTo > 0)
                    {
                        var cu = go.AddComponent<UICountUp>();
                        cu.Configure(g, 0, e.CountTo, e.CountFormat);
                    }
                    break;
                }

                case ElemKind.Star:
                {
                    var img = go.AddComponent<Image>();
                    img.sprite = SpriteFactory.Star();
                    img.color = t.Star;
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                    break;
                }

                case ElemKind.Pill:
                {
                    var img = go.AddComponent<Image>();
                    img.sprite = SpriteFactory.RoundedRect();
                    img.type = Image.Type.Sliced;
                    img.color = t.Get(e.Role);
                    img.raycastTarget = false;
                    if (!string.IsNullOrEmpty(e.Text)) AddLabel(go, e.Text, font, t.Get(e.TextRole));
                    break;
                }

                case ElemKind.Icon:
                {
                    var img = go.AddComponent<Image>();
                    img.sprite = SpriteFactory.Circle();
                    img.color = t.Get(e.Role);
                    img.raycastTarget = false;
                    if (!string.IsNullOrEmpty(e.Text)) AddLabel(go, e.Text, font, t.Get(e.TextRole));
                    break;
                }

                case ElemKind.Button:
                case ElemKind.Close:
                {
                    var img = go.AddComponent<Image>();
                    bool round = e.Kind == ElemKind.Close;
                    img.sprite = round ? SpriteFactory.Circle() : SpriteFactory.RoundedRect();
                    img.type = round ? Image.Type.Simple : Image.Type.Sliced;
                    img.color = t.Get(e.Role);
                    var btn = go.AddComponent<Button>();
                    btn.targetGraphic = img;
                    AddLabel(go, e.Text, font, t.Get(e.TextRole));
                    if (o.AddFeedback) go.AddComponent<ButtonFeedback>();
                    if (o.AddShine && e.Kind == ElemKind.Button && e.Role == ColorRole.Primary) go.AddComponent<UIShine>();
                    break;
                }
            }
            return go;
        }

        static void AddLabel(GameObject parent, string text, float size, Color color)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create Label");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent.transform, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(8f, 4f); rt.offsetMax = new Vector2(-8f, -4f);
            AddText(go, text, size, color, true);
        }

        // ------------------------------------------------------------ Yazı (TMP varsa TMP, yoksa legacy Text) + skin fontu
        static Graphic AddText(GameObject go, string text, float size, Color color, bool bold)
        {
            UIAnimKitSkin skin = KitSettings.Skin;
            Graphic g;
            if (TmpType != null)
            {
                g = (Graphic)go.AddComponent(TmpType);
                SetProp(g, "text", text);
                SetProp(g, "fontSize", size);
                SetEnum(g, "alignment", "Center");
                if (bold) SetEnum(g, "fontStyle", "Bold");
                SetProp(g, "enableAutoSizing", true);
                SetProp(g, "fontSizeMin", Mathf.Max(8f, size * 0.4f));
                SetProp(g, "fontSizeMax", size);
                if (skin != null && skin.tmpFont != null) SetProp(g, "font", skin.tmpFont);
            }
            else
            {
                var tx = go.AddComponent<Text>();
                tx.font = (skin != null && skin.legacyFont != null) ? skin.legacyFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                tx.text = text;
                tx.fontSize = Mathf.Max(8, Mathf.RoundToInt(size));
                tx.alignment = TextAnchor.MiddleCenter;
                tx.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                tx.resizeTextForBestFit = true;
                tx.resizeTextMinSize = Mathf.Max(8, Mathf.RoundToInt(size * 0.4f));
                tx.resizeTextMaxSize = Mathf.Max(8, Mathf.RoundToInt(size));
                g = tx;
            }
            g.color = color;
            g.raycastTarget = false;
            return g;
        }

        static void SetProp(object o, string name, object value)
        {
            PropertyInfo p = o.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (p == null || !p.CanWrite) return;
            if (value != null && !p.PropertyType.IsInstanceOfType(value)) return;
            p.SetValue(o, value, null);
        }

        static void SetEnum(object o, string name, string valueName)
        {
            PropertyInfo p = o.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (p == null || !p.CanWrite || !p.PropertyType.IsEnum) return;
            try { p.SetValue(o, Enum.Parse(p.PropertyType, valueName), null); } catch (ArgumentException) { }
        }

        // ------------------------------------------------------------ Efektler
        static void BuildEffect(Transform parent, EffectChoice effect, PanelSpec spec, PanelTheme theme, float k)
        {
            string name = "FX_" + effect;   // FX_Confetti, FX_GoldSparkles, FX_FallingStars, FX_CoinRain, FX_Snow, FX_Sunburst

            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);

            if (effect == EffectChoice.Sunburst)
            {
                // Panelin arkasında, merkezden dönen ışık hüzmesi
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                float side = Mathf.Max(spec.Size.x, spec.Size.y) * 1.3f * k;
                rt.sizeDelta = new Vector2(side, side);
                rt.anchoredPosition = new Vector2(0f, spec.Size.y * 0.12f * k);
                var sb = go.AddComponent<UISunburst>();
                Color c = theme.Star; c.a = 0.35f;
                sb.color = c;
                rt.SetAsFirstSibling();
                return;
            }

            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            rt.SetAsLastSibling();

            var fx = go.AddComponent<UIConfetti>();
            ConfettiPreset preset = ConfettiPreset.Confetti;
            if (effect == EffectChoice.GoldSparkles) preset = ConfettiPreset.GoldSparkles;
            else if (effect == EffectChoice.FallingStars) preset = ConfettiPreset.FallingStars;
            else if (effect == EffectChoice.CoinRain) preset = ConfettiPreset.CoinRain;
            else if (effect == EffectChoice.Snow) preset = ConfettiPreset.Snow;
            fx.ApplyPreset(preset);

            if (effect == EffectChoice.FallingStars) fx.Sprite = SpriteFactory.Star();
            else if (effect == EffectChoice.CoinRain || effect == EffectChoice.Snow) fx.Sprite = SpriteFactory.Circle();
        }
    }
}
