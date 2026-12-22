using UnityEngine;

namespace AracPark
{
    /// <summary>Basit Gold cüzdanı (PlayerPrefs). İleride garaj/araç satın alma bunu kullanır.</summary>
    public static class GoldBank
    {
        private const string KEY = "arac_gold";

        public static int Gold => PlayerPrefs.GetInt(KEY, 0);

        public static void Add(int amount)
        {
            PlayerPrefs.SetInt(KEY, Gold + Mathf.Max(0, amount));
            PlayerPrefs.Save();
        }

        public static bool Spend(int amount)
        {
            if (Gold < amount) return false;
            PlayerPrefs.SetInt(KEY, Gold - amount);
            PlayerPrefs.Save();
            return true;
        }
    }
}
