using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace AdsManagerTool.EditorTools
{
    // GitHub release JSON için minimal modeller (JsonUtility ile ayrıştırılır).
    [Serializable] public class GHAsset { public string name; public string browser_download_url; }
    [Serializable] public class GHRelease { public string tag_name; public string name; public GHAsset[] assets; }

    /// <summary>
    /// SDK sürümlerini kontrol eder: kurulu sürüm + en son sürüm + karşılaştırma.
    /// </summary>
    public static class VersionChecker
    {
        /// <summary>
        /// En son yayınlanan sürümü getirir. onDone(success, versionString, release(opsiyonel)).
        /// GitHub repo varsa GitHub'dan, yoksa UPM registry'den sorgular.
        /// </summary>
        public static void GetLatest(SdkDefinition def, Action<bool, string, GHRelease> onDone)
        {
            if (def == null) { onDone?.Invoke(false, null, null); return; }

            if (!string.IsNullOrEmpty(def.githubRepo))
            {
                var url = $"https://api.github.com/repos/{def.githubRepo}/releases/latest";
                EditorWebRequest.GetText(url, (ok, text) =>
                {
                    if (!ok) { onDone?.Invoke(false, null, null); return; }
                    try
                    {
                        var rel = JsonUtility.FromJson<GHRelease>(text);
                        var ver = Normalize(rel != null ? rel.tag_name : null);
                        onDone?.Invoke(!string.IsNullOrEmpty(ver), ver, rel);
                    }
                    catch { onDone?.Invoke(false, null, null); }
                });
                return;
            }

            if (def.installMethod == InstallMethod.UnityPackageManager && !string.IsNullOrEmpty(def.upmPackageId))
            {
                SearchUpmLatest(def.upmPackageId, (ok, ver) => onDone?.Invoke(ok, ver, null));
                return;
            }

            onDone?.Invoke(false, null, null);
        }

        // --- UPM registry'den en son sürüm ---
        private static void SearchUpmLatest(string packageId, Action<bool, string> onDone)
        {
            SearchRequest req;
            try { req = Client.Search(packageId); }
            catch { onDone?.Invoke(false, null); return; }

            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (!req.IsCompleted) return;
                EditorApplication.update -= tick;

                if (req.Status == StatusCode.Success && req.Result != null && req.Result.Length > 0)
                {
                    var info = req.Result[0];
                    var latest = info.versions != null ? info.versions.latest : null;
                    onDone?.Invoke(!string.IsNullOrEmpty(latest), Normalize(latest));
                }
                else
                {
                    onDone?.Invoke(false, null);
                }
            };
            EditorApplication.update += tick;
        }

        /// <summary>
        /// Kurulu sürümü döndürür.
        /// UPM paketleri için packages-lock.json'dan, diğerleri için ayarlardaki kayıttan.
        /// Bulunamazsa boş string.
        /// </summary>
        public static string GetInstalledVersion(SdkDefinition def, AdsManagerSettings settings)
        {
            if (def == null) return "";

            if (def.installMethod == InstallMethod.UnityPackageManager && !string.IsNullOrEmpty(def.upmPackageId))
            {
                var v = ReadUpmInstalledVersion(def.upmPackageId);
                if (!string.IsNullOrEmpty(v)) return v;

                // LevelPlay gibi alternatif id'ler
                if (def.upmDetectIds != null)
                    foreach (var id in def.upmDetectIds)
                    {
                        v = ReadUpmInstalledVersion(id);
                        if (!string.IsNullOrEmpty(v)) return v;
                    }
            }

            return settings != null ? settings.GetInstalledVersion(def.id) : "";
        }

        private static string ReadUpmInstalledVersion(string packageId)
        {
            try
            {
                var root = Directory.GetParent(Application.dataPath).FullName;
                var lockPath = Path.Combine(root, "Packages", "packages-lock.json");
                if (File.Exists(lockPath))
                {
                    var json = File.ReadAllText(lockPath);
                    // "com.unity.ads": { "version": "4.4.2", ...
                    var m = Regex.Match(json,
                        "\"" + Regex.Escape(packageId) + "\"\\s*:\\s*\\{[^}]*?\"version\"\\s*:\\s*\"([^\"]+)\"",
                        RegexOptions.Singleline);
                    if (m.Success) return Normalize(m.Groups[1].Value);
                }

                var manifestPath = Path.Combine(root, "Packages", "manifest.json");
                if (File.Exists(manifestPath))
                {
                    var json = File.ReadAllText(manifestPath);
                    var m = Regex.Match(json, "\"" + Regex.Escape(packageId) + "\"\\s*:\\s*\"([^\"]+)\"");
                    if (m.Success) return Normalize(m.Groups[1].Value);
                }
            }
            catch { /* yoksay */ }
            return "";
        }

        /// <summary>
        /// Baştaki 'v' ve boşlukları temizler.
        /// </summary>
        public static string Normalize(string v)
        {
            if (string.IsNullOrEmpty(v)) return "";
            v = v.Trim();
            if (v.StartsWith("v") || v.StartsWith("V")) v = v.Substring(1);
            return v;
        }

        /// <summary>
        /// Kurulu sürüm, en son sürümden eski mi?
        /// </summary>
        public static bool IsOutdated(string installed, string latest)
        {
            if (string.IsNullOrEmpty(installed) || string.IsNullOrEmpty(latest)) return false;
            return Compare(installed, latest) < 0;
        }

        /// <summary>
        /// Semver benzeri karşılaştırma. a&lt;b -> -1, eşit -> 0, a&gt;b -> 1.
        /// </summary>
        public static int Compare(string a, string b)
        {
            int[] pa = Parse(a);
            int[] pb = Parse(b);
            int len = Mathf.Max(pa.Length, pb.Length);
            for (int i = 0; i < len; i++)
            {
                int va = i < pa.Length ? pa[i] : 0;
                int vb = i < pb.Length ? pb[i] : 0;
                if (va != vb) return va < vb ? -1 : 1;
            }
            return 0;
        }

        private static int[] Parse(string v)
        {
            v = Normalize(v);
            // sadece rakam.rakam.rakam kısmını al (örn "13.2.0-beta" -> 13,2,0)
            var m = Regex.Match(v, @"\d+(\.\d+)*");
            if (!m.Success) return new[] { 0 };
            var parts = m.Value.Split('.');
            var result = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                int.TryParse(parts[i], out result[i]);
            return result;
        }
    }
}
