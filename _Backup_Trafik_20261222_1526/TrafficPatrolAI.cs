using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Waypoint listesini takip eden trafik AI.
    /// Rota sonuna gelince kisa sure bekler, sonra rotayi ters cevirip geri doner.
    ///
    /// Hareket Update'te transform uzerinden yapilir, Rigidbody KINEMATIC ve
    /// interpolation KAPALI. Update her render frame'inde calistigi icin
    /// hareket dogal olarak akicidir; interpolation acik olursa transform
    /// yazimlariyla kavga eder ve titreme olur. BU YAPIYI BOZMA.
    /// </summary>
    public class TrafficPatrolAI : MonoBehaviour
    {
        [Header("Hareket")]
        [SerializeField] private float speed = 3f;
        [Tooltip("Donus hizi (derece/saniye)")]
        [SerializeField] private float turnSpeed = 220f;
        [Tooltip("Waypoint gecis mesafesi (m)")]
        [SerializeField] private float waypointThreshold = 1.2f;

        [Header("Bekleme")]
        [SerializeField] private float minWait = 2f;
        [SerializeField] private float maxWait = 5f;

        [Header("Onundeki araci gorme")]
        [Tooltip("Ayni seritte onunde arac varken bu kadar saniye hic ilerleyemezse rotayi ters cevirir.")]
        [SerializeField] private float deadlockTimeout = 8f;
        [Tooltip("Oyuncu carpip savurduktan sonra arac bu kadar saniyede toparlanip yoluna devam eder.")]
        [SerializeField] private float knockRecoverSeconds = 4f;

        private List<Vector3> _waypoints = new List<Vector3>();
        private int _currentIndex;
        private bool _waiting;
        private bool _moving;
        private Rigidbody _rb;
        private float _steerAngle;
        private TrafficAgentRegistry.Agent _agent;
        private float _speedFactor = 1f;
        private float _blockedTime;
        private float _recoverAt;

        /// <summary>On tekerlekler icin donus acisi (derece).</summary>
        public float SteerAngle => _steerAngle;
        /// <summary>Anlik hiz (m/s).</summary>
        public float ForwardSpeed => _moving && !_waiting ? speed * _speedFactor : 0f;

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
            // CarController Rigidbody'yi ezebilir -> Start'ta tekrar ayarla
            ConfigureRb();
            var cc = GetComponent<CarController>();
            if (cc != null) cc.enabled = false;
        }

        private void ConfigureRb()
        {
            if (_rb == null) return;
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.None; // transform ile hareket -> interpolation KAPALI
        }

        /// <summary>Runtime'da rotayi ata.</summary>
        public void SetRoute(List<Vector3> points)
        {
            _waypoints = points;
            // Tum waypointleri aracin mevcut (zemine oturmus) Y'sine sabitle
            float groundY = transform.position.y;
            for (int i = 0; i < _waypoints.Count; i++)
                _waypoints[i] = new Vector3(_waypoints[i].x, groundY, _waypoints[i].z);

            _currentIndex = 1; // 0 = spawn pozisyonu
            if (_currentIndex >= _waypoints.Count) _currentIndex = 0;

            FaceWaypoint();
            _waiting = false;
            _moving = true;
        }

        private void FaceWaypoint()
        {
            if (_waypoints.Count < 2 || _currentIndex >= _waypoints.Count) return;
            Vector3 dir = _waypoints[_currentIndex] - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(dir.normalized);
        }

        private void Update()
        {
            // Oyuncu carpip savurduysa bir sure sonra toparlanip yola devam et.
            // (Eskiden _moving bir daha true olmuyordu; carpilan her arac
            //  seviye sonuna kadar donuk kaliyordu.)
            if (!_moving && _recoverAt > 0f && Time.time >= _recoverAt) RecoverFromKnock();

            if (!_moving || _waiting || _waypoints.Count < 2)
            {
                if (_agent != null) _agent.Speed = 0f;
                _speedFactor = 0f;
                return;
            }
            if (_currentIndex >= _waypoints.Count)
            {
                if (_agent != null) _agent.Speed = 0f;
                return;
            }

            float dt = Time.deltaTime;
            Vector3 pos = transform.position;

            Vector3 target = _waypoints[_currentIndex];
            Vector3 toTarget = new Vector3(target.x - pos.x, 0f, target.z - pos.z);
            float dist = toTarget.magnitude;

            // Waypoint'e ulastiysa sonrakine gec — AYNI frame'de devam et (DURMA)
            if (dist < waypointThreshold)
            {
                _currentIndex++;
                if (_currentIndex >= _waypoints.Count)
                {
                    StartCoroutine(WaitAndReverse());
                    return;
                }
                target = _waypoints[_currentIndex];
                toTarget = new Vector3(target.x - pos.x, 0f, target.z - pos.z);
                dist = toTarget.magnitude;
                if (dist < 0.001f) return;
            }

            Vector3 dir = toTarget.normalized;

            // On tekerlek acisi (gorsel)
            float angle = Vector3.SignedAngle(transform.forward, dir, Vector3.up);
            _steerAngle = Mathf.Clamp(angle, -35f, 35f);

            // Ayni seritte onumuzdeki araca gore hiz carpani
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            fwd.Normalize();

            if (_agent != null) _agent.Speed = speed * Mathf.Max(0f, _speedFactor);
            float factor = TrafficAgentRegistry.SpeedFactor(_agent, fwd, speed, false);

            // Onu kapaliysa cok uzun beklemesin: rotayi ters cevirip geri donsun
            if (factor <= 0.001f) _blockedTime += dt; else _blockedTime = 0f;
            if (_blockedTime > deadlockTimeout)
            {
                _blockedTime = 0f;
                _waypoints.Reverse();
                _currentIndex = Mathf.Clamp(_waypoints.Count - _currentIndex, 1, _waypoints.Count - 1);
                FaceWaypoint();
                return;
            }
            _speedFactor = factor;

            // Hedefe dogru don. factor ile olceklenir: duran arac oldugu yerde
            // donmez, tam hizda (factor = 1) davranis eskisiyle birebir aynidir.
            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * factor * dt);

            // Arac BAKTIGI yone ilerler (gercek araba gibi, yana kaymaz)
            fwd = transform.forward;
            fwd.y = 0f;
            fwd.Normalize();
            transform.position = pos + fwd * (speed * factor * dt);
        }

        private IEnumerator WaitAndReverse()
        {
            _waiting = true;
            _steerAngle = 0f;
            float wait = Random.Range(minWait, maxWait);
            yield return new WaitForSeconds(wait);

            _waypoints.Reverse();
            _currentIndex = 1;
            FaceWaypoint();
            _waiting = false;
        }

        /// <summary>Knockable yapma - oyuncu carpinca savrulsun.</summary>
        public void MakeKnockable(float mass, string obstacleLayer)
        {
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.mass = mass;
            _rb.interpolation = RigidbodyInterpolation.None; // patrol sirasinda kapali, knock aninda acilir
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

        /// <summary>Savrulduktan sonra dogrulup rotaya geri doner.</summary>
        private void RecoverFromKnock()
        {
            _recoverAt = 0f;
            if (_waypoints == null || _waypoints.Count < 2) return;

            float groundY = _waypoints[0].y;

            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.isKinematic = true;
                _rb.useGravity = false;
                _rb.interpolation = RigidbodyInterpolation.None;
            }

            // Dogrult ve zemine otur
            Vector3 pos = transform.position;
            transform.position = new Vector3(pos.x, groundY, pos.z);
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

            // En yakin waypoint'ten devam et
            int best = 1; float bestD = float.MaxValue;
            for (int i = 0; i < _waypoints.Count; i++)
            {
                float d = (_waypoints[i] - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            _currentIndex = Mathf.Clamp(best, 1, _waypoints.Count - 1);

            FaceWaypoint();
            _blockedTime = 0f;
            _speedFactor = 1f;
            _waiting = false;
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
            if (_waypoints == null || _waypoints.Count == 0) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < _waypoints.Count; i++)
            {
                Gizmos.DrawWireSphere(_waypoints[i], 0.4f);
                if (i > 0) Gizmos.DrawLine(_waypoints[i - 1], _waypoints[i]);
            }
        }
#endif
    }
}
