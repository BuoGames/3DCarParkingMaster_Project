using System;
using GoogleMobileAds;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace AracPark
{
    /// <summary>Initializes AdMob mediation and manages interstitial/rewarded inventory.</summary>
    public sealed class AdMobMediationManager : MonoBehaviour
    {
        public static AdMobMediationManager Instance { get; private set; }
        InterstitialAd _interstitial;
        RewardedAd _rewarded;
        Action _afterInterstitial;
        Action _pendingReward;
        readonly System.Collections.Generic.List<Action> _afterConsentActions = new();
        bool _initialized;
        bool _consentUpdateCompleted;
        bool _consentInProgress;
        bool _rewardedShowing;
        bool _interstitialLoadInProgress;
        bool _rewardedLoadInProgress;
        bool _initializeInProgress;

        public bool RewardedReady => _rewarded != null && _rewarded.CanShowAd();

        public static void EnsureInstance()
        {
            if (Instance != null) { Instance.RetryConsentIfNeeded(); return; }
            new GameObject(nameof(AdMobMediationManager)).AddComponent<AdMobMediationManager>();
        }

        /// <summary>Shows UMP privacy choices when required; otherwise invokes the supplied fallback.</summary>
        public static void ShowPrivacyOptionsOr(Action fallback)
        {
            EnsureInstance();
            Instance.RequestPrivacyOptionsOr(fallback);
        }

        void Awake()
        {
            // The scene currently hosts this component on GameTopHUD. Keep the
            // Canvas scene-owned and move only the ad service to a persistent root.
            if (Instance != null && Instance != this) { Destroy(this); return; }
            if (GetComponent<GameHud>() != null)
            {
                var host = new GameObject(nameof(AdMobMediationManager));
                host.AddComponent<AdMobMediationManager>();
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (_initialized) { LoadInterstitial(); LoadRewarded(); return; }
#if UNITY_EDITOR
            // In the Editor the UMP placeholder reports "cannot request ads",
            // which would block the editor placeholder test ads. Skip consent
            // here; the real UMP flow still runs on device.
            _consentUpdateCompleted = true;
            GameAnalytics.SetConsent(true, true, true);
            InitializeAds();
#else
            RequestConsent();
#endif
        }

        public void ShowInterstitial(Action completed)
        {
            if (_interstitial == null || !_interstitial.CanShowAd()) { completed?.Invoke(); return; }
            _afterInterstitial = completed;
            _interstitial.OnAdFullScreenContentClosed += OnInterstitialClosed;
            _interstitial.OnAdFullScreenContentFailed += OnInterstitialFailed;
            _interstitial.Show();
        }

        public bool ShowRewarded(Action reward, string placement)
        {
            if (_rewardedShowing || !RewardedReady) return false;
            _rewardedShowing = true;
            _pendingReward = reward;
            _rewarded.OnAdFullScreenContentClosed += OnRewardedClosed;
            _rewarded.OnAdFullScreenContentFailed += OnRewardedFailed;
            _rewarded.Show(_ =>
            {
                RunOnMainThread(() =>
                {
                    var grant = _pendingReward;
                    _pendingReward = null;
                    grant?.Invoke();
                    GameAnalytics.RewardedWatched(placement);
                });
            });
            return true;
        }

        void LoadInterstitial()
        {
            if (!_initialized || _interstitialLoadInProgress) return;
            string id = GetUnitId(AdsManagerTool.AdFormat.Interstitial);
            if (string.IsNullOrWhiteSpace(id)) { Debug.LogWarning("AdMob: configure an enabled Interstitial unit in Ads Manager."); return; }
            _interstitialLoadInProgress = true;
            InterstitialAd.Load(id, new AdRequest(), (ad, error) =>
            {
                RunOnMainThread(() =>
                {
                    _interstitialLoadInProgress = false;
                    if (error != null || ad == null)
                    {
                        Debug.LogWarning("AdMob interstitial load failed: " + error);
                        Invoke(nameof(LoadInterstitial), 5f);
                        return;
                    }
                    DestroyInterstitial();
                    _interstitial = ad;
                });
            });
        }

        void LoadRewarded()
        {
            if (!_initialized || _rewardedLoadInProgress) return;
            string id = GetUnitId(AdsManagerTool.AdFormat.Rewarded);
            if (string.IsNullOrWhiteSpace(id)) { Debug.LogWarning("AdMob: configure an enabled Rewarded unit in Ads Manager."); return; }
            _rewardedLoadInProgress = true;
            RewardedAd.Load(id, new AdRequest(), (ad, error) =>
            {
                RunOnMainThread(() =>
                {
                    _rewardedLoadInProgress = false;
                    if (error != null || ad == null)
                    {
                        Debug.LogWarning("AdMob rewarded load failed: " + error);
                        Invoke(nameof(LoadRewarded), 5f);
                        return;
                    }
                    DestroyRewarded();
                    _rewarded = ad;
                });
            });
        }

        string GetUnitId(AdsManagerTool.AdFormat format)
        {
            var settings = AdsManagerTool.AdsManagerSettings.Instance;
            if (settings == null || settings.adUnits == null) return null;
            var platform = Application.platform == RuntimePlatform.IPhonePlayer
                ? AdsManagerTool.AdPlatform.iOS : AdsManagerTool.AdPlatform.Android;
            foreach (var unit in settings.adUnits)
            {
                if (unit == null || !unit.enabled || unit.networkId != "admob" || unit.format != format || unit.platform != platform) continue;
                bool useTestUnit = settings.testMode || Application.isEditor;
                return useTestUnit ? unit.testAdUnitId : unit.adUnitId;
            }
            return null;
        }

        void OnInterstitialClosed() => RunOnMainThread(ContinueAfterInterstitial);
        void ContinueAfterInterstitial()
        {
            DestroyInterstitial();
            var next = _afterInterstitial;
            _afterInterstitial = null;
            next?.Invoke();
            LoadInterstitial();
        }
        void OnInterstitialFailed(AdError error) => RunOnMainThread(() =>
        {
            Debug.LogWarning("AdMob interstitial show failed: " + error);
            ContinueAfterInterstitial();
        });
        void OnRewardedClosed() => RunOnMainThread(CleanupRewarded);
        void CleanupRewarded()
        {
            DestroyRewarded();
            _pendingReward = null;
            _rewardedShowing = false;
            LoadRewarded();
        }
        void OnRewardedFailed(AdError error) => RunOnMainThread(() =>
        {
            Debug.LogWarning("AdMob rewarded show failed: " + error);
            CleanupRewarded();
        });
        static void RunOnMainThread(Action action) => GoogleMobileAds.Common.MobileAdsEventExecutor.ExecuteInUpdate(action);
        void DestroyInterstitial() { if (_interstitial != null) { _interstitial.Destroy(); _interstitial = null; } }
        void DestroyRewarded() { if (_rewarded != null) { _rewarded.Destroy(); _rewarded = null; } }

        void RequestConsent()
        {
            _consentInProgress = true;
            var requestParams = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };
            ConsentInformation.Update(requestParams, (FormError error) =>
            {
                RunOnMainThread(() =>
                {
                    if (error != null)
                    {
                        Debug.LogWarning("UMP consent update error: " + error);
                        CompleteConsentUpdate();
                        return;
                    }
                    ConsentForm.LoadAndShowConsentFormIfRequired((FormError formError) =>
                    {
                        RunOnMainThread(() =>
                        {
                            if (formError != null) Debug.LogWarning("UMP consent form error: " + formError);
                            CompleteConsentUpdate();
                        });
                    });
                });
            });

            // Önceki oturumdan geçerli izin varsa ağ cevabını bekleme.
            if (ConsentInformation.CanRequestAds()) InitializeAds();
        }

        void CompleteConsentUpdate()
        {
            _consentInProgress = false;
            _consentUpdateCompleted = true;
            ApplyAnalyticsConsent();
            // Google politikası: reklam YALNIZCA UMP onay verince istenir. GDPR dışında
            // (ör. Türkiye) CanRequestAds zaten true döner. Zorla başlatma EKLEME.
            if (ConsentInformation.CanRequestAds()) InitializeAds();
            else Debug.LogWarning("UMP: izin sonucu yok, reklamlar başlatılmadı. Durum: " + ConsentInformation.ConsentStatus);

            var pending = _afterConsentActions.ToArray();
            _afterConsentActions.Clear();
            foreach (var action in pending) RequestPrivacyOptionsOr(action);
        }

        // Analytics izni: GDPR bölgesi dışında serbest; içeride kullanıcının IAB TCF seçimine göre.
        static void ApplyAnalyticsConsent()
        {
            switch (ConsentInformation.ConsentStatus)
            {
                case ConsentStatus.NotRequired:
                    GameAnalytics.SetConsent(true, true, true);
                    break;
                case ConsentStatus.Obtained:
                    string purposes = ApplicationPreferences.GetString("IABTCF_PurposeConsents") ?? "";
                    bool Has(int n) => purposes.Length >= n && purposes[n - 1] == '1';
                    bool storage = Has(1);
                    GameAnalytics.SetConsent(storage, storage && Has(7), storage && Has(3) && Has(4));
                    break;
                // Unknown / Required: karar yok, önceki durum korunur (ilk kurulumda kapalı).
            }
        }

        void RequestPrivacyOptionsOr(Action fallback)
        {
            if (!_consentUpdateCompleted)
            {
                _afterConsentActions.Add(fallback);
                return;
            }

            if (ConsentInformation.PrivacyOptionsRequirementStatus != PrivacyOptionsRequirementStatus.Required)
            {
                fallback?.Invoke();
                return;
            }

            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null) Debug.LogWarning("UMP privacy options form error: " + error);
                RunOnMainThread(() =>
                {
                    ApplyAnalyticsConsent();
                    if (ConsentInformation.CanRequestAds()) InitializeAds();
                });
            });
        }

        void InitializeAds()
        {
            if (_initialized || _initializeInProgress) return;
            _initializeInProgress = true;
            MobileAds.Initialize(_ =>
            {
                RunOnMainThread(() =>
                {
                    _initializeInProgress = false;
                    _initialized = true;
                    LoadInterstitial();
                    LoadRewarded();
                });
            });
        }

        // İlk açılışta internet yoksa izin alınamaz; ana menüye her dönüşte yeniden denenir.
        void RetryConsentIfNeeded()
        {
#if !UNITY_EDITOR
            if (!_consentInProgress && !ConsentInformation.CanRequestAds()) RequestConsent();
#endif
        }

        void OnDestroy()
        {
            CancelInvoke();
            _afterConsentActions.Clear();
#if !UNITY_EDITOR
            // Editor'deki sahte reklam, kapanışta Destroy edilince yeni bir "AdBehaviour"
            // objesi yaratıp konsola hata düşürüyor; Play bitince zaten temizlenir.
            DestroyInterstitial();
            DestroyRewarded();
#endif
            if (Instance == this) Instance = null;
        }
    }
}
