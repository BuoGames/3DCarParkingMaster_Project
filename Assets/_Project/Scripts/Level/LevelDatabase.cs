using System.Collections.Generic;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Kaydedilen seviyelerin runtime listesi (Resources/LevelDatabase).
    /// Level Editor "Kaydet" ile otomatik güncellenir. Oyun bu listeden level yükler.
    /// </summary>
    [CreateAssetMenu(menuName = "Araç Park/Level Database", fileName = "LevelDatabase")]
    public class LevelDatabase : ScriptableObject
    {
        public List<TextAsset> levels = new List<TextAsset>();

        public TextAsset GetByNumber(int number)
        {
            foreach (var ta in levels)
            {
                if (ta == null) continue;
                var d = JsonUtility.FromJson<LevelData>(ta.text);
                if (d != null && d.levelNumber == number) return ta;
            }
            return null;
        }

        public TextAsset GetByIndex(int index)
            => (index >= 0 && index < levels.Count) ? levels[index] : null;

        public int Count => levels.Count;
    }
}
