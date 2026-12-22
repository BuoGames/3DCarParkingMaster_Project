using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Park hedefi (trigger kutu). Araç içine girip HİZALI ve DURMUŞ halde 'holdTime' kadar
    /// beklerse kazanılır. İleri ya da geri park kabul edilir.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ParkingSpot : MonoBehaviour
    {
        [Tooltip("Araç bu kadar saniye düzgün park halde kalırsa kazanılır.")]
        [SerializeField] private float holdTime = 0.65f;
        [Tooltip("'Durmuş' sayılmak için en yüksek hız (m/s).")]
        [SerializeField] private float maxSpeed = 0.65f;
        [Tooltip("Yön uyumu toleransı (derece). İleri/geri park için 180° de kabul edilir.")]
        [SerializeField] private float angleTolerance = 35f;
        [Tooltip("Araç pivotu hedefin merkezinde olmasa da park etmeyi kabul etmek için alan çevresine eklenen pay.")]
        [SerializeField] private float centerPadding = 0.4f;
        [SerializeField] private ParkingTaskType taskType = ParkingTaskType.AnyDirection;

        private BoxCollider _box;
        private float _timer;

        private void Awake()
        {
            _box = GetComponent<BoxCollider>();
            _box.isTrigger = true;
        }

        public void Configure(ParkingTaskType task)
        {
            taskType = task;
            if (taskType == ParkingTaskType.Precision)
            {
                angleTolerance = 12f;
                centerPadding = 0.12f;
                maxSpeed = 0.3f;
                holdTime = 1.25f;
            }
        }

        private void OnTriggerStay(Collider other)
        {
            var car = other.GetComponentInParent<CarController>();
            if (car == null || !car.enabled) return; // trafik/park araçlarında CarController kapalıdır
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) { _timer = 0f; return; }

            var body = car.GetComponent<Rigidbody>();
            bool stopped = body != null
                ? body.linearVelocity.magnitude <= maxSpeed
                : Mathf.Abs(car.ForwardSpeed) <= maxSpeed;

            float directionDot = Vector3.Dot(Flat(car.transform.forward), Flat(transform.forward));
            float minDot = Mathf.Cos(angleTolerance * Mathf.Deg2Rad);
            bool aligned = taskType switch
            {
                ParkingTaskType.ForwardOnly => directionDot >= minDot,
                ParkingTaskType.ReverseOnly => directionDot <= -minDot,
                _ => Mathf.Abs(directionDot) >= minDot // normal/hassas park iki yönde de kabul edilir
            };
            bool collisionRuleMet = taskType != ParkingTaskType.NoCollision || GameManager.Instance.CollisionCount == 0;

            bool inside = CenterInside(car);

            if (stopped && aligned && inside && collisionRuleMet)
            {
                _timer += Time.deltaTime;
                if (_timer >= holdTime) GameManager.Instance.Win();
            }
            else _timer = 0f;
        }

        private void OnTriggerExit(Collider other)
        {
            var car = other.GetComponentInParent<CarController>();
            if (car != null && car.enabled) _timer = 0f;
        }

        private Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward; }

        private bool CenterInside(CarController car)
        {
            // Araç kökü bazı prefab'larda modelin merkezi değildir. Collider
            // sınırlarının merkezini ölçmek, görünür aracın park alanındaki
            // gerçek konumunu değerlendirir.
            bool hasBounds = false;
            Bounds carBounds = new Bounds(car.transform.position, Vector3.zero);
            foreach (var collider in car.GetComponentsInChildren<Collider>())
            {
                if (collider == null || collider.isTrigger) continue;
                if (!hasBounds) { carBounds = collider.bounds; hasBounds = true; }
                else carBounds.Encapsulate(collider.bounds);
            }

            Vector3 worldCenter = hasBounds ? carBounds.center : car.transform.position;
            Vector3 local = transform.InverseTransformPoint(worldCenter) - _box.center;
            float halfX = _box.size.x * 0.5f + centerPadding;
            float halfZ = _box.size.z * 0.5f + centerPadding;
            return Mathf.Abs(local.x) <= halfX && Mathf.Abs(local.z) <= halfZ;
        }

        private void OnDrawGizmos()
        {
            var b = GetComponent<BoxCollider>();
            if (b == null) return;
            Gizmos.color = new Color(0.2f, 0.9f, 0.3f, 0.35f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(b.center, b.size);
        }
    }
}
