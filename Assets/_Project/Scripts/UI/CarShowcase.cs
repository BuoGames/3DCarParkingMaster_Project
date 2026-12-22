using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace AracPark
{
    /// <summary>
    /// Ana menüde seçili aracın 3D önizlemesi. Aracı uzak bir sahne noktasında bir kamerayla
    /// RenderTexture'a çizip RawImage'de gösterir; araç yavaşça döner, sürükleyince elle çevrilir.
    /// Bu bileşeni bir RawImage objesine koy. Gösterilecek araç: GameSettings.playerCar (ya da SetCar).
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class CarShowcase : MonoBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler
    {
        [SerializeField] private float autoRotateSpeed = 18f;
        [SerializeField] private float dragSpeed = 0.4f;
        [Tooltip("Önizleme arka plan rengi. Alpha 0 = şeffaf (URP'de boş görünürse opak bir renk ver).")]
        [SerializeField] private Color background = new Color(0.11f, 0.16f, 0.24f, 1f);
        [SerializeField] private int resolution = 1024;

        [Header("Kamera açısı (Play'de canlı ayarlanır)")]
        [Tooltip("Yatay açı (derece).")]
        [SerializeField] private float viewYaw = 20f;
        [Tooltip("Dikey açı (derece). Büyük = daha tepeden.")]
        [SerializeField] private float viewPitch = 16f;
        [Tooltip("Uzaklık (araç boyunun katı). Büyük = daha uzak.")]
        [SerializeField] private float distanceFactor = 2.2f;
        [Tooltip("Bakış noktası yüksekliği (araç boyunun katı).")]
        [SerializeField] private float lookHeightFactor = 0.15f;
        [Tooltip("Kamera görüş açısı (FOV).")]
        [SerializeField] private float fieldOfView = 32f;

        [Header("Aydınlatma (Play'de canlı ayarlanır)")]
        [Tooltip("Ana ışık (key) parlaklığı.")]
        [SerializeField] private float keyIntensity = 1.9f;
        [Tooltip("Ana ışık rengi (sıcak önerilir).")]
        [SerializeField] private Color keyColor = new Color(1f, 0.95f, 0.86f);
        [Tooltip("Ana ışık gölge yapsın mı (derinlik verir).")]
        [SerializeField] private bool keyShadows = true;
        [Tooltip("Dolgu ışığı (fill) parlaklığı — gölgeleri açar.")]
        [SerializeField] private float fillIntensity = 0.6f;
        [Tooltip("Dolgu ışığı rengi (soğuk önerilir).")]
        [SerializeField] private Color fillColor = new Color(0.76f, 0.85f, 1f);
        [Tooltip("Arka/kenar ışığı (rim) parlaklığı — aracı öne çıkarır.")]
        [SerializeField] private float rimIntensity = 1.6f;
        [Tooltip("Arka/kenar ışığı rengi.")]
        [SerializeField] private Color rimColor = new Color(0.96f, 0.98f, 1f);

        [Header("Idle Titreşim (Play'de canlı ayarlanır)")]
        [Tooltip("Titreşim açık/kapalı.")]
        [SerializeField] private bool idleVibration = true;
        [Tooltip("Dikey (Y) salınım genliği (metre).")]
        [SerializeField] private float vibeAmplitude = 0.0012f;
        [Tooltip("Dikey salınım hızı (Hz).")]
        [SerializeField] private float vibeFrequency = 12f;
        [Tooltip("Yatay (X-Z) micro-shake genliği.")]
        [SerializeField] private float shakeAmplitude = 0.0004f;
        [Tooltip("Yatay shake hızı (Hz).")]
        [SerializeField] private float shakeFrequency = 18f;
        [Tooltip("Roll micro-tilt genliği (derece).")]
        [SerializeField] private float tiltAmplitude = 0.08f;
        [Tooltip("Roll tilt hızı (Hz).")]
        [SerializeField] private float tiltFrequency = 9f;

        private Vector3 _carCenter;
        private float _carSize;

        private RawImage _display;
        private Camera _cam;
        private Light _key, _fill, _rim;
        private Transform _stage;
        private GameObject _car;
        private Transform _body;
        private Vector3 _bodyBaseLocalPos;
        private RenderTexture _rt;
        private float _yaw = 150f;
        private bool _dragging;

        private void Start()
        {
            _display = GetComponent<RawImage>();
            _display.color = Color.white;
            SetupStage();
            var catalog = Resources.Load<CarCatalog>("CarCatalog");
            GameObject car = GarageProgress.SelectedPrefab(catalog);
            if (car == null)
            {
                var gs = Resources.Load<GameSettings>("GameSettings");
                car = gs != null ? gs.playerCar : null;
            }
            if (car == null) Debug.LogWarning("CarShowcase: gösterilecek araç yok (CarCatalog ya da GameSettings).");
            Show(car);
        }

        private void SetupStage()
        {
            _stage = new GameObject("CarShowcaseStage").transform;
            _stage.position = new Vector3(3000f, -1000f, 3000f);

            _rt = new RenderTexture(resolution, resolution, 24, RenderTextureFormat.ARGB32);
            _rt.antiAliasing = 4;   // kenarlar pürüzsüz
            _rt.Create();
            _display.texture = _rt;

            var camGo = new GameObject("ShowcaseCam");
            camGo.transform.SetParent(_stage);
            _cam = camGo.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = background;
            _cam.fieldOfView = 32f;
            _cam.nearClipPlane = 0.03f;
            _cam.farClipPlane = 200f;
            _cam.cullingMask = ~0;
            _cam.targetTexture = _rt;

            // 3 noktalı aydınlatma (açılar sabit; parlaklık/renk Inspector'dan ayarlanır)
            _key  = MakeLight("Key",  new Vector3(28f, 135f, 0f));
            _fill = MakeLight("Fill", new Vector3(16f, -35f, 0f));
            _rim  = MakeLight("Rim",  new Vector3(-16f, -150f, 0f));
            ApplyLights();
        }

        private Light MakeLight(string label, Vector3 euler)
        {
            var lgo = new GameObject("Showcase_" + label);
            lgo.transform.SetParent(_stage);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Directional;
            l.cullingMask = ~0;
            l.shadowStrength = 0.55f;
            lgo.transform.rotation = Quaternion.Euler(euler);
            return l;
        }

        // Inspector değerlerini ışıklara uygular (Play'de canlı).
        private void ApplyLights()
        {
            if (_key != null)  { _key.intensity = keyIntensity;   _key.color = keyColor; _key.shadows = keyShadows ? LightShadows.Soft : LightShadows.None; }
            if (_fill != null) { _fill.intensity = fillIntensity; _fill.color = fillColor; }
            if (_rim != null)  { _rim.intensity = rimIntensity;   _rim.color = rimColor; }
        }

        public void SetCar(GameObject prefab) => Show(prefab);

        private void Show(GameObject prefab)
        {
            if (_car != null) Destroy(_car);
            if (prefab == null) return;

            _car = Instantiate(prefab, _stage);
            foreach (var m in _car.GetComponentsInChildren<MonoBehaviour>(true)) if (m != null) m.enabled = false;
            var rb = _car.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;

            _car.transform.localPosition = Vector3.zero;
            _car.transform.localRotation = Quaternion.identity;
            _yaw = 150f;

            // Body child'ı bul (idle vibration sadece body'ye uygulanır)
            _body = _car.transform.Find("Body");
            if (_body == null)
            {
                // fallback: "body" (küçük harf) veya ilk child
                foreach (Transform ch in _car.transform)
                {
                    if (ch.name.IndexOf("body", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    { _body = ch; break; }
                }
            }

            if (_body != null) _bodyBaseLocalPos = _body.localPosition;

            FrameCamera();
        }

        private void FrameCamera()
        {
            Bounds b = new Bounds(_car.transform.position, Vector3.one);
            bool has = false;
            foreach (var r in _car.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || IsShadowPart(r.transform)) continue;
                if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
            }
            if (!has) { Debug.LogWarning("CarShowcase: araçta görünür mesh yok."); return; }

            // Prefab pivotları farklı yüksekliklerde olabilir. Araçların gerçek
            // render mesh tabanını showcase sahnesinin ortak zeminine hizala.
            Vector3 groundOffset = Vector3.up * (_stage.position.y - b.min.y);
            _car.transform.position += groundOffset;
            b.center += groundOffset;

            _carCenter = b.center;
            _carSize = Mathf.Max(0.01f, b.extents.magnitude); // sınır küresi yarıçapı -> tüm araçlar aynı boyutta ve dönüşten bağımsız görünür
            PositionCamera();
            _cam.Render();
        }

        private static bool IsShadowPart(Transform item)
        {
            for (Transform current = item; current != null; current = current.parent)
                if (string.Equals(current.name, "Shadow", System.StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private void PositionCamera()
        {
            if (_cam == null || _carSize <= 0f) return;
            Vector3 target = _carCenter + Vector3.up * (_carSize * lookHeightFactor);
            Vector3 dir = Quaternion.Euler(viewPitch, viewYaw, 0f) * Vector3.back;
            _cam.transform.position = target + dir * (_carSize * distanceFactor);
            _cam.transform.LookAt(target);
            _cam.fieldOfView = fieldOfView;
        }

        private void Update()
        {
            ApplyLights();
            if (_car == null) return;
            if (!_dragging) _yaw += autoRotateSpeed * Time.deltaTime;
            _car.transform.localRotation = Quaternion.Euler(0f, _yaw, 0f);

            // idle vibration — sadece Body child'a uygulanır (tekerlekler sabit kalır)
            if (idleVibration && _body != null)
            {
                float t = Time.time;
                float y = Mathf.Sin(t * vibeFrequency * Mathf.PI * 2f) * vibeAmplitude;
                float x = Mathf.Sin(t * shakeFrequency * Mathf.PI * 2f + 1.3f) * shakeAmplitude;
                float z = Mathf.Cos(t * shakeFrequency * Mathf.PI * 2f + 2.7f) * shakeAmplitude;
                _body.localPosition = _bodyBaseLocalPos + new Vector3(x, y, z);
            }
            PositionCamera();
        }

        public void OnBeginDrag(PointerEventData e) => _dragging = true;
        public void OnEndDrag(PointerEventData e) => _dragging = false;
        public void OnDrag(PointerEventData e) => _yaw -= e.delta.x * dragSpeed;

        private void OnDestroy()
        {
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            if (_stage != null) Destroy(_stage.gameObject);
        }
    }
}
