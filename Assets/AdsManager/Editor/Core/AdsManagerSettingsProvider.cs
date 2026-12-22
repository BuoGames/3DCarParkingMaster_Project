using System.IO;
using UnityEditor;
using UnityEngine;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// AdsManagerSettings asset'ini bulur, yoksa oluşturur.
    /// Asset: Assets/AdsManager/Resources/AdsManagerSettings.asset
    /// </summary>
    public static class AdsManagerSettingsProvider
    {
        public const string ResourcesFolder = "Assets/AdsManager/Resources";
        public const string AssetPath = ResourcesFolder + "/AdsManagerSettings.asset";

        private static AdsManagerSettings _cached;

        /// <summary>
        /// Ayar asset'ini döndürür; yoksa oluşturur.
        /// </summary>
        public static AdsManagerSettings GetOrCreate()
        {
            if (_cached != null) return _cached;

            _cached = AssetDatabase.LoadAssetAtPath<AdsManagerSettings>(AssetPath);
            if (_cached != null) return _cached;

            // Proje içinde başka bir yerde var mı?
            var guids = AssetDatabase.FindAssets("t:AdsManagerSettings");
            if (guids != null && guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                _cached = AssetDatabase.LoadAssetAtPath<AdsManagerSettings>(path);
                if (_cached != null) return _cached;
            }

            // Yoksa oluştur.
            EnsureFolder(ResourcesFolder);
            _cached = ScriptableObject.CreateInstance<AdsManagerSettings>();
            AssetDatabase.CreateAsset(_cached, AssetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Ads Manager] Ayar dosyası oluşturuldu: " + AssetPath);
            return _cached;
        }

        /// <summary>
        /// Değişiklikleri diske yazar.
        /// </summary>
        public static void Save(AdsManagerSettings settings)
        {
            if (settings == null) return;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;

            var parent = Path.GetDirectoryName(folder)?.Replace("\\", "/");
            var name = Path.GetFileName(folder);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent, name);
        }

        [MenuItem("Tools/Ads Manager/Select Settings Asset")]
        private static void SelectSettings()
        {
            var s = GetOrCreate();
            Selection.activeObject = s;
            EditorGUIUtility.PingObject(s);
        }
    }
}
