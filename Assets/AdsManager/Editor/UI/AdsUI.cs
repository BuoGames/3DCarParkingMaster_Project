using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// UI Toolkit için küçük yardımcı fabrikalar. Tüm sekmeler bunları kullanır.
    /// </summary>
    public static class AdsUI
    {
        public static VisualElement Row(params string[] classes)
        {
            var e = new VisualElement();
            e.style.flexDirection = FlexDirection.Row;
            AddClasses(e, classes);
            return e;
        }

        public static VisualElement Column(params string[] classes)
        {
            var e = new VisualElement();
            e.style.flexDirection = FlexDirection.Column;
            AddClasses(e, classes);
            return e;
        }

        public static VisualElement Spacer()
        {
            var e = new VisualElement();
            e.style.flexGrow = 1;
            return e;
        }

        public static Label Text(string content, params string[] classes)
        {
            var l = new Label(content);
            AddClasses(l, classes);
            return l;
        }

        public static VisualElement Card(params string[] classes)
        {
            var e = new VisualElement();
            e.AddToClassList("card");
            AddClasses(e, classes);
            return e;
        }

        public static Button Btn(string text, Action onClick, params string[] classes)
        {
            var b = new Button(onClick) { text = text };
            b.AddToClassList("btn");
            AddClasses(b, classes);
            return b;
        }

        /// <summary>Referanstaki renkli ikon kutucuğu (ağ logosu yerine baş harf).</summary>
        public static VisualElement IconTile(SdkDefinition def, int size = 40)
        {
            var tile = new VisualElement();
            tile.AddToClassList("icon-tile");
            tile.style.width = size;
            tile.style.height = size;
            tile.style.backgroundColor = def.iconColor;

            var letter = new Label(def.iconChar);
            letter.AddToClassList("icon-tile__letter");
            // Koyu ikon rengi üzerinde beyaz, açık renk üzerinde koyu yazı
            float lum = def.iconColor.r * 0.299f + def.iconColor.g * 0.587f + def.iconColor.b * 0.114f;
            letter.style.color = lum > 0.6f ? new Color(0.08f, 0.09f, 0.14f) : Color.white;
            tile.Add(letter);
            return tile;
        }

        public static VisualElement Pill(string text, bool positive)
        {
            var p = new Label(text);
            p.AddToClassList("pill");
            p.AddToClassList(positive ? "pill--on" : "pill--off");
            return p;
        }

        public static VisualElement Chip(string text, params string[] classes)
        {
            var c = new Label(text);
            c.AddToClassList("chip");
            AddClasses(c, classes);
            return c;
        }

        public static VisualElement StatusDot(bool ok)
        {
            var d = new VisualElement();
            d.AddToClassList("dot");
            d.style.backgroundColor = ok ? Hex("#22c55e") : Hex("#64748b");
            return d;
        }

        // --- Form alanları (manuel değişiklik callback'li) ---

        public static VisualElement LabeledText(string label, string value, Action<string> onChange, string placeholder = null)
        {
            var row = Row("field-row");
            var lbl = Text(label, "field-label");
            var tf = new TextField { value = value ?? "" };
            tf.AddToClassList("field-input");
            if (!string.IsNullOrEmpty(placeholder)) SetPlaceholder(tf, placeholder);
            tf.RegisterValueChangedCallback(evt => onChange?.Invoke(evt.newValue));
            row.Add(lbl);
            row.Add(tf);
            return row;
        }

        public static Toggle LabeledToggle(string label, bool value, Action<bool> onChange)
        {
            var t = new Toggle(label) { value = value };
            t.AddToClassList("field-toggle");
            t.RegisterValueChangedCallback(evt => onChange?.Invoke(evt.newValue));
            return t;
        }

        public static EnumField LabeledEnum<T>(string label, T value, Action<T> onChange) where T : Enum
        {
            var e = new EnumField(label, value);
            e.AddToClassList("field-enum");
            e.RegisterValueChangedCallback(evt => onChange?.Invoke((T)evt.newValue));
            return e;
        }

        public static VisualElement SectionTitle(string icon, string title)
        {
            var row = Row("section-title");
            row.Add(Text(icon, "section-title__icon"));
            row.Add(Text(title, "section-title__text"));
            return row;
        }

        public static VisualElement Divider()
        {
            var d = new VisualElement();
            d.AddToClassList("divider");
            return d;
        }

        // --- yardımcılar ---

        private static void AddClasses(VisualElement e, string[] classes)
        {
            if (classes == null) return;
            foreach (var c in classes)
                if (!string.IsNullOrEmpty(c)) e.AddToClassList(c);
        }

        /// <summary>
        /// TextField'a overlay bir placeholder ekler (Unity sürümünden bağımsız, value'yu kirletmez).
        /// </summary>
        public static void SetPlaceholder(TextField field, string placeholder)
        {
            if (field == null || string.IsNullOrEmpty(placeholder)) return;

            var ph = new Label(placeholder);
            ph.pickingMode = PickingMode.Ignore;
            ph.style.position = Position.Absolute;
            ph.style.left = 7;
            ph.style.top = 4;
            ph.style.fontSize = 11;
            ph.style.color = new Color(1f, 1f, 1f, 0.28f);
            field.Add(ph);

            void Update() =>
                ph.style.display = string.IsNullOrEmpty(field.value) ? DisplayStyle.Flex : DisplayStyle.None;

            Update();
            field.RegisterValueChangedCallback(_ => Update());
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
