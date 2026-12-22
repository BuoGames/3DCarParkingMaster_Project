using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Trafik aracına oyuncu çarptığında AI'ı durdurur ve aracı dinamik yaparak
    /// savrulmasını sağlar. Mevcut knockable engel sistemiyle uyumlu.
    /// </summary>
    public class TrafficKnockHandler : MonoBehaviour
    {
        private MonoBehaviour _ai;
        private Rigidbody _rb;
        private float _mass;
        private bool _knocked;

        /// <summary>TrafficPatrolAI veya TrafficRoamAI ile çalışır.</summary>
        public void Init(MonoBehaviour ai, Rigidbody rb, float mass)
        {
            _ai = ai;
            _rb = rb;
            _mass = mass;
        }

        /// <summary>Arac toparlanip tekrar yola cikinca yeniden carpilabilir olsun.</summary>
        public void ResetKnock() { _knocked = false; }

        private void OnCollisionEnter(Collision col)
        {
            if (_knocked) return;

            // Sadece oyuncu aracı çarparsa (Player tag veya CarInput)
            var root = col.collider.attachedRigidbody;
            if (root == null) return;
            var ci = root.GetComponent<CarInput>();
            if (ci == null) return;

            _knocked = true;
            if (_ai != null) _ai.SendMessage("StopMoving", SendMessageOptions.DontRequireReceiver);

            // Kinematic'ten dynamic'e geç — savrulsun
            _rb.isKinematic = false;
            // ConfigureRb/MakeKnockable yercekimini KAPATMISTI. Acmazsak arac
            // yercekimsiz bir cisme donusup havada asili kalir ve bir daha inmez.
            _rb.useGravity = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate; // savrulma akıcı olsun
            _rb.constraints = RigidbodyConstraints.None;
            _rb.mass = _mass;
            _rb.linearDamping = 0.4f;
            _rb.angularDamping = 0.6f;

            // Sürtünme ekle (sonsuza kaymasın)
            var pm = new PhysicsMaterial("TrafficKnocked")
            {
                dynamicFriction = 0.6f, staticFriction = 0.7f,
                frictionCombine = PhysicsMaterialCombine.Average
            };
            foreach (var c in GetComponentsInChildren<Collider>())
                if (!c.isTrigger) c.sharedMaterial = pm;
        }
    }
}
