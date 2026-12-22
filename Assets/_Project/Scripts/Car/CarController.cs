using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Arcade araç fiziği + BİSİKLET (Ackermann) direksiyon modeli.
    /// Araç, ön tekerlek açısına / hıza / dingil mesafesine göre yay çizerek döner.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour
    {
        [Header("Referanslar")]
        [Tooltip("Girdi kaynağı (gaz/direksiyon). Boş bırakırsan aynı objedeki CarInput otomatik bulunur.")]
        [SerializeField] private CarInput input;

        [Header("Hız (m/s)")]
        [Tooltip("İleri azami hız (m/s). Kabaca x3.6 = km/s. Park için 6-9 iyi.")]
        [SerializeField] private float maxSpeed = 8f;
        [Tooltip("Geri azami hız (m/s). Genelde ileri hızın yarısı kadar.")]
        [SerializeField] private float maxReverseSpeed = 4f;
        [Tooltip("Gaz gücü. Büyük = daha hızlı hızlanır (daha çevik his).")]
        [SerializeField] private float acceleration = 14f;
        [Tooltip("Fren gücü. Hareket yönünün tersine basınca devreye girer.")]
        [SerializeField] private float brakeDeceleration = 26f;

        [Header("Direksiyon (bisiklet modeli)")]
        [Tooltip("Ön tekerleğin azami açısı (derece). BÜYÜK = daha keskin döner.")]
        [SerializeField] private float maxSteerAngle = 30f;
        [Tooltip("Azami hıza yaklaşırken direksiyon açısının düşeceği değer. Yüksek hızda ani savrulmayı azaltır.")]
        [SerializeField] private float highSpeedSteerAngle = 12f;
        [Tooltip("Ön-arka aks arası mesafe (metre). KÜÇÜK = daha dar/keskin döner.")]
        [SerializeField] private float wheelBase = 2.1f;
        [Tooltip("Direksiyonun hedef açıya ulaşma hızı (derece/sn). Büyük = daha ani.")]
        [SerializeField] private float steerSpeed = 140f;
        [Tooltip("Direksiyon bırakılınca tekerleklerin merkeze dönüş hızı (derece/sn).")]
        [SerializeField] private float steerReturnSpeed = 240f;

        [Header("Tutuş")]
        [Tooltip("Yol tutuşu katsayısı. BÜYÜK = daha çok tutar (az kayar), KÜÇÜK = daha çok drift. ~12 dengeli.")]
        [SerializeField] private float grip = 12f;
        [Tooltip("Gaz yokken yavaşlama (sürtünme hissi). Büyük = çabuk durur, küçük = coast eder.")]
        [SerializeField] private float rollingResistance = 1.2f;

        private Rigidbody _rb;
        private float _steerAngle; // o anki ön tekerlek açısı (derece)
        private float _fuelPowerMultiplier = 1f;

        public float ForwardSpeed { get; private set; }
        public float SpeedKmh => Mathf.Abs(ForwardSpeed) * 3.6f;
        public float MaxSpeedKmh => maxSpeed * 3.6f; // göstergeyi ölçeklemek için (fiziksel max)
        public float CurrentSteerAngle => _steerAngle; // tekerlek görseli bunu kullanır
        public float ThrottleInput => input != null ? input.Throttle : 0f;
        public float LateralSpeed { get; private set; } // yanal kayma (iz efekti için)

        public void SetFuelPowerMultiplier(float multiplier) => _fuelPowerMultiplier = Mathf.Clamp(multiplier, 0f, 1f);

        private void Reset()
        {
            var rb = GetComponent<Rigidbody>();
            rb.mass = 1200f;
            rb.linearDamping = 0f;
            rb.angularDamping = 4f;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (input == null) input = GetComponent<CarInput>();
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.Discrete; // speculative temas titremesini kaldır
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            // ARCADE: PhysX sürtünmesi bizim grip'imizle çakışıp driftte titremeye yol açıyor.
            // Aracın çarpışıcılarını sürtünmesiz yap -> yanal direnci tamamen ApplyGrip yönetir, titreme biter.
            var mat = new PhysicsMaterial("CarArcade")
            {
                dynamicFriction = 0f, staticFriction = 0f, bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            foreach (var col in GetComponentsInChildren<Collider>())
                if (col != null && !col.isTrigger) col.sharedMaterial = mat;
        }

        private Vector3 FlatForward()
        {
            Vector3 f = transform.forward; f.y = 0f;
            return f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
        }

        private Vector3 FlatRight()
        {
            Vector3 r = transform.right; r.y = 0f;
            return r.sqrMagnitude > 0.0001f ? r.normalized : Vector3.right;
        }

        private void FixedUpdate()
        {
            float throttle = input != null ? input.Throttle : 0f;
            float steer    = input != null ? input.Steer : 0f;

            Vector3 fwd = FlatForward();
            ForwardSpeed = Vector3.Dot(_rb.linearVelocity, fwd);

            HandleThrottle(throttle, fwd);
            HandleSteering(steer);
            ApplyGrip();
        }

        private void HandleThrottle(float throttle, Vector3 fwd)
        {
            if (Mathf.Abs(throttle) > 0.01f)
            {
                bool braking = (ForwardSpeed > 0.5f && throttle < 0f) ||
                               (ForwardSpeed < -0.5f && throttle > 0f);
                float power = braking ? brakeDeceleration : acceleration * _fuelPowerMultiplier;
                _rb.AddForce(fwd * (throttle * power), ForceMode.Acceleration);
            }
            else
            {
                _rb.AddForce(fwd * (-ForwardSpeed * rollingResistance), ForceMode.Acceleration);
            }

            float max = (ForwardSpeed >= 0f ? maxSpeed : maxReverseSpeed) * _fuelPowerMultiplier;
            if (Mathf.Abs(ForwardSpeed) > max)
            {
                Vector3 rest = _rb.linearVelocity - fwd * ForwardSpeed;
                _rb.linearVelocity = rest + fwd * (Mathf.Sign(ForwardSpeed) * max);
            }
        }

        private void HandleSteering(float steer)
        {
            float speed01 = Mathf.InverseLerp(0.5f, Mathf.Max(0.6f, maxSpeed), Mathf.Abs(ForwardSpeed));
            float steerLimit = Mathf.Lerp(maxSteerAngle, Mathf.Min(maxSteerAngle, highSpeedSteerAngle), speed01);
            float target = Mathf.Clamp(steer, -1f, 1f) * steerLimit;

            // Girdi yön değiştirirken de aynı tepki hızını kullan; böylece aynı input
            // her hızda ve her yönde benzer sürede direksiyonu hedef açıya taşır.
            bool returningToCenter = Mathf.Abs(steer) < 0.05f;
            float rate = returningToCenter ? steerReturnSpeed * 0.65f : steerSpeed * 0.7f;
            _steerAngle = Mathf.MoveTowards(_steerAngle, target, rate * Time.fixedDeltaTime);

            if (Mathf.Abs(ForwardSpeed) > 0.05f && Mathf.Abs(_steerAngle) > 0.01f)
            {
                float yawRate = (ForwardSpeed / wheelBase) * Mathf.Tan(_steerAngle * Mathf.Deg2Rad);
                float yawDeg = yawRate * Mathf.Rad2Deg * Time.fixedDeltaTime;
                _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, yawDeg, 0f));
            }

            // MoveRotation'ın dinamik gövdede ürettiği parazit açısal hızı temizle -> yaw salınımı/arka titremesi biter
            _rb.angularVelocity = Vector3.zero;
        }

        private void ApplyGrip()
        {
            Vector3 right = FlatRight();
            float lat = Vector3.Dot(_rb.linearVelocity, right);
            LateralSpeed = lat;
            _rb.AddForce(right * (-lat * grip), ForceMode.Acceleration);
        }
    }
}
