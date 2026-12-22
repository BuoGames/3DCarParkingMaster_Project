using System;
using UnityEngine;

namespace AracPark
{
    public enum MissionObjective { CompletedLevels, CollisionFreeWins, ThreeStarWins }

    /// <summary>Daily mission counters and claims. Mission definitions live in the panel Inspector.</summary>
    public static class MissionProgressService
    {
        private static string DateStamp => DateTime.UtcNow.ToString("yyyyMMdd");
        private static string Key(string suffix) => "missions_" + DateStamp + "_" + suffix;

        public static int Progress(MissionObjective objective, int target)
        {
            int count = objective switch
            {
                MissionObjective.CompletedLevels => PlayerPrefs.GetInt(Key("wins"), 0),
                MissionObjective.CollisionFreeWins => PlayerPrefs.GetInt(Key("clean_wins"), 0),
                MissionObjective.ThreeStarWins => PlayerPrefs.GetInt(Key("three_star_wins"), 0),
                _ => 0
            };
            return Mathf.Clamp(count, 0, Mathf.Max(1, target));
        }

        public static bool IsClaimed(int index) => PlayerPrefs.GetInt(Key("claimed_" + index), 0) == 1;

        public static void RegisterWin(int stars, int collisions)
        {
            PlayerPrefs.SetInt(Key("wins"), PlayerPrefs.GetInt(Key("wins"), 0) + 1);
            if (collisions == 0) PlayerPrefs.SetInt(Key("clean_wins"), PlayerPrefs.GetInt(Key("clean_wins"), 0) + 1);
            if (stars >= 3) PlayerPrefs.SetInt(Key("three_star_wins"), PlayerPrefs.GetInt(Key("three_star_wins"), 0) + 1);
            PlayerPrefs.Save();
        }

        public static bool Claim(int index, int goldReward, int medalReward, bool complete)
        {
            if (index < 0 || !complete || IsClaimed(index)) return false;
            PlayerPrefs.SetInt(Key("claimed_" + index), 1);
            PlayerPrefs.Save();
            GoldBank.Add(goldReward);
            MedalBank.Add(medalReward);
            return true;
        }
    }
}
