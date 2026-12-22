using UnityEditor;
using UnityEngine;

namespace UIAnimKit.EditorTools
{
    /// <summary>Kiti Unity'nin kendi formatında .unitypackage olarak dışa aktarır.</summary>
    public static class UIAnimKitExporter
    {
        const string KitFolder = "Assets/UIAnimKit";

        [MenuItem("Tools/UIAnimKit/Export .unitypackage")]
        static void Export()
        {
            string path = EditorUtility.SaveFilePanel("UIAnimKit paketini kaydet", "", "UIAnimKit", "unitypackage");
            if (string.IsNullOrEmpty(path)) return;

            string folder = AssetDatabase.IsValidFolder(KitFolder) ? KitFolder : "Packages/com.onur.uianimkit";
            AssetDatabase.ExportPackage(folder, path, ExportPackageOptions.Recurse);
            Debug.Log("[UIAnimKit] Paket oluşturuldu: " + path);
            EditorUtility.RevealInFinder(path);
        }
    }
}
