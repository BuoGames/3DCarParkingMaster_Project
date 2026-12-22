using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Prefab'ın Level Editor'deki kategorisini belirler (araç mı, yol mu, çevre mi...).
    /// Öncelik: LevelTag > Layer adı > klasör adı. Bu bileşeni prefabın KÖKÜNE ekle.
    /// Kategori seviye JSON'una da yazılır; oyun hangi objenin ne olduğunu buradan bilir.
    /// </summary>
    [DisallowMultipleComponent]
    public class LevelTag : MonoBehaviour
    {
        public enum Category { Environment, Road, Vehicle, Parking, Decor, Sign, Obstacle, Building, Custom, Station }

        [Tooltip("Bu prefabın kategorisi.")]
        public Category category = Category.Environment;

        [Tooltip("Category = Custom ise kullanılacak isim.")]
        public string customName = "";

        public string CategoryName =>
            category == Category.Custom && !string.IsNullOrEmpty(customName) ? customName : category.ToString();
    }
}
