#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Level Editor için kod ile çizilen beyaz çizgi ikonlar (64x64, antialias, önbellekli).
    /// Çizerken GUI.DrawTexture(..., color) ile istediğin renge boyanır.
    /// Koordinatlar 64x64, y aşağı doğru.
    /// </summary>
    public static class LevelEditorIcons
    {
        const int S = 64;
        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        public static Texture2D Get(string name)
        {
            if (Cache.TryGetValue(name, out var t) && t != null) return t;
            var c = new Canvas();
            Build(name, c);
            t = c.ToTexture();
            Cache[name] = t;
            return t;
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        static void Build(string n, Canvas c)
        {
            const float w = 5f;
            switch (n)
            {
                case "undo":
                    c.Fill(V(11, 22), V(25, 11), V(25, 33));
                    c.Line(w, V(23, 22), V(40, 22));
                    c.Arc(V(40, 35), 13, -90, 90, w);
                    c.Line(w, V(40, 48), V(22, 48));
                    break;
                case "redo":
                    c.Fill(V(53, 22), V(39, 11), V(39, 33));
                    c.Line(w, V(41, 22), V(24, 22));
                    c.Arc(V(24, 35), 13, 270, 90, w);
                    c.Line(w, V(24, 48), V(42, 48));
                    break;
                case "cursor":
                    c.Fill(V(18, 9), V(18, 50), V(28, 41), V(35, 56), V(42, 53), V(35, 38), V(48, 38));
                    break;
                case "move":
                    c.Line(4.5f, V(32, 13), V(32, 51));
                    c.Line(4.5f, V(13, 32), V(51, 32));
                    c.Fill(V(32, 5), V(23, 16), V(41, 16));
                    c.Fill(V(32, 59), V(23, 48), V(41, 48));
                    c.Fill(V(5, 32), V(16, 23), V(16, 41));
                    c.Fill(V(59, 32), V(48, 23), V(48, 41));
                    break;
                case "rotate":
                    c.Arc(V(32, 34), 18, -55, 215, w);
                    c.Arrow(V(32 + 18 * Mathf.Cos(-55 * Mathf.Deg2Rad), 34 + 18 * Mathf.Sin(-55 * Mathf.Deg2Rad)), V(-0.82f, -0.57f), 11, 8);
                    break;
                case "scale":
                    c.Poly(4.5f, true, V(10, 30), V(34, 30), V(34, 54), V(10, 54));
                    c.Line(4.5f, V(30, 34), V(48, 16));
                    c.Arrow(V(48, 16), V(0.707f, -0.707f), 10, 8);
                    break;
                case "trash":
                    c.Line(w, V(12, 18), V(52, 18));
                    c.Poly(4f, false, V(25, 18), V(25, 10), V(39, 10), V(39, 18));
                    c.Poly(4.5f, true, V(17, 23), V(47, 23), V(44, 55), V(20, 55));
                    c.Line(3.5f, V(28, 30), V(28, 48));
                    c.Line(3.5f, V(36, 30), V(36, 48));
                    break;
                case "eye":
                    c.Arc(V(32, 56), 32, -132, -48, 4.5f);
                    c.Arc(V(32, 8), 32, 48, 132, 4.5f);
                    c.Disc(V(32, 32), 8);
                    break;
                case "layers":
                    c.Fill(V(32, 9), V(55, 21), V(32, 33), V(9, 21));
                    c.Poly(w, false, V(9, 32), V(32, 44), V(55, 32));
                    c.Poly(w, false, V(9, 43), V(32, 55), V(55, 43));
                    break;
                case "fit":
                    c.Poly(w, false, V(10, 24), V(10, 10), V(24, 10));
                    c.Poly(w, false, V(40, 10), V(54, 10), V(54, 24));
                    c.Poly(w, false, V(54, 40), V(54, 54), V(40, 54));
                    c.Poly(w, false, V(24, 54), V(10, 54), V(10, 40));
                    break;
                case "plus":
                    c.Line(w, V(32, 14), V(32, 50));
                    c.Line(w, V(14, 32), V(50, 32));
                    break;
                case "minus":
                    c.Line(w, V(14, 32), V(50, 32));
                    break;
                case "play":
                    c.Fill(V(19, 11), V(53, 32), V(19, 53));
                    break;
                case "save":
                    c.Fill(V(10, 10), V(45, 10), V(54, 19), V(54, 54), V(10, 54));
                    c.Erase();
                    c.Fill(V(19, 13), V(40, 13), V(40, 25), V(19, 25));
                    c.Fill(V(18, 35), V(46, 35), V(46, 50), V(18, 50));
                    c.Draw();
                    break;
                case "folder":
                    c.Fill(V(7, 15), V(26, 15), V(31, 21), V(57, 21), V(57, 51), V(7, 51));
                    break;
                case "search":
                    c.Ring(V(27, 27), 15, w);
                    c.Line(6f, V(38, 38), V(53, 53));
                    break;
                case "car":
                    c.Fill(V(8, 34), V(14, 21), V(22, 13), V(42, 13), V(50, 21), V(56, 34), V(56, 47), V(8, 47));
                    c.Erase();
                    c.Fill(V(19, 25), V(25, 18), V(39, 18), V(45, 25));
                    c.Disc(V(17, 36), 4.5f);
                    c.Disc(V(47, 36), 4.5f);
                    c.Draw();
                    c.Fill(V(10, 46), V(20, 46), V(20, 55), V(10, 55));
                    c.Fill(V(44, 46), V(54, 46), V(54, 55), V(44, 55));
                    break;
                case "levels":
                    c.Line(w, V(23, 18), V(53, 18));
                    c.Line(w, V(23, 32), V(53, 32));
                    c.Line(w, V(23, 46), V(53, 46));
                    c.Disc(V(12, 18), 4.5f); c.Disc(V(12, 32), 4.5f); c.Disc(V(12, 46), 4.5f);
                    break;
                case "edit":
                    c.Fill(V(41, 11), V(53, 23), V(25, 51), V(13, 51), V(13, 39));
                    c.Erase();
                    c.Line(3f, V(35, 17), V(47, 29));
                    c.Draw();
                    break;
                case "settings":
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * 45f * Mathf.Deg2Rad;
                        Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), p = new Vector2(-d.y, d.x);
                        Vector2 m = V(32, 32) + d * 21f;
                        c.Fill(m + d * 6 + p * 5, m + d * 6 - p * 5, m - d * 6 - p * 5, m - d * 6 + p * 5);
                    }
                    c.Disc(V(32, 32), 17);
                    c.Erase(); c.Disc(V(32, 32), 7.5f); c.Draw();
                    break;
                case "clock":
                    c.Ring(V(32, 32), 21, 4.5f);
                    c.Line(4.5f, V(32, 32), V(32, 18));
                    c.Line(4.5f, V(32, 32), V(42, 38));
                    break;
                case "gauge":
                    c.Arc(V(32, 40), 22, 180, 360, 4.5f);
                    c.Line(4.5f, V(32, 40), V(44, 24));
                    c.Disc(V(32, 40), 5);
                    break;
                case "flag":
                    c.Line(4.5f, V(16, 9), V(16, 57));
                    c.Fill(V(16, 11), V(51, 11), V(43, 22), V(51, 33), V(16, 33));
                    break;
                case "checker":
                    c.Line(4.5f, V(16, 9), V(16, 57));
                    c.Poly(3f, true, V(16, 11), V(52, 11), V(52, 35), V(16, 35));
                    for (int i = 0; i < 4; i++)
                        for (int j = 0; j < 2; j++)
                            if ((i + j) % 2 == 0)
                            {
                                float x = 16 + i * 9, y = 11 + j * 12;
                                c.Fill(V(x, y), V(x + 9, y), V(x + 9, y + 12), V(x, y + 12));
                            }
                    break;
                case "grid9":
                    for (int i = 0; i < 3; i++)
                        for (int j = 0; j < 3; j++)
                        {
                            float x = 10 + i * 16, y = 10 + j * 16;
                            c.Fill(V(x, y), V(x + 11, y), V(x + 11, y + 11), V(x, y + 11));
                        }
                    break;
                case "cube":
                    c.Poly(4f, true, V(32, 8), V(54, 20), V(54, 44), V(32, 56), V(10, 44), V(10, 20));
                    c.Poly(4f, false, V(10, 20), V(32, 32), V(54, 20));
                    c.Line(4f, V(32, 32), V(32, 56));
                    break;
                case "chevdown": c.Poly(w, false, V(20, 26), V(32, 38), V(44, 26)); break;
                case "chevup": c.Poly(w, false, V(20, 38), V(32, 26), V(44, 38)); break;
                case "chevright": c.Poly(w, false, V(26, 20), V(38, 32), V(26, 44)); break;
                case "copy":
                    c.Poly(4.5f, true, V(22, 22), V(52, 22), V(52, 54), V(22, 54));
                    c.Poly(4.5f, false, V(12, 42), V(12, 10), V(42, 10));
                    break;
                case "focus":
                    c.Ring(V(32, 32), 12, 4.5f);
                    c.Line(4.5f, V(32, 6), V(32, 18)); c.Line(4.5f, V(32, 46), V(32, 58));
                    c.Line(4.5f, V(6, 32), V(18, 32)); c.Line(4.5f, V(46, 32), V(58, 32));
                    break;
                default:
                    c.Disc(V(32, 32), 10);
                    break;
            }
        }

        // ------------------------------------------------------------------
        class Canvas
        {
            readonly float[] _a = new float[S * S];
            bool _erase;

            public void Erase() => _erase = true;
            public void Draw() => _erase = false;

            void Put(int i, float cov)
            {
                if (cov <= 0f) return;
                _a[i] = _erase ? Mathf.Min(_a[i], 1f - cov) : Mathf.Max(_a[i], cov);
            }

            static float SegDist(Vector2 p, Vector2 a, Vector2 b)
            {
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
                return (p - (a + ab * t)).magnitude;
            }

            public void Line(float w, Vector2 a, Vector2 b)
            {
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float d = SegDist(new Vector2(x + 0.5f, y + 0.5f), a, b);
                        Put(y * S + x, Mathf.Clamp01(w * 0.5f - d + 0.5f));
                    }
            }

            public void Poly(float w, bool closed, params Vector2[] p)
            {
                for (int i = 0; i < p.Length - 1; i++) Line(w, p[i], p[i + 1]);
                if (closed && p.Length > 2) Line(w, p[p.Length - 1], p[0]);
            }

            public void Arc(Vector2 c, float r, float a0, float a1, float w)
            {
                int n = Mathf.Max(8, Mathf.CeilToInt(Mathf.Abs(a1 - a0) / 7f));
                var pts = new Vector2[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                    pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                }
                Poly(w, false, pts);
            }

            public void Ring(Vector2 c, float r, float w) => Arc(c, r, 0, 360, w);

            public void Disc(Vector2 c, float r)
            {
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float d = (new Vector2(x + 0.5f, y + 0.5f) - c).magnitude;
                        Put(y * S + x, Mathf.Clamp01(r - d + 0.5f));
                    }
            }

            public void Arrow(Vector2 at, Vector2 dir, float len, float half)
            {
                dir.Normalize();
                Vector2 perp = new Vector2(-dir.y, dir.x);
                Fill(at + dir * len * 0.6f, at - dir * len * 0.4f + perp * half, at - dir * len * 0.4f - perp * half);
            }

            public void Fill(params Vector2[] p)
            {
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        Vector2 q = new Vector2(x + 0.5f, y + 0.5f);
                        bool inside = false;
                        float dmin = float.MaxValue;
                        for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                        {
                            if (((p[i].y > q.y) != (p[j].y > q.y)) &&
                                (q.x < (p[j].x - p[i].x) * (q.y - p[i].y) / (p[j].y - p[i].y) + p[i].x))
                                inside = !inside;
                            dmin = Mathf.Min(dmin, SegDist(q, p[j], p[i]));
                        }
                        Put(y * S + x, inside ? Mathf.Clamp01(0.5f + dmin) : Mathf.Clamp01(0.5f - dmin));
                    }
            }

            public Texture2D ToTexture()
            {
                var t = new Texture2D(S, S, TextureFormat.RGBA32, true)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Trilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        byte a = (byte)Mathf.RoundToInt(_a[y * S + x] * 255f);
                        px[(S - 1 - y) * S + x] = new Color32(255, 255, 255, a);
                    }
                t.SetPixels32(px);
                t.Apply(true);
                return t;
            }
        }
    }
}
#endif
