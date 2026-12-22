using UnityEngine;
using UnityEngine.UIElements;

namespace UIAnimKit.EditorTools
{
    /// <summary>Önizlemelerde kullanılan örnek şekiller (panel, buton, yazı, ikon, yıldız).</summary>
    static class DummyFactory
    {
        public static VisualElement Build(PreviewShape shape, float k)
        {
            VisualElement d;
            switch (shape)
            {
                case PreviewShape.Button:
                    d = new Label("PLAY").TextStyle(11f * k, Color.white, true, TextAnchor.MiddleCenter)
                        .Size(86 * k, 30 * k).Radius(15 * k).Bg(Theme.Accent);
                    break;

                case PreviewShape.Text:
                    d = new Label("+250").TextStyle(24f * k, Theme.Amber, true, TextAnchor.MiddleCenter);
                    d.style.flexShrink = 0;
                    break;

                case PreviewShape.Icon:
                    d = new VisualElement().Size(40 * k, 40 * k).Radius(11 * k).Bg(Theme.Amber).Center();
                    d.Add(new VisualElement().Size(18 * k, 18 * k).Radius(9 * k).Bg(new Color(1f, 1f, 1f, 0.55f)));
                    break;

                default: // Panel
                    d = new VisualElement().Size(100 * k, 72 * k).Radius(9 * k).Bg(Theme.DummyFill);
                    d.style.alignItems = Align.Center;

                    var title = new VisualElement().Size(60 * k, 8 * k).Radius(4 * k).Bg(Theme.Accent);
                    title.style.marginTop = 9 * k;

                    var stars = new VisualElement().Row();
                    stars.style.marginTop = 9 * k;
                    for (int i = 0; i < 3; i++)
                    {
                        var s = new VisualElement().Size(11 * k, 11 * k).Radius(6 * k).Bg(Theme.Amber);
                        s.style.marginLeft = 3 * k; s.style.marginRight = 3 * k;
                        stars.Add(s);
                    }

                    var btn = new VisualElement().Size(46 * k, 11 * k).Radius(6 * k).Bg(Theme.Accent);
                    btn.style.marginTop = 9 * k;

                    d.Add(title); d.Add(stars); d.Add(btn);
                    break;
            }
            return d;
        }

        /// <summary>İki kare üst üste (biri 45° döndürülmüş) = yıldız. Font bağımsız.</summary>
        public static VisualElement StarShape(Color color, float size)
        {
            var host = new VisualElement().Size(size, size);
            float sq = size * 0.62f;
            float off = (size - sq) * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                var q = new VisualElement().Size(sq, sq).Bg(color);
                q.style.position = Position.Absolute;
                q.style.left = off; q.style.top = off;
                if (i == 1) q.style.rotate = new Rotate(new Angle(45f, AngleUnit.Degree));
                host.Add(q);
            }
            return host;
        }
    }
}
