#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Menü: "Araç Park / Araçları Prefab'a Çevir".
    /// Models/Cars içindeki her gövde modelini, Blue_Transporter prefab'ını şablon alarak
    /// prefab'a çevirir: şablonu klonlar, GÖVDEYİ yeni modelle değiştirir, geri kalan her şeyi
    /// (paylaşımlı tekerlekler, skid, exhaust, tüm component'ler ve bağlantıları) aynen taşır.
    /// Prefab adı = model adı, konum = Assets/Prefabs/CAR. Zaten prefab'ı olan model atlanır.
    /// Tekerlek KONUMLARINI kullanıcı modele göre elle ayarlayacak.
    /// </summary>
    public static class CarPrefabGenerator
    {
        const string ModelsFolder = "Assets/Models/Cars";
        const string PrefabFolder = "Assets/Prefabs/CAR";
        const string TemplatePath = "Assets/Prefabs/CAR/Blue_Transporter.prefab";
        const string TemplateBodyChild = "Blue_Transporter";
        static readonly string[] Exclude = { "Wheel" }; // araç değil

        [MenuItem("Araç Park/Araçları Prefab'a Çevir")]
        public static void Build()
        {
            var template = AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePath);
            if (template == null) { Debug.LogError("Araç Park: Şablon prefab bulunamadı -> " + TemplatePath); return; }
            if (!Directory.Exists(PrefabFolder)) Directory.CreateDirectory(PrefabFolder);

            var guids = AssetDatabase.FindAssets("t:Model", new[] { ModelsFolder });
            int created = 0, skipped = 0;
            var log = new List<string>();

            foreach (var g in guids)
            {
                string modelPath = AssetDatabase.GUIDToAssetPath(g);
                if (Path.GetExtension(modelPath).ToLower() != ".fbx") continue;
                string name = Path.GetFileNameWithoutExtension(modelPath);
                if (System.Array.IndexOf(Exclude, name) >= 0) continue;

                string outPath = PrefabFolder + "/" + name + ".prefab";
                if (File.Exists(outPath)) { skipped++; log.Add("• atlandı (zaten var): " + name); continue; }

                var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (modelAsset == null) { log.Add("• HATA model yüklenemedi: " + name); continue; }

                // 1) Şablonu örnekle + tamamen aç (düz hiyerarşi)
                var root = (GameObject)PrefabUtility.InstantiatePrefab(template);
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                // 2) Eski gövdeyi bul (ada göre; bulunamazsa yardımcı olmayan ilk mesh'li child)
                Transform oldBody = root.transform.Find(TemplateBodyChild);
                if (oldBody == null)
                    foreach (Transform c in root.transform)
                        if (!IsAux(c.name) && c.GetComponentInChildren<MeshRenderer>() != null) { oldBody = c; break; }

                Vector3 lp = Vector3.zero, ls = Vector3.one; Quaternion lr = Quaternion.identity; int sib = 0;
                if (oldBody != null)
                {
                    lp = oldBody.localPosition; lr = oldBody.localRotation; ls = oldBody.localScale;
                    sib = oldBody.GetSiblingIndex();
                }

                // 3) Yeni gövdeyi ekle (aynı transform), aç
                var newBody = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                newBody.transform.SetParent(root.transform, false);
                newBody.transform.localPosition = lp;
                newBody.transform.localRotation = lr;
                newBody.transform.localScale = ls;
                newBody.name = name;
                PrefabUtility.UnpackPrefabInstance(newBody, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                newBody.transform.SetSiblingIndex(sib);

                // 4) Eski gövdeyi sil
                if (oldBody != null) Object.DestroyImmediate(oldBody.gameObject);

                // 5) CarBodyJiggle.visual -> yeni gövde
                var jiggle = root.GetComponent<CarBodyJiggle>();
                if (jiggle != null)
                {
                    var so = new SerializedObject(jiggle);
                    var p = so.FindProperty("visual");
                    if (p != null) { p.objectReferenceValue = newBody.transform; so.ApplyModifiedPropertiesWithoutUndo(); }
                }

                // 6) BoxCollider'ı yeni gövdeye kabaca oturt (kullanıcı ince ayar yapabilir)
                var box = root.GetComponent<BoxCollider>();
                if (box != null && FitBounds(newBody.transform, out Bounds b))
                {
                    box.center = root.transform.InverseTransformPoint(b.center);
                    box.size = b.size;
                }

                // 7) Kök adı + kaydet
                root.name = name;
                PrefabUtility.SaveAsPrefabAsset(root, outPath);
                Object.DestroyImmediate(root);
                created++; log.Add("✓ oluşturuldu: " + name);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Araç Park: {created} prefab oluşturuldu, {skipped} atlandı.\n" + string.Join("\n", log) +
                      "\n\nNot: Tekerlek konumlarını her araçta elle ayarla; BoxCollider kabaca oturtuldu, kontrol et.");
        }

        static bool IsAux(string n)
        {
            n = n.ToLower();
            return n.StartsWith("wheel") || n.StartsWith("skid") || n == "exhaust" || n == "cameratarget";
        }

        static bool FitBounds(Transform body, out Bounds b)
        {
            b = new Bounds(body.position, Vector3.zero);
            bool has = false;
            foreach (var r in body.GetComponentsInChildren<MeshRenderer>())
            {
                if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
            }
            return has;
        }
    }
}
#endif
