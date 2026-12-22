#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// "Play Test" seviyeyi SessionState'e yazar, temiz bir sahnede Play'e geçer; burası o
    /// seviyeyi GameSession ile kurar. Play bitince anahtarlar temizlenir ve eski sahne geri açılır.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayTestBootstrap
    {
        public const string Key = "AracPark.PlayTest";
        public const string ReturnKey = "AracPark.PlayTest.ReturnScene";

        static PlayTestBootstrap()
        {
            EditorApplication.playModeStateChanged += st =>
            {
                if (st != PlayModeStateChange.EnteredEditMode) return;
                SessionState.EraseString(Key);
                string ret = SessionState.GetString(ReturnKey, "\0");
                if (ret == "\0") return;
                SessionState.EraseString(ReturnKey);
                if (!string.IsNullOrEmpty(ret) && System.IO.File.Exists(ret))
                    EditorSceneManager.OpenScene(ret);
            };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string json = SessionState.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return;

            foreach (var l in Object.FindObjectsByType<LevelLoader>(FindObjectsSortMode.None)) l.SkipStartLevel();

            var data = JsonUtility.FromJson<LevelData>(json);
            if (data != null) GameSession.Create(data);
        }
    }
}
#endif
