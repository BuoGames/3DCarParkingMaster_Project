using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Lastik izleri. İz çizicileri (TrailRenderer) atanmamışsa arka tekerleklere OTOMATİK kurar;
    /// araç yana kaydığında veya hızda sert dönünce yere iz bırakır. Herhangi bir araçta çalışır.
    /// </summary>
    public class CarSkidmarks : MonoBehaviour
    {
        [Tooltip("Araç fiziği. Boşsa otomatik bulunur.")]
        [SerializeField] private CarController car;
        [Tooltip("İz çizicileri. BOŞ bırakırsan arka tekerleklere otomatik oluşturulur.")]
        [SerializeField] private TrailRenderer[] marks;

        [Header("Tetikleme")]
        [Tooltip("Bu yanal kayma hızının (m/s) üstünde iz. KÜÇÜK = daha kolay iz.")]
        [SerializeField] private float slipThreshold = 0.6f;
        [Tooltip("İz için en düşük ileri hız (m/s).")]
        [SerializeField] private float minSpeed = 0.8f;
        [Tooltip("Bu açıdan sert direksiyonda, hızlıyken de iz bırak (derece).")]
        [SerializeField] private float sharpSteer = 16f;

        [Header("Görünüm")]
        [SerializeField] private float trailTime = 6f;
        [SerializeField] private float trailWidth = 0.18f;
        [SerializeField] private Color markColor = new Color(0.06f, 0.06f, 0.06f, 0.65f);

        /// <summary>Eski kurulum uyumu: iz çizicileri dışarıdan ata.</summary>
        public void Setup(CarController c, TrailRenderer[] m) { car = c; marks = m; }

        private void Awake()
        {
            if (car == null) car = GetComponentInParent<CarController>();
            if (car == null) car = GetComponent<CarController>();
            if (marks == null || marks.Length == 0 || AllNull(marks)) marks = CreateTrails();
            SetEmit(false);
        }

        private static bool AllNull(TrailRenderer[] a)
        {
            foreach (var t in a) if (t != null) return false;
            return true;
        }

        private TrailRenderer[] CreateTrails()
        {
            // Araç boyutundan arka-sol / arka-sağ tekerlek noktalarını çıkar
            Vector3 center = new Vector3(0f, 0.1f, 0f), ext = new Vector3(0.8f, 0.25f, 1.5f);
            var col = GetComponentInChildren<Collider>();
            if (col is BoxCollider bc) { center = bc.center; ext = Vector3.Scale(bc.size, Vector3.one) * 0.5f; }
            else { var r = GetComponentInChildren<Renderer>(); if (r != null) { center = transform.InverseTransformPoint(r.bounds.center); ext = r.bounds.extents; } }

            float rx = ext.x * 0.8f;
            float rz = center.z - ext.z * 0.78f;
            float y = center.y - ext.y + 0.04f;

            return new[]
            {
                MakeTrail(new Vector3(-rx, y, rz)),
                MakeTrail(new Vector3(rx, y, rz))
            };
        }

        private TrailRenderer MakeTrail(Vector3 localPos)
        {
            var go = new GameObject("Skid");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // Z yukarı -> iz yere yatık
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = trailTime;
            tr.startWidth = trailWidth;
            tr.endWidth = trailWidth;
            tr.minVertexDistance = 0.08f;
            tr.numCapVertices = 2;
            tr.alignment = LineAlignment.TransformZ;
            tr.emitting = false;
            tr.startColor = markColor;
            tr.endColor = new Color(markColor.r, markColor.g, markColor.b, 0f);
            tr.generateLightingData = false;
            var sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Unlit/Transparent");
            if (sh != null) tr.sharedMaterial = new Material(sh);
            return tr;
        }

        private void Update()
        {
            if (car == null) { SetEmit(false); return; }
            float spd = Mathf.Abs(car.ForwardSpeed);
            bool fastEnough = spd > minSpeed;
            bool slipping = Mathf.Abs(car.LateralSpeed) > slipThreshold;
            bool sharpTurn = Mathf.Abs(car.CurrentSteerAngle) > sharpSteer && spd > 2.5f;
            SetEmit(fastEnough && (slipping || sharpTurn));
        }

        private void SetEmit(bool on)
        {
            if (marks == null) return;
            for (int i = 0; i < marks.Length; i++) if (marks[i] != null) marks[i].emitting = on;
        }
    }
}
