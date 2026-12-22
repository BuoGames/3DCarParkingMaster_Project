using UnityEngine;

namespace AracPark
{
    /// <summary>PlayerPrefs-backed Fuel rewards from the Lucky Spin.</summary>
    public static class FuelBank
    {
        private const string Key = "fuel_total";
        public static int Fuel => PlayerPrefs.GetInt(Key, 0);

        public static void Add(int amount)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt(Key, Fuel + amount);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Time won from Lucky Spin, applied to the next timed level.</summary>
    public static class TimeBonusBank
    {
        private const string Key = "time_bonus_seconds";
        public static int AvailableSeconds => PlayerPrefs.GetInt(Key, 0);

        public static void Add(int seconds)
        {
            if (seconds <= 0) return;
            PlayerPrefs.SetInt(Key, AvailableSeconds + seconds);
            PlayerPrefs.Save();
        }

        public static void Consume()
        {
            if (AvailableSeconds <= 0) return;
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
