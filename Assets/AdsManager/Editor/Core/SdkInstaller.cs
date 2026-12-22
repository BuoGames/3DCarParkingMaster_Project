using System;
using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// SDK'leri kurar: UPM ile ekler, .unitypackage indirip import eder veya indirme sayfasını açar.
    /// </summary>
    public static class SdkInstaller
    {
        /// <summary>
        /// Bir SDK'yi kurulum yöntemine göre kurar.
        /// onStatus: ilerleme mesajı (UI için). onDone: başarı/başarısızlık.
        /// </summary>
        public static void Install(SdkDefinition def, AdsManagerSettings settings,
            Action<string> onStatus, Action<bool> onDone)
        {
            if (def == null) { onDone?.Invoke(false); return; }

            switch (def.installMethod)
            {
                case InstallMethod.UnityPackageManager:
                    InstallUpm(def, onStatus, onDone);
                    break;
                case InstallMethod.DownloadUnityPackage:
                    InstallDownload(def, settings, onStatus, onDone);
                    break;
                case InstallMethod.OpenUrl:
                    OpenPage(def);
                    onStatus?.Invoke("Tarayıcıda açıldı");
                    onDone?.Invoke(true);
                    break;
            }
        }

        // --- UPM ile ekle ---
        private static void InstallUpm(SdkDefinition def, Action<string> onStatus, Action<bool> onDone)
        {
            AdsManagerLogger.Info($"{def.displayName}: Package Manager ile ekleniyor ({def.upmPackageId})...");
            onStatus?.Invoke("Ekleniyor...");

            AddRequest req;
            try { req = Client.Add(def.upmPackageId); }
            catch (Exception e)
            {
                AdsManagerLogger.Error($"{def.displayName}: {e.Message}");
                onDone?.Invoke(false);
                return;
            }

            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (!req.IsCompleted) return;
                EditorApplication.update -= tick;

                if (req.Status == StatusCode.Success)
                {
                    AdsManagerLogger.Success($"{def.displayName} kuruldu: {req.Result.packageId}");
                    onDone?.Invoke(true);
                }
                else
                {
                    AdsManagerLogger.Error($"{def.displayName} kurulamadı: {req.Error?.message}");
                    onDone?.Invoke(false);
                }
            };
            EditorApplication.update += tick;
        }

        // --- GitHub release'den .unitypackage indir ve import et ---
        private static void InstallDownload(SdkDefinition def, AdsManagerSettings settings,
            Action<string> onStatus, Action<bool> onDone)
        {
            AdsManagerLogger.Info($"{def.displayName}: en son sürüm bilgisi alınıyor...");
            onStatus?.Invoke("Sürüm alınıyor...");

            VersionChecker.GetLatest(def, (ok, ver, release) =>
            {
                if (!ok || release == null || release.assets == null)
                {
                    AdsManagerLogger.Error($"{def.displayName}: release bilgisi alınamadı. İndirme sayfası açılıyor.");
                    OpenPage(def);
                    onDone?.Invoke(false);
                    return;
                }

                // .unitypackage uzantılı asset'i bul
                GHAsset target = null;
                foreach (var a in release.assets)
                {
                    if (a != null && !string.IsNullOrEmpty(a.browser_download_url) &&
                        a.name != null && a.name.EndsWith(".unitypackage", StringComparison.OrdinalIgnoreCase))
                    {
                        target = a;
                        break;
                    }
                }

                if (target == null)
                {
                    AdsManagerLogger.Warning($"{def.displayName}: release'de .unitypackage bulunamadı. Sayfa açılıyor.");
                    OpenPage(def);
                    onDone?.Invoke(false);
                    return;
                }

                var dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "AdsManagerDownloads");
                Directory.CreateDirectory(dir);
                var savePath = Path.Combine(dir, def.id + ".unitypackage");

                AdsManagerLogger.Info($"{def.displayName} v{ver} indiriliyor...");
                onStatus?.Invoke("İndiriliyor %0");

                EditorWebRequest.DownloadFile(target.browser_download_url, savePath,
                    progress => onStatus?.Invoke($"İndiriliyor %{Mathf.RoundToInt(progress * 100)}"),
                    (dok, err) =>
                    {
                        if (!dok)
                        {
                            AdsManagerLogger.Error($"{def.displayName} indirilemedi: {err}");
                            onDone?.Invoke(false);
                            return;
                        }

                        AdsManagerLogger.Success($"{def.displayName} v{ver} indirildi. Import ediliyor...");
                        onStatus?.Invoke("Import ediliyor...");

                        // Sürümü kaydet
                        if (settings != null)
                        {
                            settings.SetInstalledVersion(def.id, ver);
                            AdsManagerSettingsProvider.Save(settings);
                        }

                        // Import (interaktif: kullanıcı içeriği görür)
                        AssetDatabase.ImportPackage(savePath, true);
                        onDone?.Invoke(true);
                    });
            });
        }

        public static void OpenPage(SdkDefinition def)
        {
            var url = !string.IsNullOrEmpty(def.downloadPageUrl) ? def.downloadPageUrl : def.docsUrl;
            if (!string.IsNullOrEmpty(url))
            {
                Application.OpenURL(url);
                AdsManagerLogger.Info($"{def.displayName}: sayfa açıldı -> {url}");
            }
        }

        /// <summary>
        /// Bir UPM paketini kaldırır (Ad Networks sekmesindeki Remove için).
        /// </summary>
        public static void RemoveUpm(string packageId, Action<bool> onDone)
        {
            if (string.IsNullOrEmpty(packageId)) { onDone?.Invoke(false); return; }
            RemoveRequest req;
            try { req = Client.Remove(packageId); }
            catch (Exception e) { AdsManagerLogger.Error(e.Message); onDone?.Invoke(false); return; }

            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (!req.IsCompleted) return;
                EditorApplication.update -= tick;
                bool ok = req.Status == StatusCode.Success;
                if (ok) AdsManagerLogger.Success($"Paket kaldırıldı: {packageId}");
                else AdsManagerLogger.Error($"Paket kaldırılamadı: {req.Error?.message}");
                onDone?.Invoke(ok);
            };
            EditorApplication.update += tick;
        }
    }
}
