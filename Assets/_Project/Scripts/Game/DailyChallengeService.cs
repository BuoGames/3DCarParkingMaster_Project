using System;
using UnityEngine;

namespace AracPark
{
    public static class DailyChallengeService
    {
        private static string DateKey => DateTime.UtcNow.ToString("yyyyMMdd");

        public static string ParkingTaskLabel(ParkingTaskType task) => task switch
        {
            ParkingTaskType.ForwardOnly => "Park forward",
            ParkingTaskType.ReverseOnly => "Reverse park",
            ParkingTaskType.Precision => "Precision park: align and stop",
            ParkingTaskType.NoCollision => "Park without collisions",
            _ => "Park in either direction"
        };

        public static DailyChallengeData GetToday(LevelData level)
        {
            if (level == null || level.dailyChallenges == null || level.dailyChallenges.Count == 0) return null;
            int day = DateTime.UtcNow.DayOfYear;
            int index = Mathf.Abs(day + level.levelNumber * 17) % level.dailyChallenges.Count;
            return level.dailyChallenges[index];
        }

        public static bool IsComplete(LevelData level)
        {
            return level != null && PlayerPrefs.GetInt(CompletionKey(level), 0) == 1;
        }

        public static string Status(LevelData level)
        {
            var challenge = GetToday(level);
            if (challenge == null) return string.Empty;
            string label = challenge.type switch
            {
                DailyChallengeType.NoCollisions => "Finish without collisions",
                DailyChallengeType.FinishUnderTime => $"Finish in under {challenge.targetSeconds:0} seconds",
                _ => "Complete the level"
            };
            return IsComplete(level) ? $"DAILY CHALLENGE COMPLETE  •  {label}" : $"DAILY CHALLENGE  •  {label}";
        }

        public static int RegisterWin(LevelData level, float time, int collisions)
        {
            var challenge = GetToday(level);
            if (challenge == null || IsComplete(level)) return 0;
            bool success = challenge.type switch
            {
                DailyChallengeType.NoCollisions => collisions == 0,
                DailyChallengeType.FinishUnderTime => time <= Mathf.Max(1f, challenge.targetSeconds),
                _ => true
            };
            if (!success) return 0;
            PlayerPrefs.SetInt(CompletionKey(level), 1);
            PlayerPrefs.Save();
            MedalBank.Add(challenge.medalReward);
            return Mathf.Max(0, challenge.medalReward);
        }

        private static string CompletionKey(LevelData level) => $"daily_{DateKey}_level_{level.levelNumber}";
    }
}
