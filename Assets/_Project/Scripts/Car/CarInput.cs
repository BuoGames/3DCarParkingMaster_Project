using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Aracın girdisini tek yerde toplar (klavye + UI). CarController buradan okur.
    ///   Throttle: +1 gaz ileri ... -1 fren/geri   |   Steer: -1 sol ... +1 sağ
    /// </summary>
    public class CarInput : MonoBehaviour
    {
        public float Throttle { get; private set; }
        public float Steer { get; private set; }

        /// <summary>Aktif aracin girdisi; UI bunu hedefler.</summary>
        public static CarInput GetActive()
        {
            var cam = CameraTarget.Active;
            return cam != null ? cam.GetComponent<CarInput>() : null;
        }

        [Header("Editörde klavye ile test")]
        [Tooltip("Açıkken WASD / ok tuşlarıyla sürebilirsin. Telefonda etkisi yoktur.")]
        [SerializeField] private bool enableKeyboard = true;

        private bool _gas, _brake, _left, _right;   // buton modu
        private float _uiThrottle, _uiSteer;         // direksiyon/pedal modu (-1..1)

        // UI buton modu: OnPointerDown'da true, OnPointerUp'ta false gönder
        public void SetGas(bool pressed)   => _gas = pressed;
        public void SetBrake(bool pressed) => _brake = pressed;
        public void SetLeft(bool pressed)  => _left = pressed;
        public void SetRight(bool pressed) => _right = pressed;

        // UI direksiyon/pedal modu: sürekli -1..1 değer gönder
        public void SetSteerAxis(float value)    => _uiSteer = Mathf.Clamp(value, -1f, 1f);
        public void SetThrottleAxis(float value) => _uiThrottle = Mathf.Clamp(value, -1f, 1f);

        private void Update()
        {
            // Yalnızca aktif oyuncu aracı girdi okur; sahnedeki diğer araçlar hareket etmez
            var active = CameraTarget.Active;
            if (active != null && active.gameObject != gameObject)
            {
                Throttle = 0f;
                Steer = 0f;
                return;
            }

            float t = 0f, s = 0f;

            if (enableKeyboard)
            {
                t += Input.GetAxisRaw("Vertical");
                s += Input.GetAxisRaw("Horizontal");
            }

            if (_gas)   t += 1f;
            if (_brake) t -= 1f;
            if (_right) s += 1f;
            if (_left)  s -= 1f;

            t += _uiThrottle;
            s += _uiSteer;

            Throttle = Mathf.Clamp(t, -1f, 1f);
            Steer    = Mathf.Clamp(s, -1f, 1f);
        }
    }
}
