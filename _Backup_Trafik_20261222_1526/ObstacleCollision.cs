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

        private void OnCollisionEnter(Collision c)
        {
            if (Time.time < _graceUntil) return;
            if (((1 << c.gameObject.layer) & obstacleLayers) == 0) return;
            if (c.relativeVelocity.magnitude < minImpactSpeed) return;

            // ARAÇLAR (trafik + park halindeki) kendileri hareket edip oyuncuya
            // çarpabilir: trafik aracı park halindeki aracı iter, o da oyuncuya gelir.
            // Bu temaslar Fail vermemeli -- Fail yalnızca OYUNCU bir araca çarparsa olur.
            // Bunun için oyuncunun temas yönüne doğru belirgin hızda gitmesi gerekir.
            if (c.collider.GetComponentInParent<CarController>() != null)
            {
                var playerBody = GetComponent<Rigidbody>();
                if (playerBody == null) return;

                Vector3 playerVelocity = playerBody.linearVelocity;
                if (playerVelocity.magnitude < minRoamImpactSpeed) return;

                if (c.contactCount > 0)
                {
                    Vector3 normal = c.GetContact(0).normal;
                    normal.y = 0f;
                    if (normal.sqrMagnitude > 0.01f &&
                        Mathf.Abs(Vector3.Dot(playerVelocity, normal.normalized)) < minRoamImpactSpeed)
                        return;
                }
            }

            if (GameManager.Instance != null)
            {
                if (GameAudio.Instance != null) GameAudio.Instance.PlayImpact();
                GameManager.Instance.RegisterCollision();
                GameManager.Instance.Fail(FailReason.Crash);
            }
        }
    }
}
