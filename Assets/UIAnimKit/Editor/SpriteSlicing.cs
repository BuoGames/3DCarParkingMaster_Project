using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace UIAnimKit.EditorTools
{
    /// <summary>
    /// Sprite sheet dilimleme (alfa tabanlı otomatik / grid), Auto 9-Slice tahmini ve sonucu
    /// Unity'nin Sprite Editor veri API'si (ISpriteEditorDataProvider) ile importer'a yazma.
    /// </summary>
    static class SpriteSlicing
    {
        public sealed class Pixels
        {
            public Color32[] Data;
            public int W, H;
        }

        public sealed class SliceOptions
        {
            public string Prefix = "Sprite";
            public int Digits = 2;
            public SpriteAlignment Alignment = SpriteAlignment.Center;
            public Vector2 Pivot = new Vector2(0.5f, 0.5f);
            public bool Mobile = true;
            public bool KeepNames = true;
        }

        // ---------------------------------------------------------------- Piksel okuma
        public static Pixels Load(string assetPath)
        {
            string ext = Path.GetExtension(assetPath).ToLowerInvariant();
            if (ext == ".png" || ext == ".jpg" || ext == ".jpeg")
            {
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    if (t.LoadImage(File.ReadAllBytes(assetPath), false))
                        return new Pixels { Data = t.GetPixels32(), W = t.width, H = t.height };
                }
                finally { UnityEngine.Object.DestroyImmediate(t); }
            }

            // Diğer formatlar (psd, tga...): texture'ı RenderTexture üzerinden oku
            var src = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (src == null) return null;
            RenderTexture rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            RenderTexture prev = RenderTexture.active;
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            var tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var result = new Pixels { Data = tex.GetPixels32(), W = tex.width, H = tex.height };
            UnityEngine.Object.DestroyImmediate(tex);
            return result;
        }

        // ---------------------------------------------------------------- Otomatik dilimleme (alfa adaları)
        public static List<RectInt> DetectIslands(Pixels p, int alphaThreshold, int mergeDistance, int minSize)
        {
            int w = p.W, h = p.H, total = w * h;
            var visited = new bool[total];
            var stack = new int[total];
            var rects = new List<RectInt>();

            for (int i = 0; i < total; i++)
            {
                if (visited[i] || p.Data[i].a <= alphaThreshold) continue;

                int sp = 0;
                stack[sp++] = i;
                visited[i] = true;
                int minX = w, minY = h, maxX = -1, maxY = -1;

                while (sp > 0)
                {
                    int cur = stack[--sp];
                    int x = cur % w, y = cur / w;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;

                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int ny = y + dy;
                        if (ny < 0 || ny >= h) continue;
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx;
                            if (nx < 0 || nx >= w || (dx == 0 && dy == 0)) continue;
                            int q = ny * w + nx;
                            if (visited[q] || p.Data[q].a <= alphaThreshold) continue;
                            visited[q] = true;
                            stack[sp++] = q;
                        }
                    }
                }
                rects.Add(new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1));
            }

            rects = MergeNear(rects, mergeDistance);
            rects = rects.Where(r => !(r.width < minSize && r.height < minSize)).ToList();
            SortReadingOrder(rects);
            return rects;
        }

        static List<RectInt> MergeNear(List<RectInt> rects, int dist)
        {
            if (dist < 0 || rects.Count > 6000) return rects;
            var list = new List<RectInt>(rects);
            bool changed;
            do
            {
                changed = false;
                for (int i = 0; i < list.Count; i++)
                    for (int j = i + 1; j < list.Count; j++)
                        if (Near(list[i], list[j], dist))
                        {
                            list[i] = Union(list[i], list[j]);
                            list.RemoveAt(j);
                            j = i;
                            changed = true;
                        }
            } while (changed);
            return list;
        }

        static bool Near(RectInt a, RectInt b, int d)
        {
            return a.xMin - d <= b.xMax && a.xMax + d >= b.xMin && a.yMin - d <= b.yMax && a.yMax + d >= b.yMin;
        }

        static RectInt Union(RectInt a, RectInt b)
        {
            int x0 = Mathf.Min(a.xMin, b.xMin), y0 = Mathf.Min(a.yMin, b.yMin);
            int x1 = Mathf.Max(a.xMax, b.xMax), y1 = Mathf.Max(a.yMax, b.yMax);
            return new RectInt(x0, y0, x1 - x0, y1 - y0);
        }

        /// <summary>Üstten alta, soldan sağa okuma sırası.</summary>
        public static void SortReadingOrder(List<RectInt> rects)
        {
            if (rects.Count < 2) return;
            rects.Sort((a, b) => (b.y + b.height * 0.5f).CompareTo(a.y + a.height * 0.5f));

            var rows = new List<List<RectInt>>();
            foreach (RectInt r in rects)
            {
                List<RectInt> row = rows.Count > 0 ? rows[rows.Count - 1] : null;
                bool sameRow = false;
                if (row != null)
                {
                    RectInt first = row[0];
                    float tol = Mathf.Min(first.height, r.height) * 0.5f;
                    sameRow = Mathf.Abs((first.y + first.height * 0.5f) - (r.y + r.height * 0.5f)) <= tol;
                }
                if (!sameRow) { row = new List<RectInt>(); rows.Add(row); }
                row.Add(r);
            }

            rects.Clear();
            foreach (List<RectInt> row in rows)
            {
                row.Sort((a, b) => a.x.CompareTo(b.x));
                rects.AddRange(row);
            }
        }

        // ---------------------------------------------------------------- Grid dilimleme
        public static List<RectInt> Grid(Pixels p, Vector2Int cell, Vector2Int offset, Vector2Int pad,
            bool skipEmpty, bool trim, int alphaThreshold)
        {
            var res = new List<RectInt>();
            if (cell.x < 1 || cell.y < 1) return res;
            int stepX = cell.x + pad.x, stepY = cell.y + pad.y;

            for (int top = p.H - offset.y; top - cell.y >= 0; top -= stepY)
                for (int x = offset.x; x + cell.x <= p.W; x += stepX)
                {
                    var r = new RectInt(x, top - cell.y, cell.x, cell.y);
                    if (trim) { if (!TrimToAlpha(p, ref r, alphaThreshold)) continue; }
                    else if (skipEmpty && IsEmpty(p, r, alphaThreshold)) continue;
                    res.Add(r);
                }
            return res;
        }

        static bool IsEmpty(Pixels p, RectInt r, int thr)
        {
            for (int y = r.yMin; y < r.yMax; y++)
                for (int x = r.xMin; x < r.xMax; x++)
                    if (p.Data[y * p.W + x].a > thr) return false;
            return true;
        }

        static bool TrimToAlpha(Pixels p, ref RectInt r, int thr)
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            for (int y = r.yMin; y < r.yMax; y++)
                for (int x = r.xMin; x < r.xMax; x++)
                    if (p.Data[y * p.W + x].a > thr)
                    {
                        if (x < minX) minX = x; if (x > maxX) maxX = x;
                        if (y < minY) minY = y; if (y > maxY) maxY = y;
                    }
            if (maxX < 0) return false;
            r = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
            return true;
        }

        // ---------------------------------------------------------------- Importer'a yazma (SpriteApi üzerinden)
        /// <returns>Oluşturulan sprite sayısı; API yoksa -1; hata olursa 0.</returns>
        public static int ApplySlices(string path, List<RectInt> rects, SliceOptions o)
        {
            if (!SpriteApi.Available) return -1;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return 0;

            try
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Multiple;
                if (o.Mobile)
                {
                    imp.mipmapEnabled = false;
                    imp.isReadable = false;
                    imp.alphaIsTransparency = true;
                    imp.filterMode = FilterMode.Bilinear;
                }
                imp.SaveAndReimport();   // sağlayıcının "Multiple" modu görmesi için

                object ctx;
                List<SpriteApi.RectData> old = SpriteApi.Read(imp, out ctx);
                var used = new HashSet<SpriteApi.RectData>();
                var list = new List<SpriteApi.RectData>();

                for (int i = 0; i < rects.Count; i++)
                {
                    RectInt r = rects[i];
                    var rect = new Rect(r.x, r.y, r.width, r.height);
                    SpriteApi.RectData match = o.KeepNames ? FindMatch(old, used, rect) : null;
                    if (match != null) used.Add(match);

                    list.Add(new SpriteApi.RectData
                    {
                        Name = match != null ? match.Name : o.Prefix + "_" + (i + 1).ToString("D" + Mathf.Clamp(o.Digits, 1, 6)),
                        Rect = rect,
                        Alignment = o.Alignment,
                        Pivot = o.Pivot,
                        Border = match != null ? match.Border : Vector4.zero,
                        Id = match != null ? match.Id : GUID.Generate()
                    });
                }

                SpriteApi.Write(imp, ctx, list, true);
                imp.SaveAndReimport();
                return list.Count;
            }
            catch (Exception e)
            {
                Debug.LogError("[UIAnimKit] Sprite dilimleme hatası (" + path + ", mod: " + SpriteApi.Mode + "): " + (e.InnerException ?? e));
                return 0;
            }
        }

        static SpriteApi.RectData FindMatch(List<SpriteApi.RectData> old, HashSet<SpriteApi.RectData> used, Rect rect)
        {
            SpriteApi.RectData best = null;
            float bestScore = 0.6f;   // en az %60 örtüşme
            foreach (SpriteApi.RectData o in old)
            {
                if (used.Contains(o)) continue;
                float ix = Mathf.Max(0f, Mathf.Min(o.Rect.xMax, rect.xMax) - Mathf.Max(o.Rect.xMin, rect.xMin));
                float iy = Mathf.Max(0f, Mathf.Min(o.Rect.yMax, rect.yMax) - Mathf.Max(o.Rect.yMin, rect.yMin));
                float inter = ix * iy;
                float union = o.Rect.width * o.Rect.height + rect.width * rect.height - inter;
                float score = union > 0f ? inter / union : 0f;
                if (score > bestScore) { bestScore = score; best = o; }
            }
            return best;
        }

        /// <summary>Verilen sprite adlarına 9-slice border yazar. Single modda tüm görsele uygular.</summary>
        public static bool ApplyBorders(string path, Dictionary<string, Vector4> byName, Vector4? single)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return false;

            if (imp.spriteImportMode != SpriteImportMode.Multiple)
            {
                if (single.HasValue) imp.spriteBorder = single.Value;
                imp.SaveAndReimport();
                return true;
            }

            if (!SpriteApi.Available) return false;
            try
            {
                object ctx;
                List<SpriteApi.RectData> rects = SpriteApi.Read(imp, out ctx);
                foreach (SpriteApi.RectData r in rects)
                {
                    Vector4 b;
                    if (byName.TryGetValue(r.Name, out b)) r.Border = b;
                }
                SpriteApi.Write(imp, ctx, rects, false);
                imp.SaveAndReimport();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[UIAnimKit] Border yazma hatası (" + path + ", mod: " + SpriteApi.Mode + "): " + (e.InnerException ?? e));
                return false;
            }
        }

        // ---------------------------------------------------------------- Auto 9-Slice tahmini
        /// <summary>
        /// Border = (sol, alt, sağ, üst). Önce "birbirinin aynı olan orta sütun/satırlar" aranır (yatay/dikey gerilebilen bölge);
        /// bulunamazsa köşe yuvarlaklığı alfa'dan tahmin edilir; o da yoksa %25 varsayılır.
        /// </summary>
        public static Vector4 EstimateBorder(Pixels p, RectInt r, int tolerance, bool symmetric)
        {
            int w = r.width, h = r.height;
            if (w < 6 || h < 6) return Vector4.zero;

            int l, rr, b, t;
            bool okX = StretchBorders(w, x => ColumnsSame(p, r, x - 1, x, tolerance), out l, out rr);
            bool okY = StretchBorders(h, y => RowsSame(p, r, y - 1, y, tolerance), out b, out t);

            if (!okX || !okY)
            {
                int cl, cr, cb, ct;
                CornerBorders(p, r, out cl, out cr, out cb, out ct);
                if (!okX) { l = cl; rr = cr; }
                if (!okY) { b = cb; t = ct; }
            }

            if (l + rr == 0 && b + t == 0)
            {
                int d = Mathf.Max(2, Mathf.RoundToInt(Mathf.Min(w, h) * 0.25f));
                l = rr = b = t = d;
            }

            if (symmetric)
            {
                l = rr = Mathf.Max(l, rr);
                b = t = Mathf.Max(b, t);
            }

            l = Mathf.Clamp(l, 0, w / 2 - 1); rr = Mathf.Clamp(rr, 0, w / 2 - 1);
            b = Mathf.Clamp(b, 0, h / 2 - 1); t = Mathf.Clamp(t, 0, h / 2 - 1);
            return new Vector4(l, b, rr, t);
        }

        /// <summary>Tek eksende gerilebilir (birbirinin aynı) bölgeyi bulup iki taraf border'ını döndürür.</summary>
        static bool StretchBorders(int n, Func<int, bool> sameAsPrev, out int before, out int after)
        {
            before = after = 0;
            var flags = new bool[n];
            for (int i = 1; i < n; i++) flags[i] = sameAsPrev(i);

            // Merkezi kapsayan koşuyu tercih et, yoksa en uzununu seç
            int a = -1, b = -1;
            int c = n / 2;
            if (flags[c])
            {
                a = c; b = c;
                while (a - 1 >= 1 && flags[a - 1]) a--;
                while (b + 1 < n && flags[b + 1]) b++;
            }
            else
            {
                int bestLen = 0;
                for (int i = 1; i < n; i++)
                {
                    if (!flags[i]) continue;
                    int j = i;
                    while (j + 1 < n && flags[j + 1]) j++;
                    if (j - i + 1 > bestLen) { bestLen = j - i + 1; a = i; b = j; }
                    i = j;
                }
            }
            if (a < 0) return false;

            before = a - 1;
            after = n - 1 - b;
            int sum = before + after;
            return sum >= 2 && sum <= n * 0.9f;
        }

        static bool ColumnsSame(Pixels p, RectInt r, int x0, int x1, int tol)
        {
            for (int y = 0; y < r.height; y++)
                if (!Same(p.Data[(r.y + y) * p.W + r.x + x0], p.Data[(r.y + y) * p.W + r.x + x1], tol)) return false;
            return true;
        }

        static bool RowsSame(Pixels p, RectInt r, int y0, int y1, int tol)
        {
            for (int x = 0; x < r.width; x++)
                if (!Same(p.Data[(r.y + y0) * p.W + r.x + x], p.Data[(r.y + y1) * p.W + r.x + x], tol)) return false;
            return true;
        }

        static bool Same(Color32 a, Color32 b, int tol)
        {
            if (a.a <= 4 && b.a <= 4) return true;
            return Mathf.Abs(a.r - b.r) <= tol && Mathf.Abs(a.g - b.g) <= tol
                && Mathf.Abs(a.b - b.b) <= tol && Mathf.Abs(a.a - b.a) <= tol;
        }

        // Yuvarlak köşeli şekillerde: üst/alt satırın ve sol/sağ sütunun ilk-son opak pikseli köşe yarıçapını verir
        static void CornerBorders(Pixels p, RectInt r, out int l, out int rr, out int b, out int t)
        {
            int w = r.width, h = r.height;
            Func<int, int, byte> A = (x, y) => p.Data[(r.y + y) * p.W + r.x + x].a;

            int topL = FirstX(w, x => A(x, h - 1)), topR = w - 1 - LastX(w, x => A(x, h - 1));
            int botL = FirstX(w, x => A(x, 0)), botR = w - 1 - LastX(w, x => A(x, 0));
            int leftB = FirstX(h, y => A(0, y)), leftT = h - 1 - LastX(h, y => A(0, y));
            int rightB = FirstX(h, y => A(w - 1, y)), rightT = h - 1 - LastX(h, y => A(w - 1, y));

            l = Mathf.Max(topL, botL);
            rr = Mathf.Max(topR, botR);
            b = Mathf.Max(leftB, rightB);
            t = Mathf.Max(leftT, rightT);
            if (l > 0) l += 1;
            if (rr > 0) rr += 1;
            if (b > 0) b += 1;
            if (t > 0) t += 1;
        }

        static int FirstX(int n, Func<int, byte> alpha)
        {
            for (int i = 0; i < n; i++) if (alpha(i) > 128) return i;
            return 0;
        }

        static int LastX(int n, Func<int, byte> alpha)
        {
            for (int i = n - 1; i >= 0; i--) if (alpha(i) > 128) return i;
            return n - 1;
        }

        // ---------------------------------------------------------------- Yardımcı
        /// <summary>"Frame_2" &lt; "Frame_10" olacak şekilde doğal sıralama.</summary>
        public static int NaturalCompare(string a, string b)
        {
            string[] pa = Regex.Split(a, @"(\d+)");
            string[] pb = Regex.Split(b, @"(\d+)");
            for (int i = 0; i < Mathf.Min(pa.Length, pb.Length); i++)
            {
                long na, nb;
                int c = (long.TryParse(pa[i], out na) && long.TryParse(pb[i], out nb))
                    ? na.CompareTo(nb)
                    : string.Compare(pa[i], pb[i], StringComparison.OrdinalIgnoreCase);
                if (c != 0) return c;
            }
            return pa.Length.CompareTo(pb.Length);
        }
    }
}
