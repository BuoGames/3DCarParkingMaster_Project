using System.Collections.Generic;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Garajdaki araçların listesi (Resources/CarCatalog). İlk araç ücretsizdir.
    /// Her araç: id, ad, prefab, fiyat, (opsiyonel) ikon. Create: "Araç Park/Car Catalog".
    /// </summary>
    [CreateAssetMenu(menuName = "Araç Park/Car Catalog", fileName = "CarCatalog")]
    public class CarCatalog : ScriptableObject
    {
        [System.Serializable]
        public class Entry
        {
            public string id = "car";
            public string displayName = "Car";
            public GameObject prefab;
            [Tooltip("Gold ile satın alma bedeli.")]
            [Min(0)] public int goldPrice = 1000;
            [Tooltip("Gem ile satın alma bedeli.")]
            [Min(0)] public int gemPrice = 100;
            // Eski kayıtlarla uyumluluk için tutuluyor; yeni satın alma arayüzü
            // goldPrice ve gemPrice alanlarını kullanır.
            public int price = 500;
            public bool free = false;         // başta açık mı
            public bool payWithGems = false;  // true: gem, false: gold
            public Sprite icon;               // şeritte gösterilecek (opsiyonel)
        }

        public List<Entry> cars = new List<Entry>();

        public int Count => cars.Count;
        public Entry Get(int i) => (i >= 0 && i < cars.Count) ? cars[i] : null;
    }
}
