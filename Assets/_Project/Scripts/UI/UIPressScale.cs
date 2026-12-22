using UnityEngine;
using UnityEngine.EventSystems;

namespace AracPark
{
    /// <summary>
    /// Butona basınca hafif küçülme (scale) efekti. Herhangi bir UI butonuna eklenir.
    /// Basılıyken pressedScale'e iner, bırakılınca normale döner. Pause'da (timeScale=0)
    /// da çalışsın diye unscaled zaman kullanır.
    /// </summary>
    public class UIPressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [Tooltip("Basılıyken ölçek (1 = değişmez).")]
        [Range(0.7f, 1f)] public float pressedScale = 0.92f;
        [Tooltip("Geçiş hızı (büyük = daha hızlı toparlanır).")]
        public float speed = 14f;

        private Vector3 _normal = Vector3.one;
        private Vector3 _target = Vector3.one;

        private void Awake() { _normal = transform.localScale; _target = _normal; }
        private void OnEnable() { _target = _normal; transform.localScale = _normal; }

        public void OnPointerDown(PointerEventData e) => _target = _normal * pressedScale;
        public void OnPointerUp(PointerEventData e)   => _target = _normal;

        private void Update()
        {
            float k = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, _target, k);
        }
    }
}
