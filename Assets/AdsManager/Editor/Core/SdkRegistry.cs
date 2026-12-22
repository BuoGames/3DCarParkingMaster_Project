using System.Collections.Generic;
using UnityEngine;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// Desteklenen tüm reklam ağı SDK'lerinin kayıt listesi.
    /// Yeni bir ağ eklemek için buraya bir SdkDefinition ekle.
    ///
    /// NOT: GitHub repo adresleri ve indirme sayfaları zamanla değişebilir.
    /// Bir link eskiyse sadece ilgili alanı güncelle; başka bir yeri değiştirmene gerek yok.
    /// </summary>
    public static class SdkRegistry
    {
        private static List<SdkDefinition> _all;

        public static IReadOnlyList<SdkDefinition> All => _all ?? (_all = Build());

        public static SdkDefinition Get(string id)
        {
            foreach (var d in All)
                if (d.id == id) return d;
            return null;
        }

        private static List<SdkDefinition> Build()
        {
            return new List<SdkDefinition>
            {
                // --- Google AdMob ---
                new SdkDefinition
                {
                    id = "admob",
                    displayName = "Google AdMob",
                    packageLabel = "com.google.android.gms:play-services-ads",
                    iconChar = "A",
                    iconColor = new Color(0.98f, 0.70f, 0.09f), // amber
                    installMethod = InstallMethod.DownloadUnityPackage,
                    githubRepo = "googleads/googleads-mobile-unity",
                    docsUrl = "https://developers.google.com/admob/unity/quick-start",
                    typeFullName = "GoogleMobileAds.Api.MobileAds",
                    folderMarkers = new[] { "GoogleMobileAds" },
                    isMediationManager = true
                },

                // --- Unity Ads (Unity Advertisement) ---
                new SdkDefinition
                {
                    id = "unityads",
                    displayName = "Unity Ads",
                    packageLabel = "com.unity.ads",
                    iconChar = "U",
                    iconColor = new Color(0.90f, 0.90f, 0.95f), // beyaz-gri
                    installMethod = InstallMethod.UnityPackageManager,
                    upmPackageId = "com.unity.ads",
                    upmDetectIds = new[] { "com.unity.ads", "com.unity.services.levelplay" },
                    docsUrl = "https://docs.unity.com/ads/",
                    typeFullName = "UnityEngine.Advertisements.Advertisement"
                },

                // --- AppLovin MAX ---
                new SdkDefinition
                {
                    id = "applovin",
                    displayName = "AppLovin MAX",
                    packageLabel = "com.applovin.mediation",
                    iconChar = "A",
                    iconColor = new Color(0.20f, 0.55f, 0.95f), // mavi
                    installMethod = InstallMethod.DownloadUnityPackage,
                    githubRepo = "AppLovin/AppLovin-MAX-Unity-Plugin",
                    docsUrl = "https://developers.applovin.com/en/unity/overview/integration/",
                    typeFullName = "MaxSdk",
                    folderMarkers = new[] { "MaxSdk" },
                    isMediationManager = true
                },

                // --- ironSource (LevelPlay) ---
                new SdkDefinition
                {
                    id = "ironsource",
                    displayName = "ironSource (LevelPlay)",
                    packageLabel = "com.ironsource.sdk",
                    iconChar = "iS",
                    iconColor = new Color(0.12f, 0.40f, 0.92f), // koyu mavi
                    installMethod = InstallMethod.UnityPackageManager,
                    upmPackageId = "com.unity.services.levelplay",
                    upmDetectIds = new[] { "com.unity.services.levelplay" },
                    docsUrl = "https://developers.is.com/ironsource-mobile/unity/unity-plugin/",
                    typeFullName = "IronSource",
                    folderMarkers = new[] { "IronSource", "LevelPlay" },
                    isMediationManager = true
                },

                // --- Mintegral ---
                new SdkDefinition
                {
                    id = "mintegral",
                    displayName = "Mintegral",
                    packageLabel = "com.mintegral.sdk",
                    iconChar = "M",
                    iconColor = new Color(0.40f, 0.78f, 0.27f), // yeşil
                    installMethod = InstallMethod.OpenUrl,
                    downloadPageUrl = "https://dev.mintegral.com/doc/index.html?file=sdk-m_sdk-unity&lang=en",
                    docsUrl = "https://dev.mintegral.com/doc/index.html?file=sdk-m_sdk-unity&lang=en",
                    folderMarkers = new[] { "Mintegral", "MTGSDK" },
                    isAdapter = true
                },

                // --- Chartboost ---
                new SdkDefinition
                {
                    id = "chartboost",
                    displayName = "Chartboost",
                    packageLabel = "com.chartboost.sdk",
                    iconChar = "C",
                    iconColor = new Color(0.30f, 0.80f, 0.55f), // turkuaz-yeşil
                    installMethod = InstallMethod.OpenUrl,
                    downloadPageUrl = "https://docs.chartboost.com/en/monetization/integrate/unity/",
                    docsUrl = "https://docs.chartboost.com/en/monetization/integrate/unity/",
                    folderMarkers = new[] { "Chartboost" },
                    isAdapter = true
                },

                // --- Pangle (TikTok Ads) ---
                new SdkDefinition
                {
                    id = "pangle",
                    displayName = "Pangle (TikTok Ads)",
                    packageLabel = "com.bytedance.sdk.openadsdk",
                    iconChar = "P",
                    iconColor = new Color(0.90f, 0.18f, 0.18f), // kırmızı
                    installMethod = InstallMethod.OpenUrl,
                    downloadPageUrl = "https://www.pangleglobal.com/integration/unity-initialize-the-pangle-sdk",
                    docsUrl = "https://www.pangleglobal.com/integration/unity-initialize-the-pangle-sdk",
                    folderMarkers = new[] { "Pangle", "ByteDance" },
                    isAdapter = true
                },
            };
        }
    }
}
