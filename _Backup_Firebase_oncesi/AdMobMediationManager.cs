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
        bool _rewardedShowing;
        bool _interstitialLoadInProgress;
        bool _rewardedLoadInProgress;
        bool _initializeInProgress;

        public bool RewardedReady => _rewarded != null && _rewarded.CanShowAd();

        public static void EnsureInstance()
        {
            if (Instance != null) return;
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
            InitializeAds();
#else
            RequestConsent();
            // Safety net: if the consent flow hangs (no internet, timeout, ...)
            // force-initialize ads after 5 seconds so users always see ads.
            Invoke(nameof(ForceInitIfStuck), 5f);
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

        public bool ShowRewarded(Action reward)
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
        }

        void CompleteConsentUpdate()
        {
            _consentUpdateCompleted = true;
            // Always initialize ads — non-EEA regions (e.g. Turkey) don't
            // require consent, and even in EEA a consent failure shouldn't
            // block the entire ad pipeline.
            InitializeAds();
            if (!ConsentInformation.CanRequestAds())
                Debug.Log("UMP: consent not granted, but ads initialized anyway (non-EEA fallback).");

            var pending = _afterConsentActions.ToArray();
            _afterConsentActions.Clear();
            foreach (var action in pending) RequestPrivacyOptionsOr(action);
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
                if (ConsentInformation.CanRequestAds()) InitializeAds();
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

        void ForceInitIfStuck()
        {
            if (_initialized) return;
            Debug.LogWarning("AdMob: consent flow timed out — force-initializing ads.");
            InitializeAds();
        }

        void OnDestroy()
        {
            CancelInvoke();
            _afterConsentActions.Clear();
            DestroyInterstitial();
            DestroyRewarded();
            if (Instance == this) Instance = null;
        }
    }
}
