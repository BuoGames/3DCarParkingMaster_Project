using UnityEngine;
using UnityEngine.UIElements;

namespace UIAnimKit.EditorTools
{
    /// <summary>Preset'in ease eğrisini çizen küçük grafik (Back/Elastic gibi taşmalar görünür).</summary>
    sealed class EaseGraph : VisualElement
    {
        readonly UIAnimBase _anim;

        public EaseGraph(UIAnimBase anim)
        {
            _anim = anim;
            style.height = 70;
            style.flexShrink = 0;
            style.backgroundColor = Theme.Stage;
            style.borderTopLeftRadius = 6; style.borderTopRightRadius = 6;
            style.borderBottomLeftRadius = 6; style.borderBottomRightRadius = 6;
            generateVisualContent += Draw;
            schedule.Execute(MarkDirtyRepaint).Every(250);   // ayar değişince eğri güncellensin
        }

        void Draw(MeshGenerationContext mgc)
        {
            Rect r = contentRect;
            if (r.width < 8f || r.height < 8f || _anim == null) return;

            const int N = 48;
            var v = new float[N + 1];
            float min = 0f, max = 1f;
            for (int i = 0; i <= N; i++)
            {
                v[i] = EaseFunctions.Evaluate(_anim.EaseType, i / (float)N, _anim.CustomCurve);
                if (v[i] < min) min = v[i];
                if (v[i] > max) max = v[i];
            }

            const float pad = 8f;
            float range = Mathf.Max(0.0001f, max - min);
            float w = r.width - pad * 2f, h = r.height - pad * 2f;
            System.Func<float, float, Vector2> P = (t, val) =>
                new Vector2(pad + t * w, r.height - pad - (val - min) / range * h);

            var p = mgc.painter2D;

            // 0 ve 1 referans çizgileri
            p.lineWidth = 1f;
            p.strokeColor = Theme.Border;
            p.BeginPath(); p.MoveTo(P(0f, 0f)); p.LineTo(P(1f, 0f)); p.Stroke();
            p.BeginPath(); p.MoveTo(P(0f, 1f)); p.LineTo(P(1f, 1f)); p.Stroke();

            // Eğri
            p.lineWidth = 2f;
            p.strokeColor = Theme.Accent;
            p.BeginPath();
            p.MoveTo(P(0f, v[0]));
            for (int i = 1; i <= N; i++) p.LineTo(P(i / (float)N, v[i]));
            p.Stroke();
        }
    }
}
