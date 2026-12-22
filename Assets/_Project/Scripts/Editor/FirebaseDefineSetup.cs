#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;

namespace AracPark
{
    /// <summary>Firebase Analytics SDK'sı import edilince FIREBASE_ANALYTICS define'ını ekler, silinince kaldırır.</summary>
    [InitializeOnLoad]
    public static class FirebaseDefineSetup
    {
        private const string Define = "FIREBASE_ANALYTICS";
        private const string Dll = "Assets/Firebase/Plugins/Firebase.Analytics.dll";

        static FirebaseDefineSetup() => Apply();

        private static void Apply()
        {
            bool installed = File.Exists(Dll);
            var target = NamedBuildTarget.Android;
            var defines = PlayerSettings.GetScriptingDefineSymbols(target)
                .Split(';').Select(d => d.Trim()).Where(d => d.Length > 0).ToList();
            if (defines.Contains(Define) == installed) return;
            if (installed) defines.Add(Define); else defines.Remove(Define);
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
        }

        private class Watcher : AssetPostprocessor
        {
            private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] from)
            {
                if (imported.Contains(Dll) || deleted.Contains(Dll)) Apply();
            }
        }
    }
}
#endif
