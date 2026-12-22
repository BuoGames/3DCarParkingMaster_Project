using System.Collections.Generic;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Level Editor'de trafik rotasını temsil eden sahne objesi.
    /// Child Transform'lar waypoint'lerdir. carId: hangi araç bu rotayı izleyecek.
    /// </summary>
    public class TrafficRouteMarker : MonoBehaviour
    {
        public string carId;

        public List<Vector3> GetWaypoints()
        {
            var pts = new List<Vector3>();
            foreach (Transform ch in transform)
                pts.Add(ch.position);
            return pts;
        }

        public Transform AddWaypoint(Vector3 pos)
        {
            var wp = new GameObject("WP_" + transform.childCount);
            wp.transform.SetParent(transform);
            wp.transform.position = pos;
            return wp.transform;
        }

        public void RemoveLastWaypoint()
        {
            if (transform.childCount == 0) return;
            var last = transform.GetChild(transform.childCount - 1).gameObject;
            if (Application.isPlaying) Destroy(last);
            else DestroyImmediate(last);
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (transform.childCount == 0) return;

            Vector3 prev = Vector3.zero;
            bool first = true;
            int i = 0;
            foreach (Transform ch in transform)
            {
                // İlk waypoint yeşil, son kırmızı, ortalar turuncu
                if (i == 0) Gizmos.color = new Color(0.2f, 0.9f, 0.3f, 0.9f);
                else if (i == transform.childCount - 1) Gizmos.color = new Color(0.9f, 0.2f, 0.2f, 0.9f);
                else Gizmos.color = new Color(1f, 0.6f, 0f, 0.8f);

                Gizmos.DrawSphere(ch.position, 0.4f);

                if (!first)
                {
                    Gizmos.color = new Color(1f, 0.8f, 0f, 0.6f);
                    Gizmos.DrawLine(prev, ch.position);
                }
                prev = ch.position;
                first = false;
                i++;
            }

            // Geri dönüş çizgisi (kesikli)
            if (transform.childCount > 1)
            {
                Gizmos.color = new Color(0.5f, 0.5f, 1f, 0.3f);
                Gizmos.DrawLine(transform.GetChild(transform.childCount - 1).position,
                                transform.GetChild(0).position);
            }
        }
#endif
    }
}
