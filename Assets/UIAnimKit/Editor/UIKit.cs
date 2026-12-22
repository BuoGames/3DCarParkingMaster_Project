using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIAnimKit.EditorTools
{
    /// <summary>Editor temasına (koyu/açık) uyumlu, göz yormayan sade renk paleti.</summary>
    static class Theme
    {
        static bool Dark { get { return EditorGUIUtility.isProSkin; } }
        static Color H(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }
        static Color P(string dark, string light) { return H(Dark ? dark : light); }

        public static Color Bg { get { return P("#1E2227", "#EDEFF2"); } }
        public static Color Panel { get { return P("#252A31", "#E2E5EA"); } }
        public static Color Card { get { return P("#2C323A", "#FFFFFF"); } }
        public static Color Stage { get { return P("#1A1E23", "#D5DAE1"); } }
        public static Color Border { get { return P("#3A424D", "#C3CAD3"); } }
        public static Color Hover { get { return P("#343B45", "#D3D8DF"); } }
        public static Color Text { get { return P("#D8DDE3", "#20252B"); } }
        public static Color Muted { get { return P("#8C96A3", "#69727E"); } }
        public static Color Accent { get { return P("#3FA79C", "#2B8C82"); } }
        public static Color Amber { get { return P("#E2B659", "#D19A2C"); } }
        public static Color DummyFill { get { return P("#566579", "#8497AE"); } }
    }

    /// <summary>UI Toolkit stillerini zincirleme yazmak için kısa yardımcılar.</summary>
    static class UIExt
    {
        public static T Bg<T>(this T e, Color c) where T : VisualElement { e.style.backgroundColor = c; return e; }

        public static T Row<T>(this T e) where T : VisualElement { e.style.flexDirection = FlexDirection.Row; return e; }

        public static T Grow<T>(this T e, float g = 1f) where T : VisualElement { e.style.flexGrow = g; return e; }

        public static T Center<T>(this T e) where T : VisualElement
        {
            e.style.alignItems = Align.Center;
            e.style.justifyContent = Justify.Center;
            return e;
        }

        public static T Size<T>(this T e, float w, float h) where T : VisualElement
        {
            e.style.width = w; e.style.height = h; e.style.flexShrink = 0; return e;
        }

        public static T Pad<T>(this T e, float all) where T : VisualElement { return e.Pad(all, all); }

        public static T Pad<T>(this T e, float v, float h) where T : VisualElement
        {
            e.style.paddingTop = v; e.style.paddingBottom = v;
            e.style.paddingLeft = h; e.style.paddingRight = h;
            return e;
        }

        public static T Radius<T>(this T e, float r) where T : VisualElement
        {
            e.style.borderTopLeftRadius = r; e.style.borderTopRightRadius = r;
            e.style.borderBottomLeftRadius = r; e.style.borderBottomRightRadius = r;
            return e;
        }

        public static T Border<T>(this T e, float w, Color c) where T : VisualElement
        {
            e.style.borderTopWidth = w; e.style.borderBottomWidth = w;
            e.style.borderLeftWidth = w; e.style.borderRightWidth = w;
            return e.BorderColor(c);
        }

        public static T BorderColor<T>(this T e, Color c) where T : VisualElement
        {
            e.style.borderTopColor = c; e.style.borderBottomColor = c;
            e.style.borderLeftColor = c; e.style.borderRightColor = c;
            return e;
        }

        public static T BorderB<T>(this T e, float w, Color c) where T : VisualElement
        { e.style.borderBottomWidth = w; e.style.borderBottomColor = c; return e; }

        public static T BorderT<T>(this T e, float w, Color c) where T : VisualElement
        { e.style.borderTopWidth = w; e.style.borderTopColor = c; return e; }

        public static T BorderL<T>(this T e, float w, Color c) where T : VisualElement
        { e.style.borderLeftWidth = w; e.style.borderLeftColor = c; return e; }

        public static T TextStyle<T>(this T e, float size, Color color, bool bold = false,
            TextAnchor align = TextAnchor.MiddleLeft) where T : VisualElement
        {
            e.style.fontSize = size;
            e.style.color = color;
            e.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            e.style.unityTextAlign = align;
            return e;
        }

        public static T Ellipsis<T>(this T e) where T : VisualElement
        {
            e.style.overflow = Overflow.Hidden;
            e.style.textOverflow = TextOverflow.Ellipsis;
            e.style.whiteSpace = WhiteSpace.NoWrap;
            return e;
        }
    }
}
