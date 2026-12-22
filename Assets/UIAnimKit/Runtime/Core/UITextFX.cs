using TMPro;
using UnityEngine;

namespace UIAnimKit
{
    /// <summary>
    /// TextMeshPro için harf bazlı animasyonlar: Typewriter (daktilo), CharPop (harf harf zıplama), Wave (dalga).
    /// Not: CharPop ve Wave her frame mesh günceller; kısa metinlerde kullan.
    /// </summary>
    [AddComponentMenu("UIAnimKit/Text/UI Text FX")]
    [RequireComponent(typeof(TMP_Text))]
    public class UITextFX : MonoBehaviour, IAnimTickable
    {
        public enum Mode { Typewriter, CharPop, Wave }

        [SerializeField] Mode _mode = Mode.Typewriter;
        [SerializeField, Min(0f)] float _delay = 0f;
        [SerializeField, Min(1f), Tooltip("Typewriter ve CharPop: saniyede kaç harf.")] float _charsPerSecond = 30f;
        [SerializeField, Min(0.05f), Tooltip("CharPop: her harfin büyüme süresi.")] float _charDuration = 0.3f;

        [Header("Wave")]
        [SerializeField] float _waveHeight = 12f;
        [SerializeField] float _waveSpeed = 6f;
        [SerializeField, Tooltip("Harfler arası faz farkı.")] float _waveLength = 0.5f;

        [Header("Ses (Typewriter)")]
        [SerializeField] AudioClip _tickSound;
        [SerializeField, Min(1)] int _tickEvery = 2;
        [SerializeField, Range(0f, 1f)] float _volume = 0.5f;

        [Header("Davranış")]
        [SerializeField] bool _playOnEnable = true;
        [SerializeField] bool _ignoreTimeScale = true;

        TMP_Text _tmp;
        float _time;
        int _total, _shown;
        internal bool Running;
        internal bool InList;

        bool IAnimTickable.Running { get { return Running; } }
        bool IAnimTickable.InList { get { return InList; } set { InList = value; } }
        void IAnimTickable.Step(float dt, float unscaledDt) { Step(dt, unscaledDt); }

        void OnEnable() { if (_playOnEnable) Play(); }

        void OnDisable()
        {
            Running = false;
            if (_tmp != null) { _tmp.maxVisibleCharacters = 99999; _tmp.ForceMeshUpdate(); }
        }

        void OnDestroy() { Running = false; }

        public void Play()
        {
            if (!Application.isPlaying) return;
            if (_tmp == null) _tmp = GetComponent<TMP_Text>();
            _tmp.ForceMeshUpdate();
            _total = _tmp.textInfo.characterCount;
            _time = 0f;
            _shown = -1;

            if (_mode == Mode.Typewriter) _tmp.maxVisibleCharacters = 0;
            else _tmp.maxVisibleCharacters = 99999;

            Running = true;
            AnimRunner.Register(this);
        }

        void Step(float dt, float unscaledDt)
        {
            _time += _ignoreTimeScale ? unscaledDt : dt;
            float t = _time - _delay;

            switch (_mode)
            {
                case Mode.Typewriter:
                {
                    int n = t <= 0f ? 0 : Mathf.Min(_total, Mathf.FloorToInt(t * _charsPerSecond));
                    if (n != _shown)
                    {
                        _shown = n;
                        _tmp.maxVisibleCharacters = n;
                        if (_tickSound != null && n > 0 && n % _tickEvery == 0) AnimHooks.Sound(_tickSound, _volume);
                    }
                    if (n >= _total) { _tmp.maxVisibleCharacters = 99999; Running = false; }
                    break;
                }

                case Mode.CharPop:
                {
                    ApplyVertexFX(_time);
                    float end = _delay + _total / _charsPerSecond + _charDuration;
                    if (_time >= end) { _tmp.ForceMeshUpdate(); Running = false; }
                    break;
                }

                default: // Wave (sonsuz)
                    ApplyVertexFX(_time);
                    break;
            }
        }

        void ApplyVertexFX(float time)
        {
            _tmp.ForceMeshUpdate();
            TMP_TextInfo ti = _tmp.textInfo;
            int count = ti.characterCount;

            for (int i = 0; i < count; i++)
            {
                TMP_CharacterInfo ci = ti.characterInfo[i];
                if (!ci.isVisible) continue;

                Vector3[] v = ti.meshInfo[ci.materialReferenceIndex].vertices;
                int vi = ci.vertexIndex;
                Vector3 center = (v[vi] + v[vi + 2]) * 0.5f;

                float scale = 1f;
                Vector3 offset = Vector3.zero;
                if (_mode == Mode.Wave)
                {
                    offset.y = Mathf.Sin(time * _waveSpeed + i * _waveLength) * _waveHeight;
                }
                else
                {
                    float t = Mathf.Clamp01((time - _delay - i / _charsPerSecond) / _charDuration);
                    scale = t <= 0f ? 0f : EaseFunctions.Evaluate(Ease.OutBack, t);
                }

                for (int k = 0; k < 4; k++)
                    v[vi + k] = center + (v[vi + k] - center) * scale + offset;
            }

            for (int m = 0; m < ti.meshInfo.Length; m++)
            {
                ti.meshInfo[m].mesh.vertices = ti.meshInfo[m].vertices;
                _tmp.UpdateGeometry(ti.meshInfo[m].mesh, m);
            }
        }
    }
}
