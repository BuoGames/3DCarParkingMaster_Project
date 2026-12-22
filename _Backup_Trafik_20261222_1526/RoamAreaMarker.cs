using System.Collections.Generic;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Level Editor'de roam alanını temsil eden sahne objesi.
    /// Transform.position = merkez, alanSize = x/z genişlik/derinlik.
    /// carIds = bu alanda dolaşacak araçların GUID'leri.
    /// </summary>
    public class RoamAreaMarker : MonoBehaviour
    {
        public Vector3 areaSize = new Vector3(20f, 0f, 20f);
        public List<string> carIds = new List<string>();

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            // Alanı yarı-saydam mavi kutu olarak çiz
            Vector3 center = transform.position + Vector3.up * 0.3f;
            Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.15f);
            Gizmos.DrawCube(center, new Vector3(areaSize.x, 0.6f, areaSize.z));
            Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.7f);
            Gizmos.DrawWireCube(center, new Vector3(areaSize.x, 0.6f, areaSize.z));
        }
#endif
    }
}
