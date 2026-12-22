using UnityEngine;

namespace AracPark
{
    /// <summary>Araç arkasından çıkan egzoz dumanı. Yoğunluk gaz girişine göre değişir.</summary>
    public class CarExhaust : MonoBehaviour
    {
        [Tooltip("Araç fiziği. Boş bırakırsan üst objede otomatik aranır.")]
        [SerializeField] private CarController car;
        [Tooltip("Egzoz dumanı partikülü. Boşsa bu objedeki ParticleSystem kullanılır.")]
        [SerializeField] private ParticleSystem smoke;
        [Tooltip("Gaz yokken (rölanti) duman yoğunluğu.")]
        [SerializeField] private float idleRate = 6f;
        [Tooltip("Tam gazda duman yoğunluğu.")]
        [SerializeField] private float gasRate = 45f;
        [Tooltip("Yoğunluk değişim yumuşaması. Büyük = daha ani tepki.")]
        [SerializeField] private float smooth = 8f;

        private ParticleSystem.EmissionModule _em;
        private float _rate;

        public void Setup(CarController c, ParticleSystem ps) { car = c; smoke = ps; }

        private void Awake()
        {
            if (car == null) car = GetComponentInParent<CarController>();
            if (smoke == null) smoke = GetComponent<ParticleSystem>();
            if (smoke != null) _em = smoke.emission;
        }

        private void Update()
        {
            if (smoke == null) return;
            float gas = car != null ? Mathf.Clamp01(Mathf.Abs(car.ThrottleInput)) : 0f;
            float target = Mathf.Lerp(idleRate, gasRate, gas);
            _rate = Mathf.Lerp(_rate, target, Time.deltaTime * smooth);
            _em.rateOverTime = _rate;
        }
    }
}
