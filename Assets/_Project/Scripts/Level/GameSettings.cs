using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Oyun geneli ayarlar (Resources/GameSettings). Level Editor > Settings'ten doldurulur.
    /// Play Test ve LevelLoader bunu okuyup oyuncu aracını S noktasında doğurur.
    /// </summary>
    [CreateAssetMenu(menuName = "Araç Park/Game Settings", fileName = "GameSettings")]
    public class GameSettings : ScriptableObject
    {
        [Tooltip("Oyuncunun kullanacağı araç prefab'ı (CarController vb. içermeli).")]
        public GameObject playerCar;
        [Tooltip("Engel layer adı (çarpınca Fail). 'Önerilen Layer'ları Oluştur' ile eklenir.")]
        public string obstacleLayer = "Obstacles";

        [Tooltip("Finish (park) noktasının üstünde zıplayan ok. Boş bırakırsan otomatik yeşil ok üretilir.")]
        public GameObject finishArrowPrefab;
        [Tooltip("Okun park noktasından yüksekliği (m).")]
        public float finishArrowHeight = 1.8f;

        [Header("Park (engel) araçları")]
        [Tooltip("Açıksa park halindeki araçlara çarpınca çarpmanın etkisiyle savrulurlar.")]
        public bool obstacleCarsKnockable = true;
        [Tooltip("Park araçlarının kütlesi (kg). KÜÇÜK = daha çok savrulur, BÜYÜK = daha sağlam. Oyuncu aracı 1200.")]
        public float obstacleCarMass = 400f;
    }
}
