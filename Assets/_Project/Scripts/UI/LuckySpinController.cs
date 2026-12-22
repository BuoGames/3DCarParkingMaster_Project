using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AracPark
{
    /// <summary>Main Menu prize wheel. Reward graphics and amounts are editable in the Inspector.</summary>
    public sealed class LuckySpinController : MonoBehaviour
    {
        public enum RewardType { NewCar, Gold, Gems, NoAds24Hours, Fuel, GoldAndGems, Time }

        [Serializable]
        public sealed class RewardOption
        {
            public RewardType type;
            public string label;
            public Sprite icon;
            [Min(0)] public int goldAmount;
            [Min(0)] public int gemAmount;
            [Min(0)] public int fuelAmount;
            [Min(0)] public int timeSeconds;
            [Min(0f)] public float weight = 1f;
            [Tooltip("Keep this disabled for rewards that should appear on the wheel but never be awarded.")]
            public bool available = true;
        }

        [Header("Wheel")]
        [SerializeField] private RectTransform wheel;
        [SerializeField] private Image[] rewardIcons = Array.Empty<Image>();
        [SerializeField] private TMP_Text[] rewardLabels = Array.Empty<TMP_Text>();

        [Header("Buttons and status")]
        [SerializeField] private Button spinButton;
        [SerializeField] private TMP_Text spinButtonText;
        [SerializeField] private Button freeSpinButton;
        [SerializeField] private TMP_Text freeSpinButtonText;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text walletText;
        [Min(0.5f)] [SerializeField] private float spinDuration = 4.5f;
        [Min(1)] [SerializeField] private int minimumFullRotations = 5;
        [Min(1)] [SerializeField] private int maximumFullRotations = 7;

        [Header("Rewards")]
        [SerializeField] private RewardOption[] rewards = Array.Empty<RewardOption>();

        private bool _spinning;
        private Coroutine _spinRoutine;
        private const string RegularSpinReadyKey = "lucky_spin_regular_ready_utc";
        private const string AdSpinReadyKey = "lucky_spin_ad_ready_utc";
        private static readonly TimeSpan RegularSpinCooldown = TimeSpan.FromHours(12);
        private static readonly TimeSpan AdSpinCooldown = TimeSpan.FromMinutes(3);

        private static long UtcNowTicks => DateTime.UtcNow.Ticks;
        private static bool IsCooldownReady(string key)
        {
            return long.TryParse(PlayerPrefs.GetString(key, "0"), out var readyTicks) && UtcNowTicks >= readyTicks;
        }

        private static int CooldownSecondsRemaining(string key)
        {
            if (!long.TryParse(PlayerPrefs.GetString(key, "0"), out var readyTicks)) return 0;
            return Mathf.Max(0, (int)Math.Ceiling(TimeSpan.FromTicks(readyTicks - UtcNowTicks).TotalSeconds));
        }

        private static void StartCooldown(string key, TimeSpan duration)
        {
            PlayerPrefs.SetString(key, (UtcNowTicks + duration.Ticks).ToString());
            PlayerPrefs.Save();
        }

        private void OnEnable()
        {
            RefreshWheel();
            RefreshControls();
        }

        private void Update()
        {
            if (!_spinning) RefreshControls();
        }

        private void OnDisable()
        {
            if (_spinRoutine != null) StopCoroutine(_spinRoutine);
            _spinRoutine = null;
            _spinning = false;
        }

        public void SpinPaid()
        {
            if (_spinning) return;
            if (!IsCooldownReady(RegularSpinReadyKey))
            {
                SetStatus("Spin available in " + FormatCooldown(CooldownSecondsRemaining(RegularSpinReadyKey)) + ".");
                RefreshControls();
                return;
            }
            int rewardIndex = PrepareReward();
            if (rewardIndex < 0) return;
            StartCooldown(RegularSpinReadyKey, RegularSpinCooldown);
            StartSpin(rewardIndex);
        }

        public void SpinFree()
        {
            if (_spinning) return;
            if (!IsCooldownReady(AdSpinReadyKey))
            {
                SetStatus("Ad spin available in " + FormatCooldown(CooldownSecondsRemaining(AdSpinReadyKey)) + ".");
                RefreshControls();
                return;
            }

            int rewardIndex = PrepareReward();
            if (rewardIndex < 0) return;
            // The project currently has no rewarded-ad provider connected. Keep this existing
            // button flow, but rate-limit it separately; connect ad completion here when available.
            StartCooldown(AdSpinReadyKey, AdSpinCooldown);
            StartSpin(rewardIndex);
        }

        private static string FormatCooldown(int seconds)
        {
            var time = TimeSpan.FromSeconds(Mathf.Max(0, seconds));
            return time.TotalHours >= 1d
                ? string.Format("{0:00}:{1:00}:{2:00}", (int)time.TotalHours, time.Minutes, time.Seconds)
                : string.Format("{0:00}:{1:00}", time.Minutes, time.Seconds);
        }

        private int PrepareReward()
        {
            if (wheel == null || rewards == null || rewards.Length == 0)
            {
                SetStatus("Spin wheel rewards are not configured.");
                RefreshControls();
                return -1;
            }

            int rewardIndex = ChooseRewardIndex();
            if (rewardIndex < 0)
            {
                SetStatus("No spin rewards are available.");
                RefreshControls();
                return -1;
            }
            return rewardIndex;
        }

        private void StartSpin(int rewardIndex)
        {
            _spinning = true;
            SetStatus("Good luck!");
            RefreshControls();
            _spinRoutine = StartCoroutine(SpinRoutine(rewardIndex));
        }

        private int ChooseRewardIndex()
        {
            float totalWeight = 0f;
            for (int i = 0; i < rewards.Length; i++)
            {
                var option = rewards[i];
                if (CanBeWon(option)) totalWeight += Mathf.Max(0f, option.weight);
            }
            if (totalWeight <= 0f) return -1;

            float value = UnityEngine.Random.value * totalWeight;
            for (int i = 0; i < rewards.Length; i++)
            {
                var option = rewards[i];
                if (!CanBeWon(option)) continue;
                value -= Mathf.Max(0f, option.weight);
                if (value <= 0f) return i;
            }

            for (int i = rewards.Length - 1; i >= 0; i--)
                if (CanBeWon(rewards[i]) && rewards[i].weight > 0f) return i;
            return -1;
        }

        private static bool CanBeWon(RewardOption option)
        {
            return option != null && option.available && option.weight > 0f && option.type != RewardType.NoAds24Hours;
        }

        private IEnumerator SpinRoutine(int rewardIndex)
        {
            float startAngle = wheel.localEulerAngles.z;
            Transform rewardSlot = rewardIcons != null && rewardIndex < rewardIcons.Length && rewardIcons[rewardIndex] != null
                ? rewardIcons[rewardIndex].transform.parent
                : null;
            Vector3 slotPosition = rewardSlot != null ? rewardSlot.localPosition : Vector3.right;
            float slotAngle = Mathf.Atan2(slotPosition.y, slotPosition.x) * Mathf.Rad2Deg;
            const float pointerAngle = 90f;
            float alignedDelta = Mathf.Repeat(pointerAngle - slotAngle - Mathf.Repeat(startAngle, 360f), 360f);
            int turns = UnityEngine.Random.Range(Mathf.Max(1, minimumFullRotations), Mathf.Max(minimumFullRotations, maximumFullRotations) + 1);
            float endAngle = startAngle + turns * 360f + alignedDelta;
            float elapsed = 0f;
            float duration = Mathf.Max(0.5f, spinDuration);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 4f);
                wheel.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(startAngle, endAngle, eased));
                yield return null;
            }

            wheel.localRotation = Quaternion.Euler(0f, 0f, endAngle);
            var won = rewards[rewardIndex];
            string result = Award(won);
            SetStatus("You won: " + result);
            _spinning = false;
            _spinRoutine = null;
            RefreshMainMenuCurrencies();
            RefreshControls();
        }

        private string Award(RewardOption reward)
        {
            switch (reward.type)
            {
                case RewardType.NewCar:
                    var catalog = Resources.Load<CarCatalog>("CarCatalog");
                    var locked = new List<CarCatalog.Entry>();
                    if (catalog != null)
                        for (int i = 0; i < catalog.Count; i++)
                            if (!GarageProgress.IsUnlocked(catalog, i) && catalog.Get(i) != null)
                                locked.Add(catalog.Get(i));
                    if (locked.Count > 0)
                    {
                        var car = locked[UnityEngine.Random.Range(0, locked.Count)];
                        GarageProgress.Unlock(car);
                        return "a new car — " + car.displayName;
                    }
                    GemBank.Add(Mathf.Max(1, reward.gemAmount > 0 ? reward.gemAmount : 100));
                    return "all cars are unlocked; Gems awarded instead";

                case RewardType.Gold:
                    GoldBank.Add(reward.goldAmount);
                    return "+" + reward.goldAmount + " Gold";

                case RewardType.Gems:
                    GemBank.Add(reward.gemAmount);
                    return "+" + reward.gemAmount + " Gems";

                case RewardType.Fuel:
                    FuelBank.Add(reward.fuelAmount);
                    return "+" + reward.fuelAmount + " Fuel";

                case RewardType.GoldAndGems:
                    GoldBank.Add(reward.goldAmount);
                    GemBank.Add(reward.gemAmount);
                    return "+" + reward.goldAmount + " Gold and +" + reward.gemAmount + " Gems";

                case RewardType.Time:
                    TimeBonusBank.Add(reward.timeSeconds);
                    return "+" + reward.timeSeconds + " seconds for a timed level";

                case RewardType.NoAds24Hours:
                default:
                    // This slice is intentionally never selectable. Keep the guard as a second safety check.
                    return "reward unavailable";
            }
        }

        private void RefreshWheel()
        {
            int count = rewards != null ? rewards.Length : 0;
            for (int i = 0; i < count; i++)
            {
                var option = rewards[i];
                if (rewardIcons != null && i < rewardIcons.Length && rewardIcons[i] != null)
                {
                    var icon = rewardIcons[i];
                    // An empty reward icon slot must remain editable/active in the Inspector.
                    // Only override its sprite when a reward sprite was explicitly assigned.
                    if (option != null && option.icon != null)
                    {
                        icon.sprite = option.icon;
                        icon.color = Color.white;
                    }
                    icon.enabled = true;
                    icon.preserveAspect = true;
                    if (icon.sprite == null) icon.color = new Color(1f, 1f, 1f, 0f);
                }
                if (rewardLabels != null && i < rewardLabels.Length && rewardLabels[i] != null)
                    rewardLabels[i].text = option != null ? option.label : string.Empty;
            }
            if (spinButtonText != null) spinButtonText.text = "SPIN";
            if (freeSpinButtonText != null) freeSpinButtonText.text = "AD SPIN";
        }

        private void RefreshControls()
        {
            if (spinButton != null) spinButton.interactable = !_spinning && IsCooldownReady(RegularSpinReadyKey);
            if (freeSpinButton != null) freeSpinButton.interactable = !_spinning && IsCooldownReady(AdSpinReadyKey);
            if (spinButtonText != null)
            {
                int remaining = CooldownSecondsRemaining(RegularSpinReadyKey);
                spinButtonText.text = remaining > 0 ? "SPIN " + FormatCooldown(remaining) : "SPIN";
            }
            if (freeSpinButtonText != null)
            {
                int remaining = CooldownSecondsRemaining(AdSpinReadyKey);
                freeSpinButtonText.text = remaining > 0 ? "AD SPIN " + FormatCooldown(remaining) : "AD SPIN";
            }
            if (closeButton != null) closeButton.interactable = !_spinning;
            if (walletText != null) walletText.text = "GOLD  " + GoldBank.Gold.ToString("N0") + "     GEMS  " + GemBank.Gems + "     FUEL  " + FuelBank.Fuel;
        }

        private void SetStatus(string message)
        {
            if (statusText != null) statusText.text = message;
        }

        private void RefreshMainMenuCurrencies()
        {
            var menu = GetComponentInParent<MainMenuController>();
            if (menu == null) menu = FindFirstObjectByType<MainMenuController>();
            if (menu != null) menu.Refresh();
        }
    }
}
