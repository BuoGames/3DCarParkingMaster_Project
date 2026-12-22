#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Menü: "Araç Park / Seçili Prefab'ı Devrilebilir Yap".
    /// Project'te seçili prefab(lar)ı devrilebilir prop'a çevirir: convex MeshCollider + dinamik
    /// Rigidbody + KnockableProp + LevelTag(Decor) ekler, layer'ı Default yapar (çarpınca Fail olmaz).
    /// </summary>
    public static class KnockablePropSetup
    {
        [MenuItem("Araç Park/Seçili Prefab'ı Devrilebilir Yap")]
        public static void Make()
        {
            var objs = Selection.gameObjects;
            if (objs == null || objs.Length == 0) { Debug.LogWarning("Araç Park: Önce Project'te bir veya daha fazla prefab seç."); return; }

            int done = 0;
            foreach (var o in objs)
            {
                string path = AssetDatabase.GetAssetPath(o);
                if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab")) { Debug.LogWarning("Araç Park: Prefab değil, atlandı -> " + o.name); continue; }

                var root = PrefabUtility.LoadPrefabContents(path);
                try { Configure(root); PrefabUtility.SaveAsPrefabAsset(root, path); done++; }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Araç Park: {done} prefab devrilebilir yapıldı. Kütle/sürtünmeyi KnockableProp'tan ayarlayabilirsin.");
        }

        static void Configure(GameObject root)
        {
            // Collider yoksa: en büyük mesh'e convex MeshCollider (koni şekli -> gerçekçi devrilme)
            if (root.GetComponentInChildren<Collider>() == null)
            {
                var mf = root.GetComponentInChildren<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.convex = true;
                }
                else
                {
                    root.AddComponent<BoxCollider>(); // mesh yoksa kaba kutu
                }
            }

            // Dinamik Rigidbody
            if (root.GetComponent<Rigidbody>() == null) root.AddComponent<Rigidbody>();

            // KnockableProp (Rigidbody ayarlarını runtime'da uygular)
            if (root.GetComponent<KnockableProp>() == null) root.AddComponent<KnockableProp>();

            // LevelTag -> Decor (Fail-obstacle değil; ileride Obstacles-layer mantığına da yakalanmaz)
            var tag = root.GetComponent<LevelTag>();
            if (tag == null) tag = root.AddComponent<LevelTag>();
            tag.category = LevelTag.Category.Decor;

            // Layer Default (Obstacles DEĞİL -> çarpınca Fail yok)
            SetLayer(root.transform, 0);
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayer(c, layer);
        }
    }
}
#endif
