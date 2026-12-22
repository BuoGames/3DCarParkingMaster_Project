using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AracPark
{
    /// <summary>Shared game audio: music, UI feedback and lightweight arcade sound effects.</summary>
    public sealed class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        [Header("Inspector Volume Controls")]
        [Range(0f, 1f)] [SerializeField] float musicVolume = 0.28f;
        [Range(0f, 1f)] [SerializeField] float effectsVolume = 0.65f;
        [Header("Audio Clips (assign from Inspector)")]
        [SerializeField] AudioClip musicClip;
        [SerializeField] AudioClip buttonSound;
        [SerializeField] AudioClip engineSound;
        [SerializeField] AudioClip accidentSound;
        [SerializeField] AudioClip stationRefuelSound;
        [SerializeField] AudioClip brakeSound;
        [SerializeField] AudioClip selectSound;
        [SerializeField] AudioClip ambientSound;
        [SerializeField] AudioClip winSound;
        [SerializeField] AudioClip failSound;
        [SerializeField] AudioClip lowFuelSound;
        [SerializeField] AudioClip emptyFuelSound;
        AudioSource _music;
        AudioSource _ambient;
        AudioSource _refuel;   // istasyonda doldurma sesi (dongu)
        const int SfxPoolSize = 12;
        AudioSource[] _sfxPool;
        int _nextSfxSource;
        readonly HashSet<Button> _wiredButtons = new HashSet<Button>();
        float _nextButtonScan;
        bool _musicEnabled;
        bool _effectsEnabled;

        const string MusicEnabledKey = "AracPark.Audio.MusicEnabled";
        const string EffectsEnabledKey = "AracPark.Audio.EffectsEnabled";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var prefab = Resources.Load<GameAudio>("GameAudio");
            if (prefab != null) Instantiate(prefab.gameObject);
            else
            {
                var host = new GameObject("GameAudio");
                host.AddComponent<GameAudio>();
                Debug.LogWarning("GameAudio prefab was not found in Resources. Add Assets/Resources/GameAudio.prefab to edit audio levels in the Inspector.");
            }
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false; _music.loop = true; _music.spatialBlend = 0f; _music.volume = musicVolume;
            _ambient = gameObject.AddComponent<AudioSource>();
            _ambient.playOnAwake = false; _ambient.loop = true; _ambient.spatialBlend = 0f;
            _refuel = gameObject.AddComponent<AudioSource>();
            _refuel.playOnAwake = false; _refuel.loop = true; _refuel.spatialBlend = 0f;
            _sfxPool = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
            {
                _sfxPool[i] = gameObject.AddComponent<AudioSource>();
                _sfxPool[i].playOnAwake = false;
                _sfxPool[i].spatialBlend = 0f;
            }

            _musicEnabled = PlayerPrefs.GetInt(MusicEnabledKey, 1) == 1;
            _effectsEnabled = PlayerPrefs.GetInt(EffectsEnabledKey, 1) == 1;

            ApplyAudioState();
            if (musicClip != null) { _music.clip = musicClip; _music.Play(); }
            if (ambientSound != null) { _ambient.clip = ambientSound; _ambient.Play(); }
            SceneManager.sceneLoaded += OnSceneLoaded;
            WireButtons();
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => WireButtons();

        void Update()
        {
            if (Time.unscaledTime < _nextButtonScan) return;
            _nextButtonScan = Time.unscaledTime + 0.5f;
            WireButtons();
        }

        void WireButtons()
        {
            _wiredButtons.RemoveWhere(button => button == null);
            var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var button in buttons)
            {
                if (button == null || !_wiredButtons.Add(button)) continue;
                button.onClick.AddListener(PlayClick);
            }
        }

        public void PlayClick() => Play(buttonSound, 0.8f);
        public void PlayWin() => Play(winSound);
        public void PlayFail() => Play(failSound);
        public void PlayImpact() => Play(accidentSound, 0.85f);
        public void PlayFuelWarning(bool empty) => Play(empty ? emptyFuelSound : lowFuelSound);
        public void PlayBrake() => Play(brakeSound, 0.75f);
        public void PlaySelect() => Play(selectSound);
        public void PlayRefuelComplete() => Play(stationRefuelSound);

        /// <summary>
        /// Istasyonda yakit doldurma sesi. SADECE doldurma suresince calar (dongu),
        /// doldurma bitince/kesilince susar. Reklamla doldurmada KULLANILMAZ.
        /// </summary>
        public void SetRefuelLoop(bool on)
        {
            if (_refuel == null) return;

            if (on)
            {
                if (!_effectsEnabled || stationRefuelSound == null) return;
                if (_refuel.isPlaying && _refuel.clip == stationRefuelSound) return;
                _refuel.clip = stationRefuelSound;
                _refuel.volume = effectsVolume;
                _refuel.loop = true;
                _refuel.Play();
            }
            else if (_refuel.isPlaying) _refuel.Stop();
        }

        public AudioClip EngineSound => engineSound;
        public float EffectsVolume => _effectsEnabled ? effectsVolume : 0f;
        public bool MusicEnabled => _musicEnabled;
        public bool EffectsEnabled => _effectsEnabled;

        public void SetMusicEnabled(bool enabled)
        {
            _musicEnabled = enabled;
            PlayerPrefs.SetInt(MusicEnabledKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            ApplyAudioState();
        }

        public void SetEffectsEnabled(bool enabled)
        {
            _effectsEnabled = enabled;
            if (!enabled)
            {
                if (_sfxPool != null)
                    foreach (var source in _sfxPool) if (source != null) source.Stop();
                if (_refuel != null) _refuel.Stop();
            }
            PlayerPrefs.SetInt(EffectsEnabledKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            ApplyAudioState();
        }

        void ApplyAudioState()
        {
            if (_music != null) _music.volume = _musicEnabled ? musicVolume : 0f;
            if (_ambient != null) _ambient.volume = _effectsEnabled ? effectsVolume * 0.35f : 0f;
            if (_refuel != null) _refuel.volume = _effectsEnabled ? effectsVolume : 0f;
        }

        public void StartEngineLoop(AudioSource source)
        {
            if (source == null || engineSound == null) return;
            source.Stop();
            source.clip = engineSound;
            source.loop = true;
            source.Play();
        }

        void Play(AudioClip clip, float volume = 1f)
        {
            if (!_effectsEnabled || clip == null || _sfxPool == null) return;
            int slot = _nextSfxSource++ % _sfxPool.Length;
            var source = _sfxPool[slot];
            source.Stop();
            source.clip = clip;
            source.loop = false;
            source.volume = effectsVolume * Mathf.Clamp01(volume);
            source.Play();
        }

    }
}
