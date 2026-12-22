using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AracPark
{
    /// <summary>
    /// Seviyedeki Başlangıç (S) / Bitiş (F) noktası. Sahnede gizmo olarak görünür,
    /// normal transform araçlarıyla taşınır/döndürülür. Ok, aracın bakacağı yönü gösterir.
    /// </summary>
    public class LevelPoint : MonoBehaviour
    {
        public enum PointType { Start, Finish }
        public PointType type = PointType.Start;

        [Tooltip("Gizmo kutusunun boyutu (araç/park yeri büyüklüğü).")]
        public Vector3 size = new Vector3(2.4f, 0.1f, 4.5f);
        [Tooltip("Açıkken dönüş, objenin Transform dönüşünden bağımsız tutulur. Park_Yeri'ye bağlı Finish için kullanılır.")]
        public bool independentRotation;
        public float rotationY;

        public Quaternion PointRotation => independentRotation
            ? Quaternion.Euler(0f, rotationY, 0f)
            : transform.rotation;

        private void OnDrawGizmos()
        {
            Color c = type == PointType.Start ? new Color(0.13f, 0.77f, 0.37f) : new Color(0.88f, 0.66f, 0.18f);
            // Point size is a world-space footprint. A linked prefab such as
            // Park_Yeri may have an authored scale that must not enlarge it.
            Gizmos.matrix = Matrix4x4.TRS(transform.position, PointRotation, Vector3.one);
            Gizmos.color = new Color(c.r, c.g, c.b, 0.25f);
            Gizmos.DrawCube(Vector3.zero, size);
            Gizmos.color = c;
            Gizmos.DrawWireCube(Vector3.zero, size);
            Gizmos.DrawLine(Vector3.zero, Vector3.forward * size.z * 0.6f); // yön oku
            Gizmos.DrawLine(Vector3.forward * size.z * 0.6f, new Vector3(-0.4f, 0, size.z * 0.4f));
            Gizmos.DrawLine(Vector3.forward * size.z * 0.6f, new Vector3(0.4f, 0, size.z * 0.4f));
#if UNITY_EDITOR
            var st = new GUIStyle(EditorStyles.boldLabel) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            st.normal.textColor = c;
            Handles.Label(transform.position + Vector3.up * 0.5f, type == PointType.Start ? "S" : "F", st);
#endif
        }
    }
}
