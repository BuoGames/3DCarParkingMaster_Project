using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Game sahnesine konur. Açılışta mevcut level'ı (PlayerPrefs["level"]) LevelDatabase'ten
    /// yükler ve GameSession ile kurar. Play Test'te seviye zaten kurulmuşsa dokunmaz.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Tooltip("Boşsa Resources/LevelDatabase yüklenir.")]
        [SerializeField] private LevelDatabase database;

        private void Start()
        {
            // Play Test seviyeyi zaten kurduysa (PlayTestBootstrap) tekrar yükleme
            if (GameSession.Instance != null) return;

            if (database == null) database = Resources.Load<LevelDatabase>("LevelDatabase");
            if (database == null || database.Count == 0)
            {
                Debug.LogWarning("GameBootstrap: LevelDatabase boş. Level Editor'de bir seviye kaydet.");
                return;
            }

            int lvl = Mathf.Max(1, PlayerPrefs.GetInt("level", 1));
            var ta = database.GetByNumber(lvl);
            if (ta == null)
            {
                int idx = Mathf.Clamp(lvl - 1, 0, database.Count - 1); // son levelin ötesi -> sonu
                ta = database.GetByIndex(idx);
            }

            if (ta != null) GameSession.Create(JsonUtility.FromJson<LevelData>(ta.text));
            else Debug.LogWarning("GameBootstrap: Yüklenecek level bulunamadı.");
        }
    }
}
