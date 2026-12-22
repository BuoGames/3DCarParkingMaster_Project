using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// Bir SDK'nin projede kurulu olup olmadığını üç yöntemle tespit eder:
    /// 1) Packages/manifest.json içinde UPM paket id'si
    /// 2) Reflection ile belirli bir tipin varlığı
    /// 3) Proje içinde bilinen bir klasörün varlığı
    /// </summary>
    public static class SdkDetector
    {
        private static string _manifestCache;

        public static bool IsInstalled(SdkDefinition def)
        {
            if (def == null) return false;

            if (CheckUpm(def)) return true;
            if (CheckType(def)) return true;
            if (CheckFolder(def)) return true;
            return false;
        }

        /// <summary>Tüm registry için id -> kurulu sözlüğü döndürür.</summary>
        public static Dictionary<string, bool> ScanAll()
        {
            _manifestCache = null; // her taramada tazele
            var result = new Dictionary<string, bool>();
            foreach (var d in SdkRegistry.All)
                result[d.id] = IsInstalled(d);
            return result;
        }

        // --- 1) UPM manifest ---
        private static bool CheckUpm(SdkDefinition def)
        {
            if (def.upmDetectIds == null || def.upmDetectIds.Length == 0) return false;
            var manifest = ReadManifest();
            if (string.IsNullOrEmpty(manifest)) return false;

            foreach (var id in def.upmDetectIds)
                if (!string.IsNullOrEmpty(id) && manifest.Contains("\"" + id + "\""))
                    return true;
            return false;
        }

        private static string ReadManifest()
        {
            if (_manifestCache != null) return _manifestCache;
            try
            {
                var path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Packages", "manifest.json");
                _manifestCache = File.Exists(path) ? File.ReadAllText(path) : "";

                // packages-lock.json varsa onu da ekle (geçişli bağımlılıklar için)
                var lockPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Packages", "packages-lock.json");
                if (File.Exists(lockPath))
                    _manifestCache += File.ReadAllText(lockPath);
            }
            catch (Exception e)
            {
                _manifestCache = "";
                Debug.LogWarning("[Ads Manager] manifest.json okunamadı: " + e.Message);
            }
            return _manifestCache;
        }

        // --- 2) Reflection tip kontrolü ---
        private static bool CheckType(SdkDefinition def)
        {
            if (string.IsNullOrEmpty(def.typeFullName)) return false;
            try
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = asm.GetType(def.typeFullName, false);
                    if (t != null) return true;
                }
            }
            catch { /* bazı assembly'ler sorgulanamaz, yoksay */ }
            return false;
        }

        // --- 3) Klasör kontrolü ---
        private static bool CheckFolder(SdkDefinition def)
        {
            if (def.folderMarkers == null) return false;
            foreach (var marker in def.folderMarkers)
            {
                if (string.IsNullOrEmpty(marker)) continue;

                // Assets/<marker>
                if (AssetDatabase.IsValidFolder("Assets/" + marker)) return true;

                // Herhangi bir derinlikteki klasörü isimle ara
                var hits = AssetDatabase.FindAssets(marker + " t:DefaultAsset");
                foreach (var h in hits)
                {
                    var p = AssetDatabase.GUIDToAssetPath(h);
                    if (AssetDatabase.IsValidFolder(p) &&
                        string.Equals(Path.GetFileName(p), marker, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            return false;
        }
    }
}
