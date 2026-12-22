using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// Yardımcı araçlar: yeniden tarama, EDM resolve, config export/import,
    /// başlatma (initializer) kodu üretimi, klasör açma.
    /// </summary>
    public static class ToolsTab
    {
        public static VisualElement Build(AdsManagerContext ctx)
        {
            var root = new VisualElement();
            root.Add(AdsUI.SectionTitle("✚", "Tools"));

            var card = AdsUI.Card();

            card.Add(ToolRow("Projeyi Yeniden Tara",
                "Hangi SDK'lerin kurulu olduğunu yeniden kontrol eder.",
                "↻ Rescan", () => ctx.Rescan?.Invoke()));

            card.Add(ToolRow("Android Force Resolve (EDM4U)",
                "External Dependency Manager ile Android bağımlılıklarını çözer.",
                "⚙ Resolve", ForceResolve));

            card.Add(ToolRow("Init Script Üret",
                "AdsManagerSettings'i kullanan örnek bir başlatma scripti oluşturur.",
                "✎ Generate", () => GenerateInitializer(ctx)));

            card.Add(ToolRow("Config'i Dışa Aktar (JSON)",
                "Tüm ayarları bir .json dosyasına kaydeder.",
                "⬆ Export", () => ExportConfig(ctx)));

            card.Add(ToolRow("Config'i İçe Aktar (JSON)",
                "Daha önce kaydedilmiş ayarları yükler.",
                "⬇ Import", () => ImportConfig(ctx)));

            card.Add(ToolRow("İndirme Klasörünü Aç",
                "İndirilen .unitypackage dosyalarının bulunduğu klasörü açar.",
                "📁 Open", OpenDownloads));

            card.Add(ToolRow("Logları Temizle",
                "Logs sekmesindeki tüm kayıtları siler.",
                "🗑 Clear", () => { AdsManagerLogger.Clear(); }));

            root.Add(card);
            return root;
        }

        private static VisualElement ToolRow(string title, string desc, string btn, System.Action action)
        {
            var row = AdsUI.Row();
            row.style.alignItems = Align.Center;
            row.style.paddingTop = 8; row.style.paddingBottom = 8;
            row.style.borderBottomWidth = 1;
            row.style.borderBottomColor = AdsUI.Hex("#1a2138");

            var col = new VisualElement();
            col.style.flexGrow = 1;
            var t = AdsUI.Text(title); t.style.unityFontStyleAndWeight = FontStyle.Bold; t.style.fontSize = 13;
            col.Add(t);
            var d = AdsUI.Text(desc, "muted"); d.style.whiteSpace = WhiteSpace.Normal;
            col.Add(d);
            row.Add(col);

            row.Add(AdsUI.Btn(btn, () => action?.Invoke(), "btn--ghost"));
            return row;
        }

        private static void ForceResolve()
        {
            bool ok = EditorApplication.ExecuteMenuItem("Assets/External Dependency Manager/Android Resolver/Force Resolve");
            if (ok) AdsManagerLogger.Success("EDM4U Force Resolve çalıştırıldı.");
            else AdsManagerLogger.Warning("EDM4U (External Dependency Manager) bulunamadı. Bir SDK kurulunca gelir.");
        }

        private static void ExportConfig(AdsManagerContext ctx)
        {
            var path = EditorUtility.SaveFilePanel("Config'i Dışa Aktar", "", "AdsManagerConfig.json", "json");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                File.WriteAllText(path, JsonUtility.ToJson(ctx.Settings, true));
                AdsManagerLogger.Success("Config dışa aktarıldı: " + path);
            }
            catch (System.Exception e) { AdsManagerLogger.Error("Export hatası: " + e.Message); }
        }

        private static void ImportConfig(AdsManagerContext ctx)
        {
            var path = EditorUtility.OpenFilePanel("Config'i İçe Aktar", "", "json");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                var json = File.ReadAllText(path);
                JsonUtility.FromJsonOverwrite(json, ctx.Settings);
                ctx.Save();
                ctx.RefreshCurrentTab?.Invoke();
                AdsManagerLogger.Success("Config içe aktarıldı: " + path);
            }
            catch (System.Exception e) { AdsManagerLogger.Error("Import hatası: " + e.Message); }
        }

        private static void OpenDownloads()
        {
            var dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "AdsManagerDownloads");
            Directory.CreateDirectory(dir);
            EditorUtility.RevealInFinder(dir);
        }

        private static void GenerateInitializer(AdsManagerContext ctx)
        {
            const string folder = "Assets/AdsManager/Generated";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                if (!AssetDatabase.IsValidFolder("Assets/AdsManager"))
                    AssetDatabase.CreateFolder("Assets", "AdsManager");
                AssetDatabase.CreateFolder("Assets/AdsManager", "Generated");
            }

            var path = folder + "/AdsInitializer.cs";
            File.WriteAllText(path, InitTemplate);
            AssetDatabase.ImportAsset(path);
            AdsManagerLogger.Success("Init script üretildi: " + path);
            EditorApplication.delayCall += () =>
            {
                var obj = AssetDatabase.LoadAssetAtPath<Object>(path);
                if (obj != null) { Selection.activeObject = obj; EditorGUIUtility.PingObject(obj); }
            };
        }

        // AdMob tabanlı örnek başlatma scripti (AdMob kuruluysa derlenir).
        private const string InitTemplate =
@"// Ads Manager tarafından üretildi.
// AdMob (GoogleMobileAds) kurulu olduğunda bu dosyayı aktif edebilirsin.
// AdsManagerSettings.Instance üzerinden ID'lere ve test moduna erişir.
#if ADSMANAGER_ADMOB
using System.Collections.Generic;
using UnityEngine;
using GoogleMobileAds.Api;
using AdsManagerTool;

public class AdsInitializer : MonoBehaviour
{
    private void Start()
    {
        var s = AdsManagerSettings.Instance;

        if (s != null && s.testMode && s.testDeviceIds != null && s.testDeviceIds.Count > 0)
        {
            var conf = new RequestConfiguration
            {
                TestDeviceIds = new List<string>(s.testDeviceIds)
            };
            MobileAds.SetRequestConfiguration(conf);
        }

        MobileAds.Initialize(status =>
        {
            Debug.Log(""[AdsManager] AdMob başlatıldı."");
        });
    }
}
#else
// AdMob kurulduktan sonra Player Settings > Scripting Define Symbols'a
// ADSMANAGER_ADMOB ekleyerek yukarıdaki kodu aktifleştir.
public class AdsInitializer : UnityEngine.MonoBehaviour { }
#endif
";
    }
}
