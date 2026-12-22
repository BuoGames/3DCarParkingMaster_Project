using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Bir sahneye koyup JSON (TextAsset) verince oyunu kuran basit yükleyici.
    /// Asıl kurulumu GameSession yapar (araç + park + kamera + HUD).
    /// </summary>
    public class LevelLoader : MonoBehaviour
    {
        [Tooltip("Başlangıçta yüklenecek seviye JSON'u (opsiyonel).")]
        [SerializeField] private TextAsset startLevel;

        private bool _skipStart;
        public LevelData CurrentLevel { get; private set; }

        public void SkipStartLevel() => _skipStart = true;

        private void Start()
        {
            if (!_skipStart && startLevel != null) LoadJson(startLevel.text);
        }

        public LevelData LoadJson(string json)
        {
            var data = JsonUtility.FromJson<LevelData>(json);
            Build(data);
            return data;
        }

        public void Build(LevelData data)
        {
            CurrentLevel = data;
            GameSession.Create(data);
        }
    }
}
