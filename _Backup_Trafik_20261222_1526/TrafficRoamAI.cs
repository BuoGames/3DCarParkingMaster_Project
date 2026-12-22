using System.Collections;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Belirli bir dikdörtgen alan içinde rastgele dolaşan trafik AI.
    /// Hareket prensibi TrafficPatrolAI ile aynıdır:
    ///   - Update'te transform üzerinden hareket
    ///   - Rigidbody kinematic + interpolation KAPALI
    ///   - Araç baktığı yöne ilerler (transform.forward)
    ///   - RotateTowards ile dönüş
    /// </summary>
    public class TrafficRoamAI : MonoBehaviour
    {
        [Header("Hareket")]
        [SerializeField] private float speed = 3f;
        [Tooltip("Hızlanma ve yavaşlamanın yumuşaklığı.")]
        [SerializeField] private float acceleration = 1.4f;
        [Tooltip("Dönüş hızı (derece/saniye)")]
        [SerializeField] private float turnSpeed = 180f;
        [Tooltip("Hedefe varış mesafesi")]
        [SerializeField] private float arrivalThreshold = 2f;

        [Header("Araçlardan kaçınma")]
        [Tooltip("Diğer roam araçlarına bu mesafeden yaklaşınca yönünü değiştirir.")]
        [SerializeField] private float avoidanceRadius = 5f;
        [Tooltip("Yakın araçlardan kaçınma yönünün gücü.")]
        [SerializeField] private float avoidanceStrength = 2f;

        [Tooltip("Bu kadar saniye ilerleyemezse baska bir hedefe yonelir.")]
        [SerializeField] private float deadlockTimeout = 4f;
        [Tooltip("Oyuncu carpip savurduktan sonra arac bu kadar saniyede toparlanir.")]
        [SerializeField] private float knockRecoverSeconds = 4f;

        [Header("Bekleme")]
        [SerializeField] private float minWait = 0.6f;
        [SerializeField] private float maxWait = 2.2f;
        [Tooltip("Ara sıra kısa mola verme aralığı (saniye).")]
        [SerializeField] private Vector2 pauseInterval = new Vector2(35f, 70f);
        [SerializeField] private Vector2 pauseDuration = new Vector2(1.2f, 3.5f);

        private Vector3 _areaCenter;
        private Vector3 _areaSize; // x = genişlik, z = derinlik
        private Vector3 _target;
        private bool _moving;
        private bool _waiting;
        private bool _pausing;
        private float _groundY;
        private Rigidbody _rb;
        private float _steerAngle;
        private TrafficRoamAI[] _nearbyCars = System.Array.Empty<TrafficRoamAI>();
        private float _nextNeighborRefresh;
        private float _currentSpeed;
        private float _nextPauseTime;
        private float _lastTargetDistance;
        private float _noProgressTime;
        private float _nextObstacleCheck;
        private float _reverseUntil;
        private float _obstacleWaitUntil;
        private int _obstacleManeuver; // 0: normal, 1: bekle, 2: geri git
        private TrafficAgentRegistry.Agent _agent;
        private float _blockedTime;
        private float _recoverAt;

        /// <summary>Ön tekerlekler için dönüş açısı (derece).</summary>
        public float SteerAngle => _steerAngle;
        /// <summary>Anlık hız (m/s).</summary>
        public float ForwardSpeed => _moving && !_waiting ? _currentSpeed : 0f;

        public void SetSpeedMultiplier(float mult) { speed *= mult; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            ConfigureRb();
        }

        private void OnEnable()
        {
            if (_agent == null) _agent = TrafficAgentRegistry.Register(transform);
        }

        private void OnDisable()
        {
            TrafficAgentRegistry.Unregister(_agent);
            _agent = null;
        }

        private void Start()
        {
            ConfigureRb();
            var cc = GetComponent<CarController>();
            if (cc != null) cc.enabled = false;
        }

        private void ConfigureRb()
        {
            if (_rb == null) return;
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.None;
        }

        /// <summary>Roam alanını ata ve hareketi başlat.</summary>
        public void SetArea(Vector3 center, Vector3 size)
        {
            _areaCenter = center;
            _areaSize = size;
            _groundY = transform.position.y;
            _currentSpeed = 0f;
            SchedulePause();
            PickNewTarget();
            FaceTarget();
            _moving = true;
            _waiting = false;
        }

        private void PickNewTarget()
        {
            // Alan içinde rastgele bir nokta seç
            float halfX = _areaSize.x * 0.5f;
            float halfZ = _areaSize.z * 0.5f;

            // Aracın şu anki pozisyonundan çok yakın nokta seçmeyi engelle
            Vector3 candidate;
            int attempts = 0;
            do
            {
                float rx = Random.Range(_areaCenter.x - halfX, _areaCenter.x + halfX);
                float rz = Random.Range(_areaCenter.z - halfZ, _areaCenter.z + halfZ);
                candidate = new Vector3(rx, _groundY, rz);
                attempts++;
            }
            while ((candidate - transform.position).sqrMagnitude < 9f && attempts < 20);

            _target = candidate;
        }

        private void FaceTarget()
        {
            Vector3 dir = _target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(dir.normalized);
        }

        private void Update()
        {
            // Oyuncu carpip savurduysa bir sure sonra toparlanip dolasmaya devam et.
            if (!_moving && _recoverAt > 0f && Time.time >= _recoverAt) RecoverFromKnock();

            if (!_moving || _waiting)
            {
                // Beklerken digerleri bizi DURAN arac olarak gorsun.
                if (_agent != null) _agent.Speed = 0f;
                _currentSpeed = 0f;
                return;
            }

            float dt = Time.deltaTime;
            Vector3 pos = transform.position;

            // Engel görünce önce durup bekle, sonra kısa süre düz geri git.
            if (_obstacleManeuver == 0 && Time.time >= _nextObstacleCheck && IsObstacleAhead())
            {
                _obstacleManeuver = 1;
                _obstacleWaitUntil = Time.time + Random.Range(0.3f, 0.7f);
                _currentSpeed = 0f;
            }
            if (_obstacleManeuver == 1)
            {
                if (Time.time < _obstacleWaitUntil) return;
                _obstacleManeuver = 2;
                _reverseUntil = Time.time + Random.Range(0.8f, 1.3f);
            }
            if (_obstacleManeuver == 2)
            {
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, speed * 0.55f, acceleration * dt);
                transform.position = pos - transform.forward * _currentSpeed * dt;
                if (Time.time >= _reverseUntil)
                {
                    _obstacleManeuver = 0;
                    _currentSpeed = 0f;
                    _nextObstacleCheck = Time.time + 2f;
                }
                return;
            }
            _nextObstacleCheck = Time.time + 0.2f;

            Vector3 toTarget = new Vector3(_target.x - pos.x, 0f, _target.z - pos.z);
            float dist = toTarget.magnitude;

            // Hedefe ulaştıysa yeni hedef seç
            if (dist < arrivalThreshold)
            {
                StartCoroutine(WaitAndPickNew());
                return;
            }

            // Hedefe yaklaşınca ve keskin dönüşlerde yavaşla.
            float turnAngle = Vector3.Angle(transform.forward, toTarget.normalized);
            float targetSpeed = _pausing ? 0f : speed * Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(120f, 15f, turnAngle));
            if (dist < 5f) targetSpeed *= Mathf.Clamp01(dist / 5f) * 0.65f + 0.35f;

            Vector3 dir = GetAvoidanceDirection(toTarget.normalized);

            // Ön tekerlek açısı (görsel)
            float angle = Vector3.SignedAngle(transform.forward, dir, Vector3.up);
            _steerAngle = Mathf.Clamp(angle, -35f, 35f);

            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            fwd.Normalize();

            // Onunde/yaninda arac varsa yavasla/dur (araclar birbirinin icinden gecmesin).
            if (_agent != null) _agent.Speed = _currentSpeed;
            float factor = TrafficAgentRegistry.SpeedFactor(_agent, fwd, Mathf.Max(targetSpeed, 0.1f), false);

            // Tikaniklik: ICINDEN GECMEZ, bir sure sonra baska hedefe yonelir.
            if (factor <= 0.001f)
            {
                _blockedTime += dt;
                if (_blockedTime > deadlockTimeout)
                {
                    _blockedTime = 0f;
                    _noProgressTime = 0f;
                    PickNewTarget();
                }
            }
            else _blockedTime = 0f;

            targetSpeed *= factor;

            _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, acceleration * dt);

            // Donus SADECE hareket ederken olur -> duran arac oldugu yerde donmez.
            // Donus miktari gercek hiza baglanir, boylece donus yaricapi tutarli kalir.
            Quaternion targetRot = Quaternion.LookRotation(dir);
            float turnScale = Mathf.Lerp(0.45f, 1f, Mathf.InverseLerp(150f, 20f, turnAngle));
            float moveScale = Mathf.Clamp01(_currentSpeed / Mathf.Max(0.01f, speed));
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * turnScale * moveScale * dt);

            // Araç baktığı yöne ilerler
            fwd = transform.forward;
            fwd.y = 0f;
            fwd.Normalize();
            transform.position = pos + fwd * _currentSpeed * dt;

            // Araç hedefe ilerleyemiyorsa (dar alanda dönüp kalma vb.) yeni hedefe geç.
            if (dist < _lastTargetDistance - 0.03f) _noProgressTime = 0f;
            else _noProgressTime += dt;
            _lastTargetDistance = dist;
            if (_noProgressTime > 5f)
            {
                _noProgressTime = 0f;
                PickNewTarget();
            }

            if (!_pausing && Time.time >= _nextPauseTime && _currentSpeed > 0.5f)
                StartCoroutine(PauseAndResume());
        }

        private bool IsObstacleAhead()
        {
            var colliders = GetComponentsInChildren<Collider>();
            bool hasBounds = false;
            Bounds bounds = new Bounds(transform.position, Vector3.zero);
            foreach (var col in colliders)
            {
                if (col == null || col.isTrigger) continue;
                if (!hasBounds) { bounds = col.bounds; hasBounds = true; }
                else bounds.Encapsulate(col.bounds);
            }

            float frontOffset = hasBounds ? Mathf.Max(0.8f, bounds.extents.z) : 1.8f;
            float radius = hasBounds ? Mathf.Clamp(bounds.extents.x * 0.45f, 0.45f, 0.9f) : 0.65f;
            Vector3 origin = transform.position + Vector3.up * (hasBounds ? bounds.center.y - transform.position.y : 0.6f)
                           + transform.forward * (frontOffset + radius * 0.25f);
            var hits = Physics.SphereCastAll(origin, radius, transform.forward, 3.5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform)) continue;
                return true;
            }
            return false;
        }

        private Vector3 GetAvoidanceDirection(Vector3 desiredDirection)
        {
            if (Time.time >= _nextNeighborRefresh)
            {
                _nearbyCars = FindObjectsByType<TrafficRoamAI>(FindObjectsSortMode.None);
                _nextNeighborRefresh = Time.time + 0.25f;
            }

            Vector3 avoid = Vector3.zero;
            float radius = Mathf.Max(0.1f, avoidanceRadius);
            float radiusSqr = radius * radius;
            foreach (var other in _nearbyCars)
            {
                if (other == null || other == this || !other.isActiveAndEnabled) continue;
                Vector3 away = transform.position - other.transform.position;
                away.y = 0f;
                float distanceSqr = away.sqrMagnitude;
                if (distanceSqr < 0.001f || distanceSqr >= radiusSqr) continue;

                float distance = Mathf.Sqrt(distanceSqr);
                // Yakın araç daha güçlü iter; böylece yan yana sıkışınca ayrılmaya çalışırlar.
                avoid += away / distance * (1f - distance / radius);
            }

            if (avoid.sqrMagnitude < 0.001f) return desiredDirection;
            Vector3 steered = desiredDirection + avoid.normalized * avoidanceStrength;
            steered.y = 0f;
            return steered.sqrMagnitude > 0.001f ? steered.normalized : desiredDirection;
        }

        private IEnumerator WaitAndPickNew()
        {
            _waiting = true;
            _steerAngle = 0f;
            _currentSpeed = 0f;
            yield return new WaitForSeconds(Random.Range(minWait, maxWait));
            PickNewTarget();
            _noProgressTime = 0f;
            SchedulePause();
            _waiting = false;
        }

        private IEnumerator PauseAndResume()
        {
            _pausing = true;
            _steerAngle = 0f;
            yield return new WaitUntil(() => _currentSpeed <= 0.05f || !isActiveAndEnabled);
            yield return new WaitForSeconds(Random.Range(pauseDuration.x, pauseDuration.y));
            _pausing = false;
            SchedulePause();
        }

        private void SchedulePause()
        {
            float min = Mathf.Max(1f, pauseInterval.x);
            float max = Mathf.Max(min, pauseInterval.y);
            _nextPauseTime = Time.time + Random.Range(min, max);
        }

        /// <summary>Knockable yapma — oyuncu çarpınca savrulsun.</summary>
        public void MakeKnockable(float mass, string obstacleLayer)
        {
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.mass = mass;
            _rb.interpolation = RigidbodyInterpolation.None;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var knock = gameObject.AddComponent<TrafficKnockHandler>();
            knock.Init(this, _rb, mass);

            int layer = LayerMask.NameToLayer(obstacleLayer);
            if (layer >= 0) SetLayerRecursive(transform, layer);
        }

        public void StopMoving()
        {
            _moving = false;
            _recoverAt = Time.time + Mathf.Max(0.5f, knockRecoverSeconds);
        }

        /// <summary>Savrulduktan sonra dogrulup dolasmaya geri doner.</summary>
        private void RecoverFromKnock()
        {
            _recoverAt = 0f;

            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.isKinematic = true;
                _rb.useGravity = false;
                _rb.interpolation = RigidbodyInterpolation.None;
            }

            Vector3 pos = transform.position;
            transform.position = new Vector3(pos.x, _groundY, pos.z);
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

            _currentSpeed = 0f;
            _blockedTime = 0f;
            _noProgressTime = 0f;
            _obstacleManeuver = 0;
            _waiting = false;
            _pausing = false;
            PickNewTarget();
            FaceTarget();
            _moving = true;

            var knock = GetComponent<TrafficKnockHandler>();
            if (knock != null) knock.ResetKnock();
        }

        private static void SetLayerRecursive(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayerRecursive(c, layer);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            // Roam alanını çiz
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.3f);
            Gizmos.DrawCube(new Vector3(_areaCenter.x, _groundY + 0.5f, _areaCenter.z),
                            new Vector3(_areaSize.x, 1f, _areaSize.z));
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
            Gizmos.DrawWireCube(new Vector3(_areaCenter.x, _groundY + 0.5f, _areaCenter.z),
                                new Vector3(_areaSize.x, 1f, _areaSize.z));

            // Hedef noktayı göster
            if (_target.sqrMagnitude > 0.01f)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(_target, 0.5f);
                Gizmos.DrawLine(transform.position, _target);
            }
        }
#endif
    }
}
