using System.Collections.Generic;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Trafik araçlarının ortak FİZİK sürücüsü (dinamik Rigidbody, hız ile sürülür).
    /// Araç-araç çarpışmasını ve park araçlarının itilmesini PhysX çözer.
    /// Kurallar: transform'a ASLA yazma, hareket FixedUpdate'te, interpolation AÇIK
    /// (yoksa telefonda takılma geri gelir).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public abstract class TrafficCarBase : MonoBehaviour
    {
        private static readonly List<TrafficCarBase> All = new List<TrafficCarBase>();
        private static int _nextId;

        /// <summary>Trafik oyuncuyu ezip sürüklemesin diye önünde fren yapar.</summary>
        public static Rigidbody Player { get; set; }

        [Header("Sürüş")]
        [SerializeField] protected float speed = 1f;
        [Tooltip("Azami dönüş hızı (derece/sn)")]
        [SerializeField] protected float turnSpeed = 220f;
        [Tooltip("En dar dönüş yarıçapı (m). Araç yalnızca ilerlerken döner.")]
        [SerializeField] protected float minTurnRadius = 0.75f;
        [SerializeField] protected float acceleration = 9f;
        [SerializeField] protected float braking = 16f;
        [SerializeField] protected float grip = 40f;

        [Header("Çarpma")]
        [Tooltip("Çarpılan park aracı, trafik aracı hızının bu katıyla savrulur.")]
        [SerializeField] protected float hitLaunch = 2.4f;
        [SerializeField] protected float hitLift = 0.45f;

        protected Rigidbody Rb;
        protected float HalfLength = 0.65f, HalfWidth = 0.33f;
        protected Vector3 BodyCenterLocal;

        private int _id;
        private float _forwardSpeed, _steerAngle;
        private Vector3 _preStepVelocity;
        private float _stunUntil, _reverseUntil, _stuckTime, _lastStuckAt = -99f;
        private int _stuckCount;

        public float SteerAngle => _steerAngle;
        public float ForwardSpeed => _forwardSpeed;

        public void SetSpeedMultiplier(float mult) => speed *= mult;

        protected virtual void Awake()
        {
            _id = _nextId++;
            Rb = GetComponent<Rigidbody>();
            Rb.isKinematic = false;
            Rb.useGravity = false; // Y kilitli: araç havaya kalkamaz
            Rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ |
                             RigidbodyConstraints.FreezePositionY;
            Rb.mass = 1200f;
            Rb.linearDamping = 0f;
            Rb.angularDamping = 0f;
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            Rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            Rb.maxDepenetrationVelocity = 2f;

            var box = GetComponentInChildren<BoxCollider>();
            if (box == null) return;
            Vector3 s = box.transform.lossyScale;
            HalfLength = Mathf.Abs(box.size.z * s.z) * 0.5f;
            HalfWidth = Mathf.Abs(box.size.x * s.x) * 0.5f;
            BodyCenterLocal = transform.InverseTransformPoint(box.transform.TransformPoint(box.center));
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        /// <summary>AI: gidilecek yön ve hız. false = bekle.</summary>
        protected abstract bool Think(Vector3 pos, Vector3 fwd, out Vector3 dir, out float targetSpeed);
        /// <summary>Araç sıkıştı; count = kısa süre içindeki kaçıncı sıkışma.</summary>
        protected abstract void OnStuck(int count);

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector3 pos = Rb.position;
            Vector3 fwd = Rb.rotation * Vector3.forward;
            fwd.y = 0f; fwd.Normalize();
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);

            Vector3 vel = Rb.linearVelocity;
            _forwardSpeed = Vector3.Dot(vel, fwd);
            float lateral = Vector3.Dot(vel, right);

            Vector3 dir = fwd;
            float target = 0f;
            bool stunned = Time.time < _stunUntil;
            bool reversing = Time.time < _reverseUntil;
            bool driving = !stunned && Think(pos, fwd, out dir, out target);

            if (driving && reversing) target = -speed * 0.6f;
            else if (driving)
            {
                AdjustForTraffic(pos, fwd, right, ref dir, ref target);
                CheckStuck(dt);
            }
            else _stuckTime = 0f;

            // Dönüş gerçek hıza bağlı: duran araç olduğu yerde dönmez.
            float yaw = 0f;
            if (driving)
            {
                float angle = Vector3.SignedAngle(fwd, dir, Vector3.up);
                float limit = Mathf.Min(turnSpeed, Mathf.Abs(_forwardSpeed) / minTurnRadius * Mathf.Rad2Deg);
                yaw = Mathf.Clamp(angle * 8f, -limit, limit);
                _steerAngle = Mathf.Clamp(angle, -35f, 35f) * (reversing ? -1f : 1f);
            }
            Rb.angularVelocity = new Vector3(0f, yaw * Mathf.Deg2Rad, 0f);

            float rate = Mathf.Abs(target) > Mathf.Abs(_forwardSpeed) ? acceleration : braking;
            float newForward = Mathf.MoveTowards(_forwardSpeed, target, rate * dt);
            float newLateral = Mathf.MoveTowards(lateral, 0f, grip * dt);
            Rb.linearVelocity = fwd * newForward + right * newLateral;
            _preStepVelocity = Rb.linearVelocity;
        }

        private void CheckStuck(float dt)
        {
            if (Mathf.Abs(_forwardSpeed) > 0.3f) { _stuckTime = 0f; return; }
            _stuckTime += dt;
            if (_stuckTime < 0.8f) return;

            _stuckTime = 0f;
            _stuckCount = Time.time - _lastStuckAt < 6f ? _stuckCount + 1 : 1;
            _lastStuckAt = Time.time;
            _reverseUntil = Time.time + Random.Range(0.6f, 1f);
            OnStuck(_stuckCount);
        }

        // Çarpışmayı fizik çözer; burası yalnızca kilitlenmeyi azaltan sürücü nezaketi.
        private void AdjustForTraffic(Vector3 pos, Vector3 fwd, Vector3 right, ref Vector3 dir, ref float target)
        {
            float bias = 0f;

            for (int i = 0; i < All.Count; i++)
            {
                var o = All[i];
                if (o == this || o.Rb == null) continue;
                Vector3 d = o.Rb.position - pos; d.y = 0f;
                if (d.sqrMagnitude > 25f) continue;
                float along = Vector3.Dot(d, fwd);
                if (along <= 0f) continue;

                float side = Vector3.Dot(d, right);
                float gap = along - HalfLength - o.HalfLength;
                Vector3 oVel = o.Rb.linearVelocity;
                Vector3 oFwd = o.Rb.rotation * Vector3.forward;
                float heading = Vector3.Dot(fwd, oFwd);
                bool inLane = Mathf.Abs(side) < HalfWidth + o.HalfWidth + 0.2f;

                if (inLane && gap < 3f)
                {
                    float oSpeed = Vector3.Dot(oVel, fwd);
                    if (heading > 0.5f && oSpeed > 0.5f) // aynı yöne gidiyor: takip et
                        target = Mathf.Min(target, oSpeed + Mathf.Max(0f, gap - 0.3f) * 2f);
                    else if (heading < -0.3f || oVel.sqrMagnitude < 0.25f) // karşıdan geliyor / duruyor: yanından geç
                        AddBias(ref bias, side, gap);
                }

                // Kesişme: yalnızca BİRİ yavaşlar, ikisi birden durmaz.
                if (_id > o._id && Mathf.Abs(heading) < 0.7f && oVel.sqrMagnitude > 0.25f)
                {
                    Vector3 rel = oVel - fwd * target;
                    float t = -Vector3.Dot(d, rel) / Mathf.Max(0.01f, rel.sqrMagnitude);
                    if (t > 0f && t < 0.9f && (d + rel * t).magnitude < HalfLength + o.HalfLength)
                        target = Mathf.Min(target, speed * 0.25f);
                }
            }

            if (Player != null)
            {
                Vector3 d = Player.position - pos; d.y = 0f;
                float along = Vector3.Dot(d, fwd);
                float side = Vector3.Dot(d, right);
                float gap = along - HalfLength * 2f;
                if (along > 0f && gap < 1.8f && Mathf.Abs(side) < HalfWidth * 2f + 0.2f)
                {
                    AddBias(ref bias, side, gap);
                    target = Mathf.Min(target, Mathf.Max(0f, gap - 0.2f) * 3f);
                }
            }

            if (bias != 0f) dir = Quaternion.Euler(0f, bias, 0f) * fwd;
        }

        private static void AddBias(ref float bias, float side, float gap)
        {
            float sign = side > 0.1f ? -1f : 1f; // ortadaysa herkes sağa kırar
            float angle = Mathf.Lerp(50f, 15f, Mathf.Clamp01(gap / 3f)) * sign;
            if (Mathf.Abs(angle) > Mathf.Abs(bias)) bias = angle;
        }

        private void OnCollisionEnter(Collision c)
        {
            var other = c.rigidbody;
            if (other == null || other.isKinematic) return;
            if (other == Player) { _stunUntil = Time.time + 0.5f; return; }
            if (other.GetComponent<TrafficCarBase>() != null) return;

            // Park aracı (veya devrilebilir obje): savur.
            Vector3 v = _preStepVelocity; v.y = 0f;
            float hit = v.magnitude;
            if (hit < 0.8f) return;
            Vector3 away = other.worldCenterOfMass - Rb.worldCenterOfMass; away.y = 0f;
            Vector3 push = (v / hit + away.normalized * 0.5f).normalized;

            float missing = Mathf.Max(0f, hit * hitLaunch - Vector3.Dot(other.linearVelocity, push));
            float lift = other.linearVelocity.y < 0.2f ? Mathf.Min(1.5f, hit * hitLift) : 0f;
            other.AddForce(push * missing + Vector3.up * lift, ForceMode.VelocityChange);
            other.AddTorque(Vector3.up * Random.Range(-3f, 3f), ForceMode.VelocityChange);
        }
    }
}
