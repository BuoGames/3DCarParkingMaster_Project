#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Prefabs/CAR içindeki araç prefablarını CarCatalog'a ekler; var olan
    /// araçların fiyat ve kilit ayarlarını değiştirmez.
    /// </summary>
    public static class CarCatalogBuilder
    {
        const string PrefabFolder = "Assets/Prefabs/CAR";
        const string CatalogPath = "Assets/_Project/Resources/CarCatalog.asset";

        [MenuItem("Araç Park/Araçları Katalog'a Ekle")]
        public static void Build()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CarCatalog>(CatalogPath);
            if (catalog == null) { Debug.LogError("Araç Park: CarCatalog bulunamadı -> " + CatalogPath); return; }

            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder });
            var paths = new List<string>();
            foreach (var g in guids) paths.Add(AssetDatabase.GUIDToAssetPath(g));
            paths.Sort();

            int added = 0;
            foreach (var path in paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                string name = Path.GetFileNameWithoutExtension(path);

                var entry = catalog.cars.Find(e => e.prefab == prefab);
                if (entry == null)
                {
                    entry = new CarCatalog.Entry
                    {
                        id = name,
                        displayName = name.Replace('_', ' '),
                        prefab = prefab,
                        free = catalog.cars.Count == 0,
                        goldPrice = 1000,
                        gemPrice = 100,
                        price = 1000
                    };
                    catalog.cars.Add(entry);
                    added++;
                }
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"Araç Park: Katalog güncellendi -> {added} yeni araç eklendi, toplam {catalog.cars.Count}. Mevcut fiyat ve kilit ayarları korundu.");
        }
    }
}
#endif
