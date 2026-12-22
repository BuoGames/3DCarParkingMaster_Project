using System.Collections.Generic;
using UnityEngine;

namespace AracPark
{
    /// <summary>Waypoint rotasını gidip gelerek takip eder. Sürüş ve çarpışma: TrafficCarBase.</summary>
    public class TrafficPatrolAI : TrafficCarBase
    {
        [Header("Rota")]
        [SerializeField] private float waypointThreshold = 1.2f;
        [Tooltip("Rota sonunda bekleme (sn): en az / en çok")]
        [SerializeField] private Vector2 endWait = new Vector2(0.4f, 1.2f);

        private List<Vector3> _waypoints = new List<Vector3>();
        private int _index;
        private float _waitUntil;

        public void SetRoute(List<Vector3> points)
        {
            _waypoints = points ?? new List<Vector3>();
            _index = 1; // 0 = spawn noktası
        }

        protected override bool Think(Vector3 pos, Vector3 fwd, out Vector3 dir, out float targetSpeed)
        {
            dir = fwd;
            targetSpeed = 0f;
            if (_waypoints.Count < 2 || Time.time < _waitUntil) return false;

            Vector3 to = Flat(_waypoints[_index] - pos);
            float dist = to.magnitude;
            // İkinci koşul: noktayı kaçırıp etrafında dönmesin.
            if (dist < waypointThreshold || (dist < 2.2f && Vector3.Dot(to, fwd) < 0f))
            {
                _index++;
                if (_index >= _waypoints.Count)
                {
                    _waypoints.Reverse();
                    _index = 1;
                    _waitUntil = Time.time + Random.Range(endWait.x, endWait.y);
                    return false;
                }
                to = Flat(_waypoints[_index] - pos);
            }

            if (to.sqrMagnitude > 0.0001f) dir = to.normalized;
            targetSpeed = speed;
            return true;
        }

        protected override void OnStuck(int count)
        {
            if (count % 2 != 0 || _waypoints.Count < 2) return; // ilkinde sadece geri çekil
            _waypoints.Reverse();
            _index = Mathf.Clamp(_waypoints.Count - _index, 1, _waypoints.Count - 1);
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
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
