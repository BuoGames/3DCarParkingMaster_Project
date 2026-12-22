using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIAnimKit.EditorTools
{
    /// <summary>Panel şablonunun pencere içindeki canlı örneği (UI Toolkit). Seçili tema ve efektleri yansıtır.</summary>
    static class PanelMock
    {
        /// <param name="map">Verilirse her şablon elemanının VisualElement karşılığı doldurulur (animasyon önizlemesi için).</param>
        public static VisualElement Build(PanelSpec spec, PanelTheme theme, float s, ICollection<EffectChoice> fx,
            Dictionary<ElemSpec, VisualElement> map = null)
        {
            var root = new VisualElement().Size(spec.Size.x * s, spec.Size.y * s);
            if (spec.HasBackground)
            {
                root.Bg(theme.PanelBg).Radius(Mathf.Max(4f, 44f * s));
                root.Border(Mathf.Max(1f, theme.BorderWidth * s), theme.PanelBorder);
            }
            root.style.overflow = Overflow.Hidden;

            if (fx != null && fx.Contains(EffectChoice.Sunburst)) AddSunburst(root, spec, theme, s);
            foreach (ElemSpec e in spec.Elems)
            {
                VisualElement el = MakeElem(e, spec, theme, s);
                root.Add(el);
                if (map != null) map[e] = el;
            }
            if (fx != null)
                foreach (EffectChoice c in fx)
                    if (c != EffectChoice.None && c != EffectChoice.Sunburst) AddFx(root, c, spec, s);
            return root;
        }

        static VisualElement MakeElem(ElemSpec e, PanelSpec spec, PanelTheme theme, float s)
        {
            float w = e.Size.x * s, h = e.Size.y * s;
            float left = (spec.Size.x * 0.5f + e.Pos.x - e.Size.x * 0.5f) * s;
            float top = (spec.Size.y * 0.5f - e.Pos.y - e.Size.y * 0.5f) * s;
            float font = Mathf.Max(7f, e.Font * s);

            VisualElement el;
            switch (e.Kind)
            {
                case ElemKind.Title:
                case ElemKind.Label:
                    el = new Label(e.Text).TextStyle(font, theme.Get(e.Role), e.Kind == ElemKind.Title, TextAnchor.MiddleCenter);
                    el.style.whiteSpace = WhiteSpace.NoWrap;
                    el.style.overflow = Overflow.Hidden;
                    break;

                case ElemKind.Star:
                    el = DummyFactory.StarShape(theme.Star, Mathf.Min(w, h));
                    break;

                case ElemKind.Pill:
                    el = new VisualElement().Bg(theme.Get(e.Role)).Radius(h * 0.5f).Center();
                    if (!string.IsNullOrEmpty(e.Text))
                        el.Add(new Label(e.Text).TextStyle(font, theme.Get(e.TextRole), true, TextAnchor.MiddleCenter));
                    break;

                case ElemKind.Icon:
                case ElemKind.Close:
                    el = new VisualElement().Bg(theme.Get(e.Role)).Radius(Mathf.Min(w, h) * 0.5f).Center();
                    if (!string.IsNullOrEmpty(e.Text))
                        el.Add(new Label(e.Text).TextStyle(font, theme.Get(e.TextRole), true, TextAnchor.MiddleCenter));
                    break;

                default: // Button
                    el = new VisualElement().Bg(theme.Get(e.Role)).Radius(h * 0.3f).Center();
                    var lbl = new Label(e.Text).TextStyle(font, theme.Get(e.TextRole), true, TextAnchor.MiddleCenter);
                    lbl.style.whiteSpace = WhiteSpace.NoWrap;
                    el.Add(lbl);
                    break;
            }

            el.style.position = Position.Absolute;
            el.style.left = left; el.style.top = top;
            el.style.width = w; el.style.height = h;
            if (Mathf.Abs(e.Rot) > 0.01f) el.style.rotate = new Rotate(new Angle(-e.Rot, AngleUnit.Degree));
            return el;
        }

        // Arkada dönen ışık hüzmesini temsil eden ince, yarı saydam çubuklar
        static void AddSunburst(VisualElement root, PanelSpec spec, PanelTheme theme, float s)
        {
            Color c = theme.Star; c.a = 0.22f;
            float cx = spec.Size.x * 0.5f * s;
            float cy = spec.Size.y * (0.5f - 0.12f) * s;
            float len = Mathf.Max(spec.Size.x, spec.Size.y) * 1.3f * s;
            const int rays = 7;
            for (int i = 0; i < rays; i++)
            {
                float rw = Mathf.Max(3f, spec.Size.x * 0.09f * s);
                var ray = new VisualElement().Bg(c);
                ray.style.position = Position.Absolute;
                ray.style.width = rw;
                ray.style.height = len;
                ray.style.left = cx - rw * 0.5f;
                ray.style.top = cy - len * 0.5f;
                ray.style.rotate = new Rotate(new Angle(i * 180f / rays, AngleUnit.Degree));
                root.Add(ray);
            }
        }

        // Efektin ne tür parçacık üreteceğini gösteren sabit bir serpiştirme
        static void AddFx(VisualElement root, EffectChoice fx, PanelSpec spec, float s)
        {
            var rnd = new System.Random(11 + (int)fx);
            Color[] palette;
            int n;
            float baseSize;
            bool circle = false, star = false;
            float aspect = 1f;

            switch (fx)
            {
                case EffectChoice.Confetti:
                    palette = new[] { new Color(1f, .36f, .36f), new Color(1f, .77f, 0f), new Color(.25f, .77f, 1f), new Color(.47f, .86f, .47f), new Color(.75f, .47f, 1f) };
                    n = 20; baseSize = 20f; aspect = 0.5f;
                    break;
                case EffectChoice.FallingStars:
                    palette = new[] { new Color(1f, .84f, .4f), new Color(1f, .93f, .67f), Color.white };
                    n = 9; baseSize = 34f; star = true;
                    break;
                case EffectChoice.CoinRain:
                    palette = new[] { new Color(1f, .79f, .16f), new Color(1f, .70f, 0f), new Color(1f, .88f, .51f) };
                    n = 10; baseSize = 42f; circle = true;
                    break;
                case EffectChoice.Snow:
                    palette = new[] { Color.white, new Color(.86f, .92f, 1f), new Color(.78f, .88f, 1f) };
                    n = 24; baseSize = 12f; circle = true;
                    break;
                default: // GoldSparkles
                    palette = new[] { new Color(1f, .84f, .4f), new Color(1f, .93f, .67f), Color.white };
                    n = 16; baseSize = 12f;
                    break;
            }

            for (int i = 0; i < n; i++)
            {
                float size = Mathf.Max(3f, baseSize * s * (0.7f + (float)rnd.NextDouble() * 0.6f));
                Color c = palette[rnd.Next(palette.Length)];
                VisualElement p;
                if (star) p = DummyFactory.StarShape(c, size);
                else if (circle) p = new VisualElement().Size(size, size).Radius(size * 0.5f).Bg(c);
                else p = new VisualElement().Size(size * aspect, size).Bg(c);

                p.style.position = Position.Absolute;
                p.style.left = (float)rnd.NextDouble() * spec.Size.x * s * 0.95f;
                p.style.top = (float)rnd.NextDouble() * spec.Size.y * s * 0.85f;
                if (!circle) p.style.rotate = new Rotate(new Angle((float)rnd.NextDouble() * 180f, AngleUnit.Degree));
                root.Add(p);
            }
        }
    }
}
