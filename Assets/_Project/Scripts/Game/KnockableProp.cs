using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Devrilebilir/itilebilir prop (dikkat konisi, varil, tabela...). Araç çarpınca fizikle
    /// devrilir/savrulur ama Fail OLMAZ (Obstacles layer'ında değildir). Rigidbody dinamik olur.
    /// Collider gerekir (yoksa araç içinden geçer). Kurulum: "Araç Park/Seçili Prefab'ı Devrilebilir Yap".
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class KnockableProp : MonoBehaviour
    {
        [Tooltip("Kütle (kg). KÜÇÜK = kolay devrilir/uçar, BÜYÜK = daha sağlam durur. Koni için ~1-2 iyi.")]
        public float mass = 1.5f;
        [Tooltip("Doğrusal sürtünme (hava direnci gibi). Büyük = savrulunca çabuk durur.")]
        public float linearDamping = 0.1f;
        [Tooltip("Açısal sürtünme. Büyük = az döner, çabuk oturur.")]
        public float angularDamping = 0.4f;

        private void Awake()
        {
            var rb = GetComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.mass = Mathf.Max(0.05f, mass);
            rb.linearDamping = linearDamping;
            rb.angularDamping = angularDamping;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }
    }
}
