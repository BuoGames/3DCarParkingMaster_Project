using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AracPark
{
    /// <summary>Daily streak and reward logic for the existing Main Menu reward panel.</summary>
    public sealed class DailyRewardController : MonoBehaviour
    {
        [Header("Rewards (editable in Inspector)")]
        [Min(0)] [SerializeField] private int[] goldRewards = { 500, 0, 0, 750, 1000, 0, 0 };
        [Min(0)] [SerializeField] private int[] gemRewards = { 0, 50, 0, 0, 0, 100, 0 };
        [Min(0)] [SerializeField] private int[] fuelRewards = { 0, 0, 5, 10, 0, 0, 0 };

        private const string LastClaimDateKey = "daily_reward_last_claim_utc";
        private const string StreakKey = "daily_reward_streak";
        private Button _claimButton;
        private Button _doubleButton;
        private TMP_Text _status;
        private readonly Image[] _dayCards = new Image[7];
        private readonly TMP_Text[] _dayLabels = new TMP_Text[7];
        private int _claimDay;
        private bool _claimedToday;

        private void Awake()
        {
            FindExistingUI();
            if (_claimButton != null) _claimButton.onClick.AddListener(Claim);
            if (_doubleButton != null) _doubleButton.onClick.AddListener(ClaimDouble);
        }

        private void OnEnable() => Refresh();

        private void OnDestroy()
        {
            if (_claimButton != null) _claimButton.onClick.RemoveListener(Claim);
            if (_doubleButton != null) _doubleButton.onClick.RemoveListener(ClaimDouble);
        }

        private void FindExistingUI()
        {
            for (int i = 0; i < 7; i++)
            {
                var day = FindChild(transform, "Day_" + (i + 1));
                if (day == null) continue;
                _dayCards[i] = day.GetComponent<Image>();
                _dayLabels[i] = day.GetComponentInChildren<TMP_Text>(true);
            }

            var buttons = GetComponentsInChildren<Button>(true);
            foreach (var button in buttons)
            {
                string label = button.GetComponentInChildren<TMP_Text>(true)?.text ?? string.Empty;
                if (label.IndexOf("x2", StringComparison.OrdinalIgnoreCase) >= 0 || label.IndexOf("double", StringComparison.OrdinalIgnoreCase) >= 0)
                    _doubleButton = button;
                else if (label.IndexOf("claim", StringComparison.OrdinalIgnoreCase) >= 0)
                    _claimButton = button;
            }

            foreach (var text in GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.text.IndexOf("tomorrow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    text.text.IndexOf("come back", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _status = text;
                    break;
                }
            }
        }

        private void Refresh()
        {
            string today = DateTime.UtcNow.ToString("yyyyMMdd");
            string lastDate = PlayerPrefs.GetString(LastClaimDateKey, string.Empty);
            _claimedToday = lastDate == today;

            int previousStreak = Mathf.Clamp(PlayerPrefs.GetInt(StreakKey, 0), 0, 7);
            bool consecutive = DateTime.TryParseExact(lastDate, "yyyyMMdd", null,
                System.Globalization.DateTimeStyles.None, out var previousDate) && previousDate.Date == DateTime.UtcNow.Date.AddDays(-1);
            _claimDay = _claimedToday ? Mathf.Clamp(previousStreak, 1, 7) : consecutive ? (previousStreak % 7) + 1 : 1;

            for (int i = 0; i < 7; i++)
            {
                if (_dayLabels[i] != null) _dayLabels[i].text = "DAY " + (i + 1);
                if (_dayCards[i] == null) continue;
                _dayCards[i].color = i + 1 < _claimDay || (_claimedToday && i + 1 == _claimDay)
                    ? new Color(0.65f, 0.85f, 0.68f, 1f)
                    : i + 1 == _claimDay ? new Color(1f, 0.85f, 0.38f, 1f) : Color.white;
            }

            if (_claimButton != null) _claimButton.interactable = !_claimedToday;
            if (_doubleButton != null) _doubleButton.interactable = !_claimedToday;
            if (_status != null) _status.text = _claimedToday ? "Come back tomorrow for more!" : "Your Day " + _claimDay + " reward is ready!";
        }

        public void Claim() => ClaimReward(1);
        public void ClaimDouble() => ClaimReward(2);

        private void ClaimReward(int multiplier)
        {
            Refresh();
            if (_claimedToday) return;

            int index = Mathf.Clamp(_claimDay - 1, 0, 6);
            int gold = GetReward(goldRewards, index) * multiplier;
            int gems = GetReward(gemRewards, index) * multiplier;
            int fuel = GetReward(fuelRewards, index) * multiplier;
            if (gold > 0) GoldBank.Add(gold);
            if (gems > 0) GemBank.Add(gems);
            if (fuel > 0) FuelBank.Add(fuel);
            if (_claimDay == 7) GrantCarReward(multiplier);

            PlayerPrefs.SetString(LastClaimDateKey, DateTime.UtcNow.ToString("yyyyMMdd"));
            PlayerPrefs.SetInt(StreakKey, _claimDay);
            PlayerPrefs.Save();
            var menu = GetComponentInParent<MainMenuController>();
            if (menu != null) menu.Refresh();
            Refresh();
        }

        private static int GetReward(int[] rewards, int index) => rewards != null && index < rewards.Length ? Mathf.Max(0, rewards[index]) : 0;

        private static void GrantCarReward(int multiplier)
        {
            var catalog = Resources.Load<CarCatalog>("CarCatalog");
            if (catalog == null)
            {
                GemBank.Add(100 * multiplier);
                return;
            }
            int granted = 0;
            for (int i = catalog.Count - 1; i >= 0 && granted < multiplier; i--)
            {
                var entry = catalog.Get(i);
                if (entry == null || GarageProgress.IsUnlocked(catalog, i)) continue;
                GarageProgress.Unlock(entry);
                granted++;
            }
            if (granted < multiplier) GemBank.Add(100 * (multiplier - granted));
        }

        private static Transform FindChild(Transform root, string name)
        {
            foreach (Transform child in root)
            {
                if (child.name == name) return child;
                var nested = FindChild(child, name);
                if (nested != null) return nested;
            }
            return null;
        }
    }
}
