using System;
using System.Collections;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Google Play uygulama içi puanlama ekranı. Kartın gerçekten açılıp açılmayacağına
    /// Google karar verir (kota) ve sonucu bildirmez. Google kuralı: öncesinde
    /// "beğendin mi?" gibi soru sorma, bir "Puan ver" butonuna bağlama, ödül verme.
    /// </summary>
    public static class AppReview
    {
        // Geçiş reklamı çıkan level'lar (5, 7, 9...) bilerek yok.
        private static readonly int[] AskAfterLevels = { 3, 8, 14 };
        private const string LastAskedKey = "review_last_asked_level";
        private const float StuckSeconds = 5f;

        private static int _level;
        private static AndroidJavaObject _manager;
        private static AndroidJavaObject _info;
        private static volatile bool _finished;

        /// <summary>Bölüm kazanılınca: sırası geldiyse puanlama bilgisini önceden ister.</summary>
        public static void Prepare(int completedLevel)
        {
            _info = null;
            _level = completedLevel;
            if (Array.IndexOf(AskAfterLevels, completedLevel) < 0) return;
            if (PlayerPrefs.GetInt(LastAskedKey, 0) >= completedLevel) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var factory = new AndroidJavaClass("com.google.android.play.core.review.ReviewManagerFactory"))
                using (var activity = CurrentActivity())
                    _manager = factory.CallStatic<AndroidJavaObject>("create", activity);

                using (var request = _manager.Call<AndroidJavaObject>("requestReviewFlow"))
                using (request.Call<AndroidJavaObject>("addOnCompleteListener", new OnComplete(task =>
                {
                    if (task.Call<bool>("isSuccessful")) _info = task.Call<AndroidJavaObject>("getResult");
                }))) { }
            }
            catch (Exception e) { Debug.LogWarning("AppReview: istek başarısız: " + e.Message); }
#else
            Debug.Log("AppReview: Level " + completedLevel + " sonrası puanlama ekranı istenirdi (sadece telefonda çalışır).");
#endif
        }

        /// <summary>Hazırsa kartı açar ve kapanmasını bekler; değilse hemen döner. Oyun akışını asla kilitlemez.</summary>
        public static IEnumerator ShowIfReady()
        {
            var info = _info;
            _info = null;
            if (info == null) yield break;

            PlayerPrefs.SetInt(LastAskedKey, _level);
            PlayerPrefs.Save();
            _finished = false;
            try
            {
                using (var activity = CurrentActivity())
                using (var flow = _manager.Call<AndroidJavaObject>("launchReviewFlow", activity, info))
                using (flow.Call<AndroidJavaObject>("addOnCompleteListener", new OnComplete(_ => _finished = true))) { }
            }
            catch (Exception e)
            {
                Debug.LogWarning("AppReview: ekran açılamadı: " + e.Message);
                yield break;
            }

            // Kart açıkken oyun odakta değildir; cevap hiç gelmezse oyuncu takılı kalmasın.
            float focusedFor = 0f;
            while (!_finished && focusedFor < StuckSeconds)
            {
                focusedFor = Application.isFocused ? focusedFor + Mathf.Min(Time.unscaledDeltaTime, 0.1f) : 0f;
                yield return null;
            }
        }

        private static AndroidJavaObject CurrentActivity()
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                return player.GetStatic<AndroidJavaObject>("currentActivity");
        }

        private sealed class OnComplete : AndroidJavaProxy
        {
            private readonly Action<AndroidJavaObject> _callback;

            public OnComplete(Action<AndroidJavaObject> callback)
                : base("com.google.android.gms.tasks.OnCompleteListener") => _callback = callback;

            // Java tarafından çağrılır; adı değişmemeli.
            public void onComplete(AndroidJavaObject task)
            {
                try { _callback(task); }
                catch (Exception e) { Debug.LogWarning("AppReview: " + e.Message); }
            }
        }
    }
}
