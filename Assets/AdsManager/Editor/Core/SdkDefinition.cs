using UnityEngine;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// Bir SDK'nin nasıl kurulacağı.
    /// </summary>
    public enum InstallMethod
    {
        /// <summary>Unity Package Manager ile (Client.Add). Örn: Unity Ads, LevelPlay.</summary>
        UnityPackageManager,
        /// <summary>GitHub release'inden .unitypackage indir ve import et. Örn: AdMob, AppLovin MAX.</summary>
        DownloadUnityPackage,
        /// <summary>İndirme/doküman sayfasını tarayıcıda aç (manuel kurulum). Örn: Mintegral, Chartboost, Pangle.</summary>
        OpenUrl
    }

    /// <summary>
    /// Tek bir reklam ağı SDK'sinin tüm meta verisi.
    /// Yeni bir ağ eklemek için SdkRegistry'ye bir SdkDefinition eklemen yeterli.
    /// </summary>
    public class SdkDefinition
    {
        // Kimlik
        public string id;                 // benzersiz anahtar, örn "admob"
        public string displayName;        // "Google AdMob"
        public string packageLabel;       // alt başlık, örn "com.google.android.gms:play-services-ads"

        // İkon (referanstaki renkli kutucuk)
        public string iconChar = "?";     // kutucuğun içindeki harf
        public Color iconColor = new Color(0.4f, 0.4f, 0.4f);

        // Kurulum
        public InstallMethod installMethod = InstallMethod.OpenUrl;
        public string upmPackageId;       // UnityPackageManager için (com.unity.ads)
        public string githubRepo;         // "owner/repo" -> versiyon + .unitypackage indirme
        public string downloadPageUrl;    // OpenUrl için
        public string docsUrl;            // dokümantasyon linki

        // Tespit (biri bile tutarsa "kurulu" sayılır)
        public string typeFullName;       // reflection ile aranacak tip, örn "GoogleMobileAds.Api.MobileAds"
        public string[] folderMarkers;    // proje içinde aranacak klasör adları, örn { "GoogleMobileAds" }
        public string[] upmDetectIds;     // manifest.json'da aranacak paket id'leri

        // Özellikler
        public bool isMediationManager;   // AdMob/AppLovin/ironSource gibi mediation yöneticisi olabilir mi
        public bool isAdapter;            // bir mediation adapter'ı mı (Mintegral/Chartboost/Pangle)

        /// <summary>Otomatik kurulabilir mi (buton "Import" mu yoksa "Open Page" mi).</summary>
        public bool CanAutoInstall =>
            installMethod == InstallMethod.UnityPackageManager ||
            installMethod == InstallMethod.DownloadUnityPackage;
    }
}
