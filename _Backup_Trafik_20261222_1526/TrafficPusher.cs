using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Trafik araclari kinematic olup transform ile ISINLANARAK hareket eder.
    /// PhysX isinlanan bir govdeyi dinamik govdeye karsi supurerek itmez:
    /// ya icinden gecer, ya da ust uste binince aracı havaya firlatir.
    /// Bu yuzden itme isini burada KONTROLLU sekilde kendimiz yapariz:
    /// onumuzdeki park halindeki araclara ileri dogru hiz veririz.
    /// Dikey bilesen daima kirpilir -> arac havaya kalkmaz.
    /// </summary>
    public sealed class TrafficPusher : MonoBehaviour
    {
        [Tooltip("Itilen araca verilecek en yuksek hiz (m/s).")]
        [SerializeField] private float maxPushSpeed = 7f;
        [Tooltip("Govde kutusuna eklenen pay (m).")]
        [SerializeField] private float padding = 0.3f;

        private Vector3 _halfExtents;
        private bool _measured;
        private Vector3 _lastPos;
        private bool _hasLast;

        private void OnEnable()
        {
            _lastPos = transform.position;
            _hasLast = true;
        }

        private void LateUpdate()
        {
            // Kendi anlik hizimizi konum farkindan cikar (AI'ya bagimli degiliz)
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 pos = transform.position;
            float speed = _hasLast ? (pos - _lastPos).magnitude / dt : 0f;
            _lastPos = pos; _hasLast = true;
            if (speed < 0.15f) return;                 // duruyorsak itme

            if (!_measured)
            {
                TrafficAgentRegistry.Measure(transform, out float hl, out float hw);
                _halfExtents = new Vector3(hw + padding, 0.45f, hl + padding);
                _measured = true;
            }

            Vector3 fwd = transform.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-6f) return;
            fwd.Normalize();

            Vector3 center = pos + Vector3.up * 0.65f + fwd * 0.15f;
            var hits = Physics.OverlapBox(center, _halfExtents, transform.rotation, ~0, QueryTriggerInteraction.Ignore);

            float push = Mathf.Min(maxPushSpeed, speed * 1.5f);
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i];
                if (col == null) continue;
                var rb = col.attachedRigidbody;
                if (rb == null || rb.isKinematic) continue;             // sabit/kinematic: gecilmez
                if (rb.transform == transform || rb.transform.IsChildOf(transform)) continue;
                if (rb.GetComponentInParent<CarInput>() != null) continue;   // oyuncuyu itme

                // Itme yonu: agirlikli olarak bizim ileri yonumuz, biraz da aracin yonu
                Vector3 away = rb.worldCenterOfMass - pos; away.y = 0f;
                away = away.sqrMagnitude < 0.04f ? fwd : away.normalized;
                Vector3 dir = (fwd * 0.75f + away * 0.25f).normalized;

                Vector3 v = rb.linearVelocity;
                v.x = dir.x * push;
                v.z = dir.z * push;
                if (v.y > 0f) v.y = 0f;        // ASLA havaya kaldirma
                rb.linearVelocity = v;
            }
        }
    }
}
