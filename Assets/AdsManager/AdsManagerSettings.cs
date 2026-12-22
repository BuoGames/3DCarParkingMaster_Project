using System;
using System.Collections.Generic;
using UnityEngine;

namespace AdsManagerTool
{
    /// <summary>
    /// Reklam platformu (hedef build platformu).
    /// </summary>
    public enum AdPlatform
    {
        Android,
        iOS
    }

    /// <summary>
    /// Build tipi. Development'ta test reklamları, Production'da gerçek reklamlar kullanılır.
    /// </summary>
    public enum BuildType
    {
        Development,
        Production
    }

    /// <summary>
    /// Reklam formatı.
    /// </summary>
    public enum AdFormat
    {
        AppOpen,
        Banner,
        Interstitial,
        Rewarded,
        RewardedInterstitial,
        Native,
        MREC
    }

    /// <summary>
    /// Tek bir reklam biriminin (ad unit) tanımı.
    /// Ad Units sekmesinde yönetilir.
    /// </summary>
    [Serializable]
    public class AdUnit
    {
        public string label = "New Ad Unit";
        public string networkId = "admob";   // SdkRegistry içindeki SDK id'si
        public AdFormat format = AdFormat.Interstitial;
        public AdPlatform platform = AdPlatform.Android;
        public string adUnitId = "";
        public string testAdUnitId = "";
        public bool enabled = true;
    }

    /// <summary>
    /// Import sırasında kaydedilen SDK sürüm bilgisi.
    /// .unitypackage ile gelen SDK'lerin kurulu sürümünü hatırlamak için kullanılır.
    /// </summary>
    [Serializable]
    public class SdkVersionRecord
    {
        public string sdkId;
        public string installedVersion;
    }

    /// <summary>
    /// Ads Manager'ın tüm ayarlarını tutan merkezi ScriptableObject.
    /// Assets/AdsManager/Resources/AdsManagerSettings.asset olarak saklanır,
    /// böylece oyun kodu da Resources.Load ile ID'lere erişebilir.
    /// </summary>
    [CreateAssetMenu(fileName = "AdsManagerSettings", menuName = "Ads Manager/Settings", order = 0)]
    public class AdsManagerSettings : ScriptableObject
    {
        // --- Global ---
        [Tooltip("Açıkken tüm ağlar test reklamı gösterir.")]
        public bool testMode = true;
        public BuildType buildType = BuildType.Development;
        public bool targetAndroid = true;
        public bool targetIOS = true;
        [Tooltip("Pencere açıldığında SDK güncellemelerini otomatik kontrol et.")]
        public bool autoCheckUpdates = true;

        // --- Dashboard hızlı Ad ID'leri (aktif platform için) ---
        public string admobAppId = "";
        public string bannerId = "";
        public string interstitialId = "";
        public string rewardedId = "";

        // --- Test cihazları ---
        public List<string> testDeviceIds = new List<string>();

        // --- Gizlilik / İzinler ---
        [Tooltip("Avrupa kullanıcıları için GDPR/UMP onayı iste.")]
        public bool requestConsentGDPR = true;
        [Tooltip("iOS 14+ için App Tracking Transparency izni iste.")]
        public bool requestATTiOS = true;

        // --- Detaylı reklam birimleri ---
        public List<AdUnit> adUnits = new List<AdUnit>();

        // --- Mediation ---
        [Tooltip("Mediation yöneticisi olarak kullanılacak ağın id'si (admob / applovin / ironsource).")]
        public string mediationManagerId = "admob";
        public bool mediationEnabled = false;

        // --- Import sırasında kaydedilen sürümler ---
        public List<SdkVersionRecord> versionRecords = new List<SdkVersionRecord>();

        /// <summary>
        /// Oyun kodundan erişim: AdsManagerSettings.Instance
        /// </summary>
        public static AdsManagerSettings Instance => Resources.Load<AdsManagerSettings>("AdsManagerSettings");

        /// <summary>
        /// Bir SDK için kayıtlı kurulu sürümü döndürür (yoksa boş string).
        /// </summary>
        public string GetInstalledVersion(string sdkId)
        {
            if (string.IsNullOrEmpty(sdkId)) return "";
            foreach (var r in versionRecords)
                if (r != null && r.sdkId == sdkId)
                    return r.installedVersion ?? "";
            return "";
        }

        /// <summary>
        /// Bir SDK için kurulu sürümü kaydeder/günceller.
        /// </summary>
        public void SetInstalledVersion(string sdkId, string version)
        {
            if (string.IsNullOrEmpty(sdkId)) return;
            foreach (var r in versionRecords)
            {
                if (r != null && r.sdkId == sdkId)
                {
                    r.installedVersion = version;
                    return;
                }
            }
            versionRecords.Add(new SdkVersionRecord { sdkId = sdkId, installedVersion = version });
        }
    }
}
