using UnityEngine;

namespace AracPark
{
    /// <summary>Araç köküne konur. Seçili layer'lardaki bir şeye çarpınca Fail tetikler.</summary>
    public class ObstacleCollision : MonoBehaviour
    {
        [Tooltip("Hangi layer'lara çarpınca Fail olsun. 'Obstacles' layer'ını seç.")]
        [SerializeField] private LayerMask obstacleLayers;
        [Tooltip("Bu göreli hızın altındaki çok hafif temaslar Fail saymaz.")]
        [SerializeField] private float minImpactSpeed = 0.4f;
        [Tooltip("Trafik aracına (roam/rota) oyuncu tarafından bu hızın altında yapılan sürtünmeler Fail sayılmaz.")]
        [SerializeField] private float minRoamImpactSpeed = 1.5f;

        public void SetObstacleLayers(LayerMask mask) => obstacleLayers = mask;

        private float _graceUntil;
        /// <summary>Revive sonrası kısa süre çarpmayı yok say (temastaki araç anında tekrar fail olmasın).</summary>
        public void GraceFor(float seconds) => _graceUntil = Time.time + seconds;

        private Rigidbody _body;
        private Vector3 _preStepVelocity;

        private void Awake() => _body = GetComponent<Rigidbody>();
        private void FixedUpdate() { if (_body != null) _preStepVelocity = _body.linearVelocity; }

        private const float PushedGraceSeconds = 0.75f;
        private float _pushedUntil;

        private void OnCollisionStay(Collision c)
        {
            if (enabled && IsCar(c) && !PlayerDroveInto(c)) MarkIfPushed(c);
        }

        private void OnCollisionEnter(Collision c)
        {
            // Unity, KAPALI scriptlere de çarpışma olayı gönderir. Bu script tüm araç
            // prefablarında var; bu satır olmazsa duvara itilen HERHANGİ bir araç Fail verir.
            if (!enabled) return;
            if (Time.time < _graceUntil) return;
            if (((1 << c.gameObject.layer) & obstacleLayers) == 0) return;

            if (IsCar(c))
            {
                // Fail yalnızca OYUNCU araca doğru gidiyorsa olur.
                if (!PlayerDroveInto(c)) { MarkIfPushed(c); return; }
            }
            else if (Time.time < _pushedUntil) return; // başka araç oyuncuyu duvara itti

            if (c.relativeVelocity.magnitude < minImpactSpeed) return;

            if (GameManager.Instance != null)
            {
                if (GameAudio.Instance != null) GameAudio.Instance.PlayImpact();
                GameManager.Instance.RegisterCollision();
                GameManager.Instance.Fail(FailReason.Crash);
            }
        }

        private static bool IsCar(Collision c)
            => c.contactCount > 0 && c.collider.GetComponentInParent<CarController>() != null;

        // Çarpma ÖNCESİ hız kullanılır; bu noktada linearVelocity çarpmayla zaten düşmüştür.
        private bool PlayerDroveInto(Collision c)
        {
            bool traffic = c.collider.GetComponentInParent<TrafficCarBase>() != null;
            float needed = traffic ? minRoamImpactSpeed : minImpactSpeed;
            return -Vector3.Dot(_preStepVelocity, FlatNormal(c)) >= needed;
        }

        private void MarkIfPushed(Collision c)
        {
            if (c.rigidbody != null && Vector3.Dot(c.rigidbody.linearVelocity, FlatNormal(c)) > 0.2f)
                _pushedUntil = Time.time + PushedGraceSeconds;
        }

        // Engelden oyuncuya doğru, yatay
        private static Vector3 FlatNormal(Collision c)
        {
            Vector3 n = c.GetContact(0).normal;
            n.y = 0f;
            return n.normalized;
        }
    }
}
