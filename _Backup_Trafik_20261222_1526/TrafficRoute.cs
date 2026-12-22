using System.Collections.Generic;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Trafik aracının izleyeceği waypoint rotası.
    /// Child Transform'lar sırayla waypoint olur.
    /// </summary>
    public class TrafficRoute : MonoBehaviour
    {
        public List<Vector3> GetWaypoints()
        {
            var pts = new List<Vector3>();
            foreach (Transform ch in transform)
                pts.Add(ch.position);
            return pts;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.6f, 0f, 0.8f);
            Vector3 prev = Vector3.zero;
            bool first = true;
            foreach (Transform ch in transform)
            {
                Gizmos.DrawSphere(ch.position, 0.3f);
                if (!first) Gizmos.DrawLine(prev, ch.position);
                prev = ch.position;
                first = false;
            }
            if (transform.childCount > 1)
            {
                Gizmos.color = new Color(1f, 0.6f, 0f, 0.3f);
                Gizmos.DrawLine(transform.GetChild(transform.childCount - 1).position,
                                transform.GetChild(0).position);
            }
        }
#endif
    }
}
