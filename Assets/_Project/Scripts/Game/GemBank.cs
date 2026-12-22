using UnityEngine;

namespace AracPark
{
    /// <summary>Basit Gem cüzdanı (PlayerPrefs). Tüm sahneler aynı değeri görsün diye tek kaynak.</summary>
    public static class GemBank
    {
        private const string KEY = "gems";
        private const int DEFAULT = 0;

        public static int Gems => PlayerPrefs.GetInt(KEY, DEFAULT);

        public static void Add(int amount)
        {
            PlayerPrefs.SetInt(KEY, Gems + Mathf.Max(0, amount));
            PlayerPrefs.Save();
        }

        public static bool Spend(int amount)
        {
            if (Gems < amount) return false;
            PlayerPrefs.SetInt(KEY, Gems - amount);
            PlayerPrefs.Save();
            return true;
        }
    }
}
