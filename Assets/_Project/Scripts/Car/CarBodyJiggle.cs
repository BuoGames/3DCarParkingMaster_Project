using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Araç gövdesine "juice" katar: fiziğe DOKUNMADAN sadece görsel gövdeyi sallar.
    /// - Gaz verince burun hafif kalkar, frende dalar (squat/dive)
    /// - Dönüşte yana yatar (lean)
    /// - İlerlerken/rölantide hafif titreşim
    /// - Dururken yaylanarak oturur
    /// "Visual" alanına sallanmasını istediğin gövde/model transform'unu koy (fizik kökü DEĞİL).
    /// </summary>
    public class CarBodyJiggle : MonoBehaviour
    {
        [Tooltip("Araç fiziği. Boşsa üst objede aranır.")]
        [SerializeField] private CarController car;
        [Tooltip("Sallanacak görsel gövde/model. Boşsa 'Body' adlı child ya da bu obje kullanılır.")]
        [SerializeField] private Transform visual;

        [Header("Eğim (hız/dönüşe tepki)")]
        [Tooltip("Hızlanma/frende öne-arkaya yatma miktarı (derece).")]
        [SerializeField] private float accelPitch = 2.5f;
        [Tooltip("Pitch için üst sınır (derece).")]
        [SerializeField] private float maxPitch = 6f;
        [Tooltip("Dönüşte yana yatma miktarı (derece).")]
        [SerializeField] private float turnRoll = 5f;
        [Tooltip("Eğim yaylanma yumuşaması. Büyük = daha ani oturur.")]
        [SerializeField] private float tiltSmooth = 8f;

        [Header("Titreşim (rölanti/hareket)")]
        [Tooltip("Dikey hafif sıçrama miktarı (metre).")]
        [SerializeField] private float idleBob = 0.015f;
        [Tooltip("Açısal hafif titreme (derece).")]
        [SerializeField] private float idleShake = 0.25f;
        [Tooltip("Titreşim frekansı (Hz benzeri).")]
        [SerializeField] private float idleFreq = 22f;

        private Vector3 _basePos;
        private Quaternion _baseRot;
        private float _prevSpeed;
        private float _pitch, _roll;

        public void Setup(CarController c, Transform v) { car = c; visual = v; }

        private void Awake()
        {
            if (car == null) car = GetComponentInParent<CarController>();
            if (visual == null)
            {
                var b = transform.Find("Body");
                visual = b != null ? b : transform;
            }
            _basePos = visual.localPosition;
            _baseRot = visual.localRotation;
        }

        private void Update()
        {
            if (visual == null) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);

            float speed = car != null ? car.ForwardSpeed : 0f;
            float accel = (speed - _prevSpeed) / dt;
            _prevSpeed = speed;

            // Hızlanınca burun yukarı (negatif pitch), frende dalar
            float targetPitch = Mathf.Clamp(-accel * accelPitch, -maxPitch, maxPitch);

            // Dönüşte yana yatma: tekerlek açısı x hız (dururken yatmaz)
            float steer = car != null ? car.CurrentSteerAngle : 0f;
            float turnFactor = Mathf.Clamp(steer / 30f, -1f, 1f) * Mathf.Clamp01(Mathf.Abs(speed) / 5f);
            float targetRoll = -turnFactor * turnRoll;

            _pitch = Mathf.Lerp(_pitch, targetPitch, dt * tiltSmooth);
            _roll = Mathf.Lerp(_roll, targetRoll, dt * tiltSmooth);

            // Titreşim: hız arttıkça biraz artar, dururken bile hafif tüter (motor)
            float amt = Mathf.Clamp01(0.35f + Mathf.Abs(speed) / 8f);
            float t = Time.time * idleFreq;
            float bob = Mathf.Sin(t) * idleBob * amt;
            float shake = Mathf.Sin(t * 1.3f) * idleShake * amt;

            visual.localPosition = _basePos + new Vector3(0f, bob, 0f);
            visual.localRotation = _baseRot * Quaternion.Euler(_pitch + shake, 0f, _roll);
        }
    }
}
