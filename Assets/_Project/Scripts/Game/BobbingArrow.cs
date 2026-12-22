using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Park noktasının üstünde aşağı-yukarı zıplayan (ve istenirse dönen) ok.
    /// Oyuncu nereye park edeceğini görür. Kazanınca otomatik gizlenir.
    /// </summary>
    public class BobbingArrow : MonoBehaviour
    {
        [Tooltip("Zıplama yüksekliği (m).")]
        public float amplitude = 0.3f;
        [Tooltip("Zıplama hızı.")]
        public float speed = 3f;
        [Tooltip("Y ekseninde dönme hızı (derece/sn). 0 = dönmez.")]
        public float spinSpeed = 60f;

        private Vector3 _base;
        private float _phase;

        private void Start()
        {
            _base = transform.localPosition;
            _phase = Random.value * 6.2831853f;
            if (GameManager.Instance != null) GameManager.Instance.OnWin += Hide;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnWin -= Hide;
        }

        private void Hide() => gameObject.SetActive(false);

        private void Update()
        {
            float y = Mathf.Sin(Time.time * speed + _phase) * amplitude;
            transform.localPosition = _base + Vector3.up * y;
            if (spinSpeed != 0f) transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        }
    }
}
