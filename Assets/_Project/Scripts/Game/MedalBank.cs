using UnityEngine;

namespace AracPark
{
    public static class MedalBank
    {
        private const string Key = "medals_total";
        public static int Medals => PlayerPrefs.GetInt(Key, 0);

        public static void Add(int amount)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt(Key, Medals + amount);
            PlayerPrefs.Save();
        }
    }
}
