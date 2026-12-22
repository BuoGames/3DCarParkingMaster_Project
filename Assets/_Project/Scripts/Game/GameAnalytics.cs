using System;
using System.Collections.Generic;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Firebase Analytics'in tek giriş noktası. SDK projede yoksa çağrılar hiçbir şey yapmaz
    /// (FIREBASE_ANALYTICS define'ını FirebaseDefineSetup otomatik yönetir).
    /// Veri toplama manifest'te KAPALI başlar; yalnızca izin akışı uygunsa açılır.
    /// </summary>
    public static class GameAnalytics
    {
        public static void LevelStart(int level) => Log("level_start", ("level_number", level));

        public static void LevelComplete(int level, float seconds, int stars, int collisions) =>
            Log("level_complete", ("level_number", level), ("duration_sec", Mathf.RoundToInt(seconds)),
                ("stars", stars), ("collisions", collisions));

        public static void LevelFail(int level, float seconds, string reason) =>
            Log("level_fail", ("level_number", level), ("duration_sec", Mathf.RoundToInt(seconds)),
                ("fail_reason", reason));

        public static void RewardedWatched(string placement) => Log("rewarded_watched", ("placement", placement));

#if FIREBASE_ANALYTICS
        private static bool _ready;
        private static Action _onReady;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static async void Init()
        {
            _ready = false;
            _onReady = null;
            try
            {
                var status = await Firebase.FirebaseApp.CheckAndFixDependenciesAsync();
                if (status != Firebase.DependencyStatus.Available)
                {
                    Debug.LogWarning("Firebase başlatılamadı: " + status);
                    return;
                }
                _ready = true;
                var pending = _onReady;
                _onReady = null;
                pending?.Invoke();
                Debug.Log("Firebase Analytics hazır.");
            }
            catch (Exception e) { Debug.LogWarning("Firebase başlatılamadı: " + e.Message); }
        }

        private static void WhenReady(Action action)
        {
            if (_ready) action();
            else _onReady += action;
        }

        /// <summary>UMP izin sonucunu uygular. analytics=false ise hiç veri toplanmaz.</summary>
        public static void SetConsent(bool analytics, bool adUserData, bool adPersonalization) => WhenReady(() =>
        {
            Firebase.Analytics.ConsentStatus S(bool ok) => ok
                ? Firebase.Analytics.ConsentStatus.Granted : Firebase.Analytics.ConsentStatus.Denied;

            Firebase.Analytics.FirebaseAnalytics.SetConsent(
                new Dictionary<Firebase.Analytics.ConsentType, Firebase.Analytics.ConsentStatus>
                {
                    { Firebase.Analytics.ConsentType.AnalyticsStorage, S(analytics) },
                    { Firebase.Analytics.ConsentType.AdStorage, S(analytics) },
                    { Firebase.Analytics.ConsentType.AdUserData, S(adUserData) },
                    { Firebase.Analytics.ConsentType.AdPersonalization, S(adPersonalization) },
                });
            Firebase.Analytics.FirebaseAnalytics.SetAnalyticsCollectionEnabled(analytics);
        });

        private static void Log(string name, params (string key, object value)[] values) => WhenReady(() =>
        {
            var p = new Firebase.Analytics.Parameter[values.Length];
            for (int i = 0; i < values.Length; i++)
                p[i] = values[i].value is int n
                    ? new Firebase.Analytics.Parameter(values[i].key, (long)n)
                    : new Firebase.Analytics.Parameter(values[i].key, values[i].value.ToString());
            Firebase.Analytics.FirebaseAnalytics.LogEvent(name, p);
        });
#else
        public static void SetConsent(bool analytics, bool adUserData, bool adPersonalization) { }
        private static void Log(string name, params (string key, object value)[] values) { }
#endif
    }
}
