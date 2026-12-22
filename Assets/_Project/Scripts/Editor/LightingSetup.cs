#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AracPark
{
    /// <summary>
    /// Menü: "Araç Park / Gölgeli Aydınlatma Kur".
    /// Sahnedeki yönlü ışığı yumuşak gölgeye ayarlar, URP asset'inde soft shadow'u açar,
    /// ambient'i gölgeler bastırılmayacak şekilde ayarlar. Açık sahneye uygulanır.
    /// NOT: Gölgelerin GÖRÜNMESİ için sahnede gölgeyi alacak bir zemin/yol yüzeyi olmalı.
    /// </summary>
    public static class LightingSetup
    {
        [MenuItem("Araç Park/Gölgeli Aydınlatma Kur")]
        public static void Build()
        {
            // 1) Yönlü ışık (yoksa oluştur)
            Light sun = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null)
            {
                var go = new GameObject("Sun");
                sun = go.AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.7f;
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.4f;
            sun.intensity = 1.15f;
            sun.color = new Color(1f, 0.97f, 0.9f);
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            EditorUtility.SetDirty(sun);

            // 2) Ambient — gölgeler yıkanmasın ama sahne karanlık olmasın
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.38f, 0.40f, 0.45f);

            // 3) URP asset(leri)nde yumuşak gölgeleri aç
            int touched = 0;
            touched += EnableSoftShadows(GraphicsSettings.defaultRenderPipeline);
            touched += EnableSoftShadows(QualitySettings.renderPipeline);
            if (touched == 0)
                Debug.LogWarning("Araç Park: Aktif URP asset bulunamadı. Soft Shadows'u URP asset'inden elle aç.");

            var scene = sun.gameObject.scene;
            if (scene.IsValid()) EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("Araç Park: Gölgeli aydınlatma ayarlandı (Soft shadows). " +
                      "Gölgelerin görünmesi için gölgeyi alacak bir zemin/yol yüzeyi gerekir — sahnende zemin yoksa ekle.");
        }

        // RenderPipelineAsset'i tip referansı olmadan SerializedObject ile düzenler (URP assembly gerekmez)
        static int EnableSoftShadows(RenderPipelineAsset rp)
        {
            if (rp == null) return 0;
            var so = new SerializedObject(rp);
            SetBool(so, "m_SoftShadowsSupported", true);
            SetBool(so, "m_MainLightShadowsSupported", true);
            var dist = so.FindProperty("m_ShadowDistance");
            if (dist != null && dist.floatValue < 60f) dist.floatValue = 80f;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(rp);
            return 1;
        }

        static void SetBool(SerializedObject so, string prop, bool val)
        {
            var p = so.FindProperty(prop);
            if (p != null) p.boolValue = val;
        }
    }
}
#endif
