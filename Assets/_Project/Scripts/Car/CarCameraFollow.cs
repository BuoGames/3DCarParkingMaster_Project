using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Game sahnesindeki kameraya konur. Aktif aracı (CameraTarget) OTOMATİK bulur ve
    /// aracın boyuna göre mesafe/yükseklik ayarlayarak yumuşakça takip eder.
    ///
    /// ORBIT: Tek parmakla sürükle → kamera 360° yatay + dikey döner, bırakınca kalır.
    ///        Sadece orbitZone içindeki dokunuşlar orbit'i tetikler (atanmışsa).
    /// ZOOM:  İki parmakla pinch → önce uzaklaştır, sonra yakınlaştır (başlangıçtan yakına gidemez).
    /// </summary>
    public class CarCameraFollow : MonoBehaviour
    {
        [Tooltip("İsteğe bağlı elle hedef. Boş bırakırsan sahnedeki aktif aracı otomatik bulur.")]
        [SerializeField] private Transform manualTarget;

        [Header("Çerçeveleme (araç boyuna göre otomatik)")]
        [Tooltip("Araç boyunun kaç KATI geride dursun. Büyük = daha uzaktan bakar.")]
        [SerializeField] private float distanceFactor = 2.2f;
        [Tooltip("Araç boyunun kaç KATI yukarıda dursun. Büyük = daha tepeden bakar.")]
        [SerializeField] private float heightFactor = 1.6f;
        [Tooltip("En küçük araçlar için taban boyut (kamera fazla yakınlaşmasın).")]
        [SerializeField] private float minSize = 3f;

        [Header("Hareket")]
        [Tooltip("Takip yumuşaması (saniye). KÜÇÜK = daha sıkı/ani takip.")]
        [SerializeField] private float positionSmooth = 0.15f;
        [Tooltip("Açık: araç yönüne göre arkadan. Kapalı: sabit açı (araçla dönmez).")]
        [SerializeField] private bool followHeading = true;

        [Header("Orbit (Tek Parmak Döndürme)")]
        [Tooltip("Orbit'in aktif olacağı ekran alanı (RectTransform). Boşsa: UI dışı her yer.")]
        [SerializeField] private RectTransform orbitZone;
        [Tooltip("Yatay parmak hassasiyeti. BÜYÜK = daha hızlı döner.")]
        [SerializeField] private float orbitSensitivity = 0.25f;
        [Tooltip("Dikey parmak hassasiyeti.")]
        [SerializeField] private float orbitPitchSensitivity = 0.15f;
        [Tooltip("Orbit dönme yumuşaması. KÜÇÜK = daha ani.")]
        [SerializeField] private float orbitSmooth = 0.08f;
        [Tooltip("Minimum pitch açısı (derece). 10 = neredeyse arkadan.")]
        [SerializeField] private float minPitchAngle = 10f;
        [Tooltip("Maksimum pitch açısı (derece). 85 = neredeyse tam tepeden.")]
        [SerializeField] private float maxPitchAngle = 85f;
        [Tooltip("Başlangıç pitch açısı (derece).")]
        [SerializeField] private float defaultPitchAngle = 35f;

        [Header("Zoom (Çift Parmak Pinch)")]
        [Tooltip("Pinch hassasiyeti. BÜYÜK = daha hızlı zoom.")]
        [SerializeField] private float pinchSensitivity = 0.01f;
        [Tooltip("Başlangıç mesafesinden en fazla ne kadar uzaklaşabilir (çarpan).")]
        [SerializeField] private float maxZoomOut = 3f;
        [Tooltip("Zoom yumuşaması.")]
        [SerializeField] private float zoomSmooth = 0.1f;

        [Header("Duvar çarpışması (kamera binaya girmesin)")]
        [Tooltip("Kameranın çarpacağı layer'lar.")]
        [SerializeField] private LayerMask collisionMask = ~0;
        [Tooltip("Çarpışma küresinin yarıçapı.")]
        [SerializeField] private float collisionRadius = 0.28f;
        [Tooltip("Duvardan bırakılacak ekstra boşluk.")]
        [SerializeField] private float collisionBuffer = 0.3f;
        [Tooltip("Kameranın araca en fazla ne kadar yaklaşacağı.")]
        [SerializeField] private float minDistance = 1.2f;

        private Vector3 _vel;
        private readonly RaycastHit[] _hitBuf = new RaycastHit[8];
        private Transform _targetBeforeReplay;
        private bool _replayFollow;

        // ---- Orbit state (yaw) ----
        private float _orbitAngle;
        private float _orbitTarget;
        private float _orbitVel;

        // ---- Orbit state (pitch) ----
        private float _pitchAngle;
        private float _pitchTarget;
        private float _pitchVel;

        // ---- Drag state ----
        private bool  _isDragging;
        private int   _dragFingerId = -1;
        private float _prevPointerX;
        private float _prevPointerY;

        // ---- Zoom state ----
        private float _zoomMultiplier = 1f;
        private float _zoomTarget     = 1f;
        private float _zoomVel;
        private float _maxReachedZoom = 1f;
        private bool  _isPinching;
        private float _prevPinchDist;

        // ---- orbitZone kamera referansı ----
        private Camera _uiCamera;

        public void SetTarget(Transform t) => manualTarget = t;

        public void BeginReplayFollow(Transform target)
        {
            if (!_replayFollow) _targetBeforeReplay = manualTarget;
            _replayFollow = true;
            manualTarget = target;
        }

        public void EndReplayFollow()
        {
            if (!_replayFollow) return;
            manualTarget = _targetBeforeReplay;
            _targetBeforeReplay = null;
            _replayFollow = false;
        }

        public void ResetOrbit()
        {
            _orbitAngle = 0f; _orbitTarget = 0f; _orbitVel = 0f;
            _pitchAngle = defaultPitchAngle; _pitchTarget = defaultPitchAngle; _pitchVel = 0f;
            _isDragging = false; _dragFingerId = -1;
            _zoomMultiplier = 1f; _zoomTarget = 1f; _zoomVel = 0f;
            _maxReachedZoom = 1f; _isPinching = false;
        }

        private void Start()
        {
            _pitchAngle = defaultPitchAngle;
            _pitchTarget = defaultPitchAngle;

            // orbitZone varsa, Canvas'ın kamerasını bul (Overlay → null)
            if (orbitZone != null)
            {
                var canvas = orbitZone.GetComponentInParent<Canvas>();
                if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    _uiCamera = canvas.worldCamera;
            }
        }

        private void Update()
        {
            HandleInput();

            _orbitAngle = Mathf.SmoothDamp(_orbitAngle, _orbitTarget, ref _orbitVel, orbitSmooth);
            _pitchAngle = Mathf.SmoothDamp(_pitchAngle, _pitchTarget, ref _pitchVel, orbitSmooth);
            _zoomMultiplier = Mathf.SmoothDamp(_zoomMultiplier, _zoomTarget, ref _zoomVel, zoomSmooth);
        }

        /// <summary>
        /// Dokunuş/tıklama orbit alanı içinde mi kontrolü.
        /// orbitZone atanmışsa: sadece o RectTransform'un içindeki dokunuşlar geçerli.
        /// orbitZone atanmamışsa: UI üzerinde olmayan her dokunuş geçerli (eski davranış).
        /// </summary>
        private bool IsOrbitAllowed(Vector2 screenPos, int pointerId)
        {
            if (orbitZone != null)
            {
                // Dokunuş orbit alanı içinde mi?
                return RectTransformUtility.RectangleContainsScreenPoint(
                    orbitZone, screenPos, _uiCamera);
            }

            // orbitZone yok → UI üzerinde değilse izin ver
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return true;
            return !es.IsPointerOverGameObject(pointerId);
        }

        private void HandleInput()
        {
            int touchCount = Input.touchCount;

            // ============ ÇİFT PARMAK: PINCH ZOOM ============
            if (touchCount >= 2)
            {
                _isDragging = false; _dragFingerId = -1;

                Touch t0 = Input.GetTouch(0);
                Touch t1 = Input.GetTouch(1);

                // orbitZone varsa: en az bir parmak zone içinde olmalı
                if (orbitZone != null
                    && !RectTransformUtility.RectangleContainsScreenPoint(orbitZone, t0.position, _uiCamera)
                    && !RectTransformUtility.RectangleContainsScreenPoint(orbitZone, t1.position, _uiCamera))
                {
                    _isPinching = false;
                    return;
                }

                float dist = Vector2.Distance(t0.position, t1.position);

                if (!_isPinching)
                {
                    _isPinching = true;
                    _prevPinchDist = dist;
                }
                else
                {
                    float delta = dist - _prevPinchDist;
                    _prevPinchDist = dist;

                    float newZoom = _zoomTarget - delta * pinchSensitivity;
                    newZoom = Mathf.Clamp(newZoom, 1f, maxZoomOut);

                    if (newZoom > _maxReachedZoom)
                        _maxReachedZoom = newZoom;

                    _zoomTarget = newZoom;
                }
                return;
            }
            else
            {
                _isPinching = false;
            }

            // ============ TEK PARMAK: ORBIT (YAW + PITCH) ============
            if (touchCount == 1)
            {
                Touch touch = Input.GetTouch(0);

                if (!_isDragging && touch.phase == TouchPhase.Began
                    && IsOrbitAllowed(touch.position, touch.fingerId))
                {
                    _isDragging = true;
                    _dragFingerId = touch.fingerId;
                    _prevPointerX = touch.position.x;
                    _prevPointerY = touch.position.y;
                }
                else if (_isDragging && touch.fingerId == _dragFingerId)
                {
                    if (touch.phase == TouchPhase.Moved)
                    {
                        float dx = touch.position.x - _prevPointerX;
                        float dy = touch.position.y - _prevPointerY;

                        _orbitTarget += dx * orbitSensitivity;
                        _pitchTarget -= dy * orbitPitchSensitivity;
                        _pitchTarget = Mathf.Clamp(_pitchTarget, minPitchAngle, maxPitchAngle);

                        _prevPointerX = touch.position.x;
                        _prevPointerY = touch.position.y;
                    }
                    else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        _isDragging = false;
                        _dragFingerId = -1;
                    }
                }
                return;
            }

            // ============ PC/EDITOR: MOUSE ============
            if (Input.GetMouseButtonDown(0) && IsOrbitAllowed(Input.mousePosition, -1))
            {
                _isDragging = true;
                _prevPointerX = Input.mousePosition.x;
                _prevPointerY = Input.mousePosition.y;
            }
            else if (Input.GetMouseButton(0) && _isDragging)
            {
                float dx = Input.mousePosition.x - _prevPointerX;
                float dy = Input.mousePosition.y - _prevPointerY;

                _orbitTarget += dx * orbitSensitivity;
                _pitchTarget -= dy * orbitPitchSensitivity;
                _pitchTarget = Mathf.Clamp(_pitchTarget, minPitchAngle, maxPitchAngle);

                _prevPointerX = Input.mousePosition.x;
                _prevPointerY = Input.mousePosition.y;
            }
            else if (Input.GetMouseButtonUp(0))
            {
                _isDragging = false;
            }

            // PC scroll wheel → zoom
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                float newZoom = _zoomTarget - scroll * 5f;
                newZoom = Mathf.Clamp(newZoom, 1f, maxZoomOut);
                if (newZoom > _maxReachedZoom) _maxReachedZoom = newZoom;
                _zoomTarget = newZoom;
            }
        }

        private void LateUpdate()
        {
            Transform t = ResolveTarget(out float size, out Vector3 focus);
            if (t == null) return;

            size = Mathf.Max(size, minSize);

            float df = distanceFactor;
            float hf = heightFactor;
            var activeCam = CameraTarget.Active;
            if (activeCam != null && activeCam.OverrideCamera)
            {
                df = activeCam.CameraDistanceFactor;
                hf = activeCam.CameraHeightFactor;
            }

            float pitchRad = _pitchAngle * Mathf.Deg2Rad;
            float horizontalDist = size * df * _zoomMultiplier * Mathf.Cos(pitchRad);
            float verticalDist   = size * df * _zoomMultiplier * Mathf.Sin(pitchRad);

            float pitchT = Mathf.InverseLerp(minPitchAngle, maxPitchAngle, _pitchAngle);
            float baseHeight = size * hf * _zoomMultiplier;
            float finalHeight = Mathf.Lerp(baseHeight, verticalDist, pitchT);

            Vector3 baseBack = followHeading ? -t.forward : Vector3.back;
            baseBack.y = 0f;
            if (baseBack.sqrMagnitude < 0.0001f) baseBack = Vector3.back; else baseBack.Normalize();

            Quaternion orbitRot = Quaternion.AngleAxis(_orbitAngle, Vector3.up);
            Vector3 back = orbitRot * baseBack;

            Vector3 desired = focus + back * horizontalDist + Vector3.up * finalHeight;

            Vector3 fromFocus = desired - focus;
            float wantDist = fromFocus.magnitude;
            Vector3 camDir = wantDist > 0.001f ? fromFocus / wantDist : -Vector3.forward;
            float allowedDist = wantDist;
            if (wantDist > 0.01f)
            {
                int n = Physics.SphereCastNonAlloc(focus, collisionRadius, camDir, _hitBuf, wantDist, collisionMask, QueryTriggerInteraction.Ignore);
                float nearest = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    var h = _hitBuf[i];
                    if (h.distance <= 0.001f) continue;
                    if (t != null && (h.transform == t || h.transform.IsChildOf(t))) continue;
                    if (h.distance < nearest) nearest = h.distance;
                }
                if (nearest < wantDist) allowedDist = Mathf.Max(minDistance, nearest - collisionBuffer);
            }
            Vector3 target = focus + camDir * allowedDist;

            float delta = _replayFollow ? Time.unscaledDeltaTime : Time.deltaTime;
            Vector3 next = Vector3.SmoothDamp(transform.position, target, ref _vel, positionSmooth, Mathf.Infinity, delta);
            Vector3 nd = next - focus;
            if (nd.sqrMagnitude > allowedDist * allowedDist) next = focus + nd.normalized * allowedDist;
            transform.position = next;
            transform.LookAt(focus);
        }

        private Transform ResolveTarget(out float size, out Vector3 focus)
        {
            if (manualTarget != null)
            {
                size = minSize;
                focus = manualTarget.position + Vector3.up * 0.5f;
                return manualTarget;
            }

            var active = CameraTarget.Active;
            if (active != null)
            {
                size = active.Size;
                focus = active.FocusPoint;
                return active.transform;
            }

            size = minSize;
            focus = Vector3.zero;
            return null;
        }
    }
}
