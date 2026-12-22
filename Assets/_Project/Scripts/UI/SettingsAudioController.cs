using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace AracPark
{
    /// <summary>Connects the Settings panel's music and sound rows to the persistent audio manager.</summary>
    public sealed class SettingsAudioController : MonoBehaviour
    {
        [SerializeField] Button soundButton;
        [SerializeField] Button musicButton;
        [SerializeField] Button hapticButton;
        [SerializeField] Button privacyButton;
        [SerializeField] Image soundButtonImage;
        [SerializeField] Image musicButtonImage;
        [SerializeField] Image hapticButtonImage;
        [SerializeField] TMP_Text soundStateText;
        [SerializeField] TMP_Text musicStateText;
        [SerializeField] TMP_Text hapticStateText;
        [SerializeField] string privacyPolicyUrl = "https://buogames.github.io/3DCarParking-Master/privacy-policy-carparking.html";

        const string HapticsEnabledKey = "AracPark.Settings.HapticsEnabled";
        bool _hapticsEnabled;

        static readonly Color EnabledTint = Color.white;
        static readonly Color DisabledTint = new Color(0.48f, 0.52f, 0.58f, 1f);

        void OnEnable()
        {
            ResolveReferences();
            if (soundButton != null) { soundButton.onClick.RemoveListener(ToggleSound); soundButton.onClick.AddListener(ToggleSound); }
            if (musicButton != null) { musicButton.onClick.RemoveListener(ToggleMusic); musicButton.onClick.AddListener(ToggleMusic); }
            if (hapticButton != null) { hapticButton.onClick.RemoveListener(ToggleHaptics); hapticButton.onClick.AddListener(ToggleHaptics); }
            if (privacyButton != null) { privacyButton.onClick.RemoveListener(OpenPrivacyPolicy); privacyButton.onClick.AddListener(OpenPrivacyPolicy); }
            _hapticsEnabled = PlayerPrefs.GetInt(HapticsEnabledKey, 1) == 1;
            UIAnimKit.AnimHooks.HapticsEnabled = _hapticsEnabled;
            Refresh();
        }

        void OnDisable()
        {
            if (soundButton != null) soundButton.onClick.RemoveListener(ToggleSound);
            if (musicButton != null) musicButton.onClick.RemoveListener(ToggleMusic);
            if (hapticButton != null) hapticButton.onClick.RemoveListener(ToggleHaptics);
            if (privacyButton != null) privacyButton.onClick.RemoveListener(OpenPrivacyPolicy);
        }

        void ResolveReferences()
        {
            if (soundButton == null)
            {
                var row = transform.Find("Row_Sound_Bg/Btn_Sound");
                if (row != null) soundButton = row.GetComponent<Button>();
            }
            if (musicButton == null)
            {
                var row = transform.Find("Row_Music_Bg/Btn_Music");
                if (row != null) musicButton = row.GetComponent<Button>();
            }
            if (hapticButton == null)
            {
                var row = transform.Find("Row_Haptic_Bg/Btn_Haptic");
                if (row != null) hapticButton = row.GetComponent<Button>();
            }
            if (privacyButton == null)
            {
                var button = transform.Find("Btn_Privacy");
                if (button != null) privacyButton = button.GetComponent<Button>();
            }
            if (soundButtonImage == null && soundButton != null) soundButtonImage = soundButton.targetGraphic as Image;
            if (musicButtonImage == null && musicButton != null) musicButtonImage = musicButton.targetGraphic as Image;
            if (hapticButtonImage == null && hapticButton != null) hapticButtonImage = hapticButton.targetGraphic as Image;
            if (soundStateText == null)
                soundStateText = transform.Find("Row_Sound_Bg/Btn_Sound/Label")?.GetComponent<TMP_Text>();
            if (musicStateText == null)
                musicStateText = transform.Find("Row_Music_Bg/Btn_Music/Label")?.GetComponent<TMP_Text>();
            if (hapticStateText == null)
                hapticStateText = transform.Find("Row_Haptic_Bg/Btn_Haptic/Label")?.GetComponent<TMP_Text>();
        }

        public void ToggleSound()
        {
            if (GameAudio.Instance == null) return;
            GameAudio.Instance.SetEffectsEnabled(!GameAudio.Instance.EffectsEnabled);
            Refresh();
        }

        public void ToggleMusic()
        {
            if (GameAudio.Instance == null) return;
            GameAudio.Instance.SetMusicEnabled(!GameAudio.Instance.MusicEnabled);
            Refresh();
        }

        public void ToggleHaptics()
        {
            _hapticsEnabled = !_hapticsEnabled;
            UIAnimKit.AnimHooks.HapticsEnabled = _hapticsEnabled;
            PlayerPrefs.SetInt(HapticsEnabledKey, _hapticsEnabled ? 1 : 0);
            PlayerPrefs.Save();
            Refresh();
        }

        public void OpenPrivacyPolicy()
        {
            AdMobMediationManager.ShowPrivacyOptionsOr(OpenPrivacyPolicyFallback);
        }

        void OpenPrivacyPolicyFallback()
        {
            if (!string.IsNullOrWhiteSpace(privacyPolicyUrl)) Application.OpenURL(privacyPolicyUrl);
        }

        void Refresh()
        {
            if (hapticButtonImage != null) hapticButtonImage.color = _hapticsEnabled ? EnabledTint : DisabledTint;
            if (hapticStateText != null) hapticStateText.text = _hapticsEnabled ? "ON" : "OFF";
            if (GameAudio.Instance == null) return;
            bool soundOn = GameAudio.Instance.EffectsEnabled;
            bool musicOn = GameAudio.Instance.MusicEnabled;
            if (soundButtonImage != null) soundButtonImage.color = soundOn ? EnabledTint : DisabledTint;
            if (musicButtonImage != null) musicButtonImage.color = musicOn ? EnabledTint : DisabledTint;
            if (soundStateText != null) soundStateText.text = soundOn ? "ON" : "OFF";
            if (musicStateText != null) musicStateText.text = musicOn ? "ON" : "OFF";
        }
    }
}
