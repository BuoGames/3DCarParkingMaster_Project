using UnityEngine;

namespace AracPark
{
    [RequireComponent(typeof(CarController))]
    public sealed class CarEngineAudio : MonoBehaviour
    {
        AudioSource _source;
        CarController _controller;
        bool _wasBraking;

        void Awake()
        {
            _controller = GetComponent<CarController>();
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0f;
            _source.dopplerLevel = 0f;
        }

        void Start()
        {
            if (GameAudio.Instance == null || GameAudio.Instance.EngineSound == null) return;
            _source.volume = 0.12f;
            GameAudio.Instance.StartEngineLoop(_source);
        }

        void Update()
        {
            if (_source == null || _controller == null) return;
            if (_source.clip == null) return;
            float speed = Mathf.Clamp01(_controller.SpeedKmh / 90f);
            float throttle = Mathf.Abs(_controller.ThrottleInput);
            float signedThrottle = _controller.ThrottleInput;
            bool braking = (_controller.ForwardSpeed > 0.5f && signedThrottle < -0.05f) ||
                           (_controller.ForwardSpeed < -0.5f && signedThrottle > 0.05f);
            if (braking && !_wasBraking && GameAudio.Instance != null) GameAudio.Instance.PlayBrake();
            _wasBraking = braking;
            _source.pitch = Mathf.Lerp(0.72f, 1.7f, Mathf.Clamp01(speed * 0.7f + throttle * 0.3f));
            float effectsVolume = GameAudio.Instance != null ? GameAudio.Instance.EffectsVolume : 0.65f;
            _source.volume = Mathf.Lerp(0.08f, 0.3f, Mathf.Clamp01(speed * 0.55f + throttle * 0.45f)) * effectsVolume;
            if (Time.timeScale <= 0f) _source.volume = 0f; // duraklatınca motor sussun
        }
    }
}
