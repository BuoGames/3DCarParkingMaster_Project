using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UIAnimKit.EditorTools
{
    public sealed class PresetInfo
    {
        public Type Type;
        public string Name;
        public string Category;
        public string Description;
        public PreviewShape Shape;
        public string UserJson;   // kullanıcı preset'iyse kaydedilmiş değerler
        public string UserPath;   // kullanıcı preset'inin dosya yolu

        public bool IsUser { get { return !string.IsNullOrEmpty(UserPath); } }
    }

    [Serializable]
    public class UserPresetFile
    {
        public string name;
        public string type;
        public string shape;
        public string data;
    }

    /// <summary>
    /// UIAnimBase'den türeyen tüm preset'leri otomatik bulur + kullanıcının kaydettiği "My Presets".
    /// Yeni preset eklemek için sınıf yazmak yeterli, listeye elle eklemek gerekmez.
    /// </summary>
    public static class PresetCatalog
    {
        public const string UserCategory = "My Presets";
        const string UserFolder = "Assets/UIAnimKit/MyPresets";
        static readonly string[] CategoryOrder = { "Win/Fail", "Event", "Popup", "Button", "Text", "Reward",
            "Slide", "Zoom", "Fade", "Bounce", "Elastic", "Rotate", "Impact", "Loop", "Basic", UserCategory };
        const string FavKey = "UIAnimKit.Favorites";

        static List<PresetInfo> _all;

        public static IReadOnlyList<PresetInfo> All
        {
            get { if (_all == null) Build(); return _all; }
        }

        public static void Refresh() { _all = null; }

        public static List<string> Categories()
        {
            return All.Select(p => p.Category).Distinct()
                      .OrderBy(c => OrderOf(c)).ThenBy(c => c).ToList();
        }

        static int OrderOf(string c)
        {
            int i = Array.IndexOf(CategoryOrder, c);
            return i < 0 ? 99 : i;
        }

        static void Build()
        {
            var list = new List<PresetInfo>();
            var types = new List<Type>();
            foreach (Type type in TypeCache.GetTypesDerivedFrom<UIAnimBase>())
            {
                if (type.IsAbstract || type.IsGenericType) continue;
                types.Add(type);
                var attr = (AnimPresetAttribute)Attribute.GetCustomAttribute(type, typeof(AnimPresetAttribute), false);
                list.Add(new PresetInfo
                {
                    Type = type,
                    Name = attr != null ? attr.DisplayName : ObjectNames.NicifyVariableName(type.Name),
                    Category = attr != null ? attr.Category : "Other",
                    Description = attr != null ? attr.Description : "",
                    Shape = attr != null ? attr.Shape : PreviewShape.Panel
                });
            }
            list = list.OrderBy(p => OrderOf(p.Category)).ThenBy(p => p.Category).ThenBy(p => p.Name).ToList();
            list.AddRange(LoadUserPresets(types));
            _all = list;
        }

        // ---------------------------------------------------------------- My Presets
        static List<PresetInfo> LoadUserPresets(List<Type> types)
        {
            var result = new List<PresetInfo>();
            if (!AssetDatabase.IsValidFolder(UserFolder)) return result;

            foreach (string guid in AssetDatabase.FindAssets("t:TextAsset", new[] { UserFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                if (ta == null) continue;

                UserPresetFile f;
                try { f = JsonUtility.FromJson<UserPresetFile>(ta.text); }
                catch (Exception) { continue; }
                if (f == null || string.IsNullOrEmpty(f.type)) continue;

                Type t = types.FirstOrDefault(x => x.FullName == f.type);
                if (t == null) continue;

                PreviewShape shape;
                if (!Enum.TryParse(f.shape, out shape)) shape = PreviewShape.Panel;

                result.Add(new PresetInfo
                {
                    Type = t,
                    Name = string.IsNullOrEmpty(f.name) ? Path.GetFileNameWithoutExtension(path) : f.name,
                    Category = UserCategory,
                    Description = "Kaydettiğin preset (" + ObjectNames.NicifyVariableName(t.Name) + " tabanlı).",
                    Shape = shape,
                    UserJson = f.data,
                    UserPath = path
                });
            }
            return result.OrderBy(p => p.Name).ToList();
        }

        public static PresetInfo SaveUserPreset(string name, UIAnimBase inst, PreviewShape shape)
        {
            if (!AssetDatabase.IsValidFolder("Assets/UIAnimKit")) AssetDatabase.CreateFolder("Assets", "UIAnimKit");
            if (!AssetDatabase.IsValidFolder(UserFolder)) AssetDatabase.CreateFolder("Assets/UIAnimKit", "MyPresets");

            var file = new UserPresetFile
            {
                name = name,
                type = inst.GetType().FullName,
                shape = shape.ToString(),
                data = JsonUtility.ToJson(inst)
            };

            char[] bad = Path.GetInvalidFileNameChars();
            string safe = new string(name.Select(ch => bad.Contains(ch) ? '_' : ch).ToArray());
            string path = AssetDatabase.GenerateUniqueAssetPath(UserFolder + "/" + safe + ".json");
            File.WriteAllText(path, JsonUtility.ToJson(file, true));
            AssetDatabase.ImportAsset(path);

            Refresh();
            return All.FirstOrDefault(p => p.UserPath == path);
        }

        public static void DeleteUserPreset(PresetInfo p)
        {
            if (p == null || !p.IsUser) return;
            AssetDatabase.DeleteAsset(p.UserPath);
            Refresh();
        }

        // ---------------------------------------------------------------- Favoriler
        static HashSet<string> LoadFavs()
        {
            string raw = EditorPrefs.GetString(FavKey, "");
            return new HashSet<string>(raw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
        }

        static string FavId(PresetInfo p) { return p.IsUser ? "user:" + p.UserPath : p.Type.FullName; }

        public static bool IsFavorite(PresetInfo p) { return LoadFavs().Contains(FavId(p)); }

        public static void ToggleFavorite(PresetInfo p)
        {
            var favs = LoadFavs();
            string id = FavId(p);
            if (!favs.Remove(id)) favs.Add(id);
            EditorPrefs.SetString(FavKey, string.Join(";", favs.ToArray()));
        }
    }
}
