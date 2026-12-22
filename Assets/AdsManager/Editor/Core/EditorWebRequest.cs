using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// Editor içinde asenkron HTTP GET yapmak için küçük yardımcı.
    /// UnityWebRequest'i EditorApplication.update üzerinden ilerletir.
    /// </summary>
    public static class EditorWebRequest
    {
        /// <summary>
        /// Metin indirir (GitHub API gibi). onDone(success, text).
        /// </summary>
        public static void GetText(string url, Action<bool, string> onDone)
        {
            var req = UnityWebRequest.Get(url);
            req.SetRequestHeader("User-Agent", "UnityAdsManager");
            req.SetRequestHeader("Accept", "application/vnd.github+json");
            Run(req, () =>
            {
                bool ok = IsSuccess(req);
                onDone?.Invoke(ok, ok ? req.downloadHandler.text : req.error);
                req.Dispose();
            });
        }

        /// <summary>
        /// Dosya indirir ve diske yazar. onProgress(0..1), onDone(success, error).
        /// </summary>
        public static void DownloadFile(string url, string savePath, Action<float> onProgress, Action<bool, string> onDone)
        {
            var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET);
            req.downloadHandler = new DownloadHandlerFile(savePath) { removeFileOnAbort = true };
            req.SetRequestHeader("User-Agent", "UnityAdsManager");

            EditorApplication.CallbackFunction progressTick = null;
            progressTick = () =>
            {
                if (req.isDone) return;
                onProgress?.Invoke(req.downloadProgress);
            };
            EditorApplication.update += progressTick;

            Run(req, () =>
            {
                EditorApplication.update -= progressTick;
                bool ok = IsSuccess(req);
                onProgress?.Invoke(1f);
                onDone?.Invoke(ok, ok ? null : req.error);
                req.Dispose();
            });
        }

        private static void Run(UnityWebRequest req, Action onComplete)
        {
            var op = req.SendWebRequest();
            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (!op.isDone) return;
                EditorApplication.update -= tick;
                onComplete?.Invoke();
            };
            EditorApplication.update += tick;
        }

        private static bool IsSuccess(UnityWebRequest req)
        {
#if UNITY_2020_1_OR_NEWER
            return req.result == UnityWebRequest.Result.Success;
#else
            return !req.isNetworkError && !req.isHttpError;
#endif
        }
    }
}
