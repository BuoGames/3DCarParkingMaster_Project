using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace UIAnimKit.EditorTools
{
    /// <summary>
    /// Panel şablonları için gereken sprite'ları koddan üretir (yuvarlak köşeli kutu, daire, yıldız)
    /// ve Assets/UIAnimKit/Generated altına kaydeder. Bir kez üretilir, sonra yeniden kullanılır.
    /// </summary>
    static class SpriteFactory
    {
        const string KitFolder = "Assets/UIAnimKit";
        const string Folder = "Assets/UIAnimKit/Generated";

        public static Sprite RoundedRect()
        {
            UIAnimKitSkin sk = KitSettings.Skin;
            if (sk != null && sk.roundedRect != null) return sk.roundedRect;
            return GetOrCreate("RoundedRect.png", 128, (x, y, n) =>
            {
                float px = x + 0.5f - n * 0.5f, py = y + 0.5f - n * 0.5f;
                float half = n * 0.5f, r = 40f;
                float qx = Mathf.Abs(px) - (half - r), qy = Mathf.Abs(py) - (half - r);
                float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                float sd = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                return Mathf.Clamp01(0.5f - sd);
            }, new Vector4(44, 44, 44, 44));
        }

        public static Sprite Circle()
        {
            UIAnimKitSkin sk = KitSettings.Skin;
            if (sk != null && sk.circle != null) return sk.circle;
            return GetOrCreate("Circle.png", 128, (x, y, n) =>
            {
                float px = x + 0.5f - n * 0.5f, py = y + 0.5f - n * 0.5f;
                float sd = Mathf.Sqrt(px * px + py * py) - (n * 0.5f - 1.5f);
                return Mathf.Clamp01(0.5f - sd);
            }, Vector4.zero);
        }

        public static Sprite Star()
        {
            UIAnimKitSkin sk = KitSettings.Skin;
            if (sk != null && sk.star != null) return sk.star;
            return GetOrCreate("Star.png", 256, (x, y, n) =>
            {
                Vector2[] poly = StarPolygon(n);
                int hits = 0;
                for (int sy = 0; sy < 4; sy++)
                    for (int sx = 0; sx < 4; sx++)
                        if (Inside(poly, x + (sx + 0.5f) / 4f, y + (sy + 0.5f) / 4f)) hits++;
                return hits / 16f;
            }, Vector4.zero);
        }

        static Vector2[] _starCache;
        static Vector2[] StarPolygon(int n)
        {
            if (_starCache != null) return _starCache;
            var pts = new Vector2[10];
            float c = n * 0.5f, outer = n * 0.47f, inner = outer * 0.40f;
            for (int i = 0; i < 10; i++)
            {
                float r = (i % 2 == 0) ? outer : inner;
                float a = (90f + i * 36f) * Mathf.Deg2Rad;
                pts[i] = new Vector2(c + Mathf.Cos(a) * r, c + Mathf.Sin(a) * r);
            }
            _starCache = pts;
            return pts;
        }

        static bool Inside(Vector2[] poly, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if (((poly[i].y > y) != (poly[j].y > y)) &&
                    (x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                    inside = !inside;
            }
            return inside;
        }

        static Sprite GetOrCreate(string file, int size, Func<int, int, int, float> alpha, Vector4 border)
        {
            string path = Folder + "/" + file;
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(KitFolder)) AssetDatabase.CreateFolder("Assets", "UIAnimKit");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(KitFolder, "Generated");

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha(x, y, size) * 255f));
            tex.SetPixels32(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 100f;
                imp.spriteBorder = border;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.filterMode = FilterMode.Bilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.maxTextureSize = 256;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
