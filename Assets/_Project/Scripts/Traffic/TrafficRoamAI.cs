using UnityEngine;

namespace AracPark
{
    /// <summary>Dikdörtgen alanda durmadan dolaşır. Sürüş ve çarpışma: TrafficCarBase.</summary>
    public class TrafficRoamAI : TrafficCarBase
    {
        [Header("Dolaşma")]
        [SerializeField] private float arrivalThreshold = 1.2f;
        [Tooltip("Aynı hedefe bu kadar sürede varamazsa hedef değiştirir (sn)")]
        [SerializeField] private float targetTimeout = 8f;

        private static readonly RaycastHit[] Hits = new RaycastHit[8];

        private Vector3 _center, _size, _target;
        private bool _ready;
        private float _targetUntil, _nextLook;

        public void SetArea(Vector3 center, Vector3 size)
        {
            _center = center;
            _size = size;
            _ready = true;
            PickNewTarget(transform.position, transform.forward);
        }

        protected override bool Think(Vector3 pos, Vector3 fwd, out Vector3 dir, out float targetSpeed)
        {
            dir = fwd;
            targetSpeed = 0f;
            if (!_ready) return false;

            Vector3 to = _target - pos; to.y = 0f;
            if (to.magnitude < arrivalThreshold || Time.time > _targetUntil)
                PickNewTarget(pos, fwd);
            else if (Time.time >= _nextLook)
            {
                _nextLook = Time.time + 0.2f;
                if (SceneryAhead(fwd)) PickNewTarget(pos, -fwd); // bina/bariyer: başka yöne dön
            }

            to = _target - pos; to.y = 0f;
            if (to.sqrMagnitude > 0.0001f) dir = to.normalized;
            float turn = Vector3.Angle(fwd, dir);
            targetSpeed = speed * Mathf.Lerp(1f, 0.6f, Mathf.InverseLerp(30f, 120f, turn));
            return true;
        }

        protected override void OnStuck(int count)
            => PickNewTarget(Rb.position, -(Rb.rotation * Vector3.forward));

        /// <summary>Rastgele adaylardan tercih edilen yöne en uygun olanı seçer.</summary>
        private void PickNewTarget(Vector3 pos, Vector3 prefer)
        {
            float best = float.NegativeInfinity;
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector3(_center.x + Random.Range(-0.5f, 0.5f) * _size.x, pos.y,
                                    _center.z + Random.Range(-0.5f, 0.5f) * _size.z);
                Vector3 d = p - pos; d.y = 0f;
                float score = Vector3.Dot(d.normalized, prefer) + Mathf.Min(d.magnitude, 6f) * 0.25f;
                if (score <= best) continue;
                best = score;
                _target = p;
            }
            _targetUntil = Time.time + targetTimeout;
        }

        // Yalnızca SABİT objeler; park araçlarına bilerek çarpar.
        private bool SceneryAhead(Vector3 fwd)
        {
            Vector3 origin = transform.TransformPoint(BodyCenterLocal);
            int n = Physics.SphereCastNonAlloc(origin, HalfWidth * 0.8f, fwd, Hits, HalfLength + 0.9f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (Hits[i].rigidbody == null) return true;
            return false;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
            Gizmos.DrawWireCube(_center + Vector3.up * 0.5f, new Vector3(_size.x, 1f, _size.z));
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, _target);
        }
#endif
    }
}
