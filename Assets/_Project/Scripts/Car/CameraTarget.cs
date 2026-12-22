using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Aracı kameraya "aktif hedef" olarak tanıtır. Bu bileşeni TÜM araç prefab'larına
    /// koyabilirsin; kamera yalnızca Activate() çağrılan aracı takip eder.
    ///
    /// Inspector'dan araç başına kamera mesafesini ve yüksekliğini ayarlayabilirsin.
    /// Override kapalıysa CarCameraFollow'un kendi distanceFactor/heightFactor değerleri kullanılır.
    /// </summary>
    [DisallowMultipleComponent]
    public class CameraTarget : MonoBehaviour
    {
        public static CameraTarget Active { get; private set; }

        [Tooltip("Açık: bu araç sahneye girince kameranın aktif hedefi OLUR.")]
        [SerializeField] private bool activateOnEnable = false;

        [Header("Araç Boyutu")]
        [Tooltip("Açık: araç boyutu modelden (mesh) otomatik hesaplanır. Kapalı: aşağıdaki değer.")]
        [SerializeField] private bool autoSize = true;
        [Tooltip("autoSize kapalıyken kullanılacak araç boyu (yaklaşık metre).")]
        [SerializeField] private float manualSize = 4f;

        [Header("Kamera Odak Noktası")]
        [Tooltip("Kameranın baktığı merkezin yerden yüksekliği.")]
        [SerializeField] private float focusHeight = 0.5f;

        [Header("Araç Başına Kamera Ayarları (Override)")]
        [Tooltip("Açık: bu araç için aşağıdaki mesafe/yükseklik değerleri kullanılır. Kapalı: CarCameraFollow'un genel değerleri.")]
        [SerializeField] private bool overrideCamera = false;
        [Tooltip("Bu araç için kamera mesafe çarpanı (araç boyutu × bu değer = kameranın gerideki mesafesi). CarCameraFollow varsayılanı 2.2.")]
        [SerializeField] private float cameraDistanceFactor = 2.2f;
        [Tooltip("Bu araç için kamera yükseklik çarpanı (araç boyutu × bu değer = kameranın yüksekliği). CarCameraFollow varsayılanı 1.6.")]
        [SerializeField] private float cameraHeightFactor = 1.6f;

        private float _size = 4f;
        private float _cachedManualSize;
        private bool  _cachedAutoSize;

        public float Size => _size;
        public Vector3 FocusPoint => transform.position + Vector3.up * focusHeight;
        public bool IsActive => Active == this;

        /// <summary>Bu araç kameranın mesafe/yüksekliğini override ediyor mu?</summary>
        public bool OverrideCamera => overrideCamera;
        /// <summary>Override edilen mesafe çarpanı.</summary>
        public float CameraDistanceFactor => cameraDistanceFactor;
        /// <summary>Override edilen yükseklik çarpanı.</summary>
        public float CameraHeightFactor => cameraHeightFactor;

        private void OnEnable()
        {
            _cachedManualSize = manualSize;
            _cachedAutoSize = autoSize;
            RecalculateSize();
            if (activateOnEnable) Activate();
        }

        private void Update()
        {
            // Play mode'da Inspector'dan değer değişince anında yansısın
            if (!autoSize && manualSize != _cachedManualSize)
            {
                _cachedManualSize = manualSize;
                _size = manualSize;
            }
            else if (autoSize != _cachedAutoSize)
            {
                _cachedAutoSize = autoSize;
                RecalculateSize();
            }
        }

        private void OnDisable()
        {
            if (Active == this) Active = null;
        }

        public void Activate()
        {
            Active = this;
            RecalculateSize();
        }

        public static void SetActive(CameraTarget target)
        {
            Active = target;
            if (target != null) target.RecalculateSize();
        }

        public void SetAsDefaultPlayer(bool value) => activateOnEnable = value;

        public void RecalculateSize()
        {
            if (!autoSize) { _size = manualSize; return; }

            var meshes = GetComponentsInChildren<MeshRenderer>();
            var skinned = GetComponentsInChildren<SkinnedMeshRenderer>();
            bool has = false;
            Bounds b = new Bounds(transform.position, Vector3.zero);

            foreach (var m in meshes)
            {
                if (!has) { b = m.bounds; has = true; }
                else b.Encapsulate(m.bounds);
            }
            foreach (var s in skinned)
            {
                if (!has) { b = s.bounds; has = true; }
                else b.Encapsulate(s.bounds);
            }

            _size = has ? Mathf.Max(b.size.x, b.size.z) : manualSize;
        }
    }
}
