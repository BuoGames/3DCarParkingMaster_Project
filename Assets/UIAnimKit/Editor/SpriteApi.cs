using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace UIAnimKit.EditorTools
{
    /// <summary>
    /// Sprite sheet verisini okuma/yazma. Derleme zamanı bağımlılığı olmadan, reflection ile iki yol dener:
    ///  1) Provider: 2D Sprite paketinin ISpriteEditorDataProvider API'si (önerilen, referansları korur)
    ///  2) Legacy: TextureImporter.spritesheet (eski ama çoğu sürümde hâlâ çalışır)
    /// </summary>
    static class SpriteApi
    {
        public enum ApiMode { None, Provider, Legacy }

        public sealed class RectData
        {
            public string Name;
            public Rect Rect;
            public Vector2 Pivot = new Vector2(0.5f, 0.5f);
            public SpriteAlignment Alignment = SpriteAlignment.Center;
            public Vector4 Border;
            public GUID Id;
        }

        public const string PackageId = "com.unity.2d.sprite";
        public const string MissingMessage =
            "Sprite verisine erişilemedi (2D Sprite paketi yok ya da API bulunamadı). \"2D Sprite Paketini Kur\" butonunu dene; sonra \"Tanı\"ya bas ve çıktıyı bana gönder.";

        static bool _resolved;
        static Type _factories, _provider, _rect, _nameProvider, _pair, _legacyMeta;
        static PropertyInfo _legacySheet;

        public static ApiMode Mode
        {
            get
            {
                Resolve();
                if (_factories != null && _provider != null && _rect != null) return ApiMode.Provider;
                if (_legacySheet != null && _legacyMeta != null) return ApiMode.Legacy;
                return ApiMode.None;
            }
        }

        public static bool Available { get { return Mode != ApiMode.None; } }

        /// <summary>Paket kurulduktan sonra tipleri yeniden aramak için.</summary>
        public static void Reset() { _resolved = false; }

        // ---------------------------------------------------------------- Tip arama
        static Type Find(string fullName, string simpleName)
        {
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = null;
                try { t = asm.GetType(fullName, false); } catch (Exception) { }
                if (t != null) return t;
            }

            // Namespace farklıysa: adı "Sprite/2D/U2D" içeren assembly'lerde basit ada göre ara
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                string n = asm.GetName().Name;
                if (n.IndexOf("Sprite", StringComparison.OrdinalIgnoreCase) < 0 &&
                    n.IndexOf("U2D", StringComparison.OrdinalIgnoreCase) < 0 &&
                    n.IndexOf("2D", StringComparison.OrdinalIgnoreCase) < 0) continue;
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types.Where(x => x != null).ToArray(); }
                catch (Exception) { continue; }
                foreach (Type t in types) if (t.Name == simpleName) return t;
            }
            return null;
        }

        static void Resolve()
        {
            if (_resolved) return;
            _resolved = true;
            _factories = Find("UnityEditor.U2D.Sprites.SpriteDataProviderFactories", "SpriteDataProviderFactories");
            _provider = Find("UnityEditor.U2D.Sprites.ISpriteEditorDataProvider", "ISpriteEditorDataProvider");
            _rect = Find("UnityEditor.U2D.Sprites.SpriteRect", "SpriteRect");
            _nameProvider = Find("UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider", "ISpriteNameFileIdDataProvider");
            _pair = Find("UnityEditor.U2D.Sprites.SpriteNameFileIdPair", "SpriteNameFileIdPair");
            _legacySheet = typeof(TextureImporter).GetProperty("spritesheet", BindingFlags.Public | BindingFlags.Instance);
            _legacyMeta = Find("UnityEditor.SpriteMetaData", "SpriteMetaData");
        }

        /// <summary>Hangi API parçalarının bulunduğunu gösteren tanı raporu.</summary>
        public static string Describe()
        {
            Reset();
            Resolve();
            var sb = new StringBuilder();
            sb.AppendLine("Seçilen yol: " + Mode);
            sb.AppendLine("SpriteDataProviderFactories: " + Where(_factories));
            sb.AppendLine("ISpriteEditorDataProvider: " + Where(_provider));
            sb.AppendLine("SpriteRect: " + Where(_rect));
            sb.AppendLine("ISpriteNameFileIdDataProvider: " + Where(_nameProvider));
            sb.AppendLine("TextureImporter.spritesheet (eski API): " + (_legacySheet != null ? "VAR" : "YOK"));
            sb.AppendLine("SpriteMetaData: " + Where(_legacyMeta));
            string[] names = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetName().Name)
                .Where(n => n.IndexOf("Sprite", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("U2D", StringComparison.OrdinalIgnoreCase) >= 0)
                .ToArray();
            sb.AppendLine("Sprite/U2D içeren assembly'ler: " + (names.Length == 0 ? "yok" : string.Join(", ", names)));
            sb.AppendLine("Unity: " + Application.unityVersion);
            return sb.ToString();
        }

        static string Where(Type t) { return t == null ? "YOK" : t.FullName + "  [" + t.Assembly.GetName().Name + "]"; }

        /// <summary>2D Sprite paketini Package Manager ile kurar.</summary>
        public static void InstallPackage()
        {
            UnityEditor.PackageManager.Client.Add(PackageId);
        }

        // ---------------------------------------------------------------- Üye erişimi
        static MethodInfo Method(Type t, string name)
        {
            const BindingFlags f = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
            return t.GetMethods(f).First(m => m.Name == name);
        }

        static object Get(object o, string name)
        {
            Type t = o.GetType();
            PropertyInfo p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (p != null) return p.GetValue(o, null);
            FieldInfo f = t.GetField(name, BindingFlags.Public | BindingFlags.Instance);
            return f != null ? f.GetValue(o) : null;
        }

        static void Set(object o, string name, object value)
        {
            Type t = o.GetType();
            PropertyInfo p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (p != null && p.CanWrite) { p.SetValue(o, Convert(value, p.PropertyType), null); return; }
            FieldInfo f = t.GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (f != null) f.SetValue(o, Convert(value, f.FieldType));
        }

        static object Convert(object value, Type target)
        {
            if (value == null) return null;
            if (target.IsEnum && !(value.GetType() == target)) return Enum.ToObject(target, System.Convert.ToInt32(value));
            if (target == typeof(int) && value.GetType().IsEnum) return System.Convert.ToInt32(value);
            return value;
        }

        // ---------------------------------------------------------------- Okuma / yazma (iki yol)
        /// <summary>Importer'ın (Multiple/Single) sprite rect'lerini okur. ctx, Write'a verilir.</summary>
        public static List<RectData> Read(TextureImporter imp, out object ctx)
        {
            ctx = null;
            var res = new List<RectData>();

            if (Mode == ApiMode.Provider)
            {
                object factories = Activator.CreateInstance(_factories);
                Method(_factories, "Init").Invoke(factories, null);
                object dp = Method(_factories, "GetSpriteEditorDataProviderFromObject").Invoke(factories, new object[] { imp });
                Method(_provider, "InitSpriteEditorDataProvider").Invoke(dp, null);
                ctx = dp;

                var arr = Method(_provider, "GetSpriteRects").Invoke(dp, null) as IEnumerable;
                if (arr != null)
                    foreach (object r in arr)
                        res.Add(new RectData
                        {
                            Name = (string)Get(r, "name"),
                            Rect = (Rect)Get(r, "rect"),
                            Pivot = (Vector2)Get(r, "pivot"),
                            Alignment = (SpriteAlignment)System.Convert.ToInt32(Get(r, "alignment")),
                            Border = (Vector4)Get(r, "border"),
                            Id = (GUID)Get(r, "spriteID")
                        });
                return res;
            }

            if (Mode == ApiMode.Legacy)
            {
                var arr = _legacySheet.GetValue(imp, null) as IEnumerable;
                if (arr != null)
                    foreach (object m in arr)
                        res.Add(new RectData
                        {
                            Name = (string)Get(m, "name"),
                            Rect = (Rect)Get(m, "rect"),
                            Pivot = (Vector2)Get(m, "pivot"),
                            Alignment = (SpriteAlignment)System.Convert.ToInt32(Get(m, "alignment")),
                            Border = (Vector4)Get(m, "border"),
                            Id = GUID.Generate()
                        });
            }
            return res;
        }

        /// <summary>Rect listesini importer'a yazar. Çağıran sonra SaveAndReimport yapar.</summary>
        public static void Write(TextureImporter imp, object ctx, List<RectData> list, bool namePairs)
        {
            if (Mode == ApiMode.Provider)
            {
                Array arr = Array.CreateInstance(_rect, list.Count);
                for (int i = 0; i < list.Count; i++)
                {
                    RectData d = list[i];
                    object sr = Activator.CreateInstance(_rect);
                    Set(sr, "name", d.Name);
                    Set(sr, "rect", d.Rect);
                    Set(sr, "alignment", d.Alignment);
                    Set(sr, "pivot", d.Pivot);
                    Set(sr, "border", d.Border);
                    Set(sr, "spriteID", d.Id);
                    arr.SetValue(sr, i);
                }
                Method(_provider, "SetSpriteRects").Invoke(ctx, new object[] { arr });

                if (namePairs && _nameProvider != null && _pair != null)
                {
                    object np = Method(_provider, "GetDataProvider").MakeGenericMethod(_nameProvider).Invoke(ctx, null);
                    if (np != null)
                    {
                        Type listType = typeof(List<>).MakeGenericType(_pair);
                        object pairs = Activator.CreateInstance(listType);
                        MethodInfo add = listType.GetMethod("Add");
                        foreach (RectData d in list)
                            add.Invoke(pairs, new object[] { Activator.CreateInstance(_pair, d.Name, d.Id) });
                        Method(_nameProvider, "SetNameFileIdPairs").Invoke(np, new object[] { pairs });
                    }
                }
                Method(_provider, "Apply").Invoke(ctx, null);
                return;
            }

            if (Mode == ApiMode.Legacy)
            {
                Array arr = Array.CreateInstance(_legacyMeta, list.Count);
                for (int i = 0; i < list.Count; i++)
                {
                    RectData d = list[i];
                    object m = Activator.CreateInstance(_legacyMeta);
                    Set(m, "name", d.Name);
                    Set(m, "rect", d.Rect);
                    Set(m, "alignment", d.Alignment);
                    Set(m, "pivot", d.Pivot);
                    Set(m, "border", d.Border);
                    arr.SetValue(m, i);
                }
                _legacySheet.SetValue(imp, arr, null);
            }
        }
    }
}
