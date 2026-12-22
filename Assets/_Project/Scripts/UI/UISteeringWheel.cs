using UnityEngine;
using UnityEngine.EventSystems;

namespace AracPark
{
    /// <summary>
    /// Direksiyon UI: parmağı direksiyonun etrafında çevirerek döndürürsün.
    /// Kümülatif açı takibi ile büyük açılarda flip/ters dönme olmaz.
    /// -1..1 normalize edip aktif araca gönderir; bırakılınca merkeze döner.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UISteeringWheel : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Tooltip("Direksiyonun azami çevrilme açısı (derece). 90 = tam kilit.")]
        [SerializeField] private float maxAngle = 90f;
        [Tooltip("Bırakılınca merkeze dönüş hızı (derece/sn).")]
        [SerializeField] private float returnSpeed = 520f;
        [Tooltip("Direksiyonun ve çıkışın yumuşatılması (sn). 0 = anında.")]
        [SerializeField] private float smoothing = 0.06f;
        [Tooltip("Merkezden bu orandaki iç bölgedeki dokunuşlar yok sayılır.")]
        [Range(0f, 0.9f)]
        [SerializeField] private float deadZone = 0.25f;
        [Tooltip("Direksiyon GÖRSELİNİN dönüş yönünü ters çevirir.")]
        [SerializeField] private bool invertWheelVisual = false;

        private RectTransform _rt;
        private readonly Vector3[] _corners = new Vector3[4];
        private float _targetAngle;   // sürüklemeyle belirlenen hedef açı
        private float _angle;         // yumuşatılmış görsel/çıkış açısı
        private float _vel;           // SmoothDamp hızı
        private bool _held;
        private int _pointerId = int.MinValue;
        private bool _gripValid;
        private float _prevPointerAngle; // bir önceki frame'deki parmak açısı (kümülatif delta için)

        private void Awake() => _rt = GetComponent<RectTransform>();

        private float WheelRadiusPx(PointerEventData e)
        {
            _rt.GetWorldCorners(_corners);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(e.pressEventCamera, _corners[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(e.pressEventCamera, _corners[2]);
            return Mathf.Min(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y)) * 0.5f;
        }

        private bool PointerAngle(PointerEventData e, out float angle)
        {
            Vector2 center = RectTransformUtility.WorldToScreenPoint(e.pressEventCamera, _rt.position);
            Vector2 dir = e.position - center;
            angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float r = WheelRadiusPx(e);
            float radiusNorm = r > 0.01f ? dir.magnitude / r : 0f;
            return radiusNorm >= deadZone;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (_held) return;
            _pointerId = e.pointerId;
            _held = true;
            _gripValid = PointerAngle(e, out _prevPointerAngle);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != _pointerId) return;
            _held = false;
            _gripValid = false;
            _pointerId = int.MinValue;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_held || e.pointerId != _pointerId) return;

            bool inside = PointerAngle(e, out float currentAngle);
            if (!inside) return;

            if (!_gripValid)
            {
                // Ölü bölgeden çıkış — sıçramasız yeniden kavra
                _prevPointerAngle = currentAngle;
                _gripValid = true;
                return;
            }

            // Kümülatif delta: her frame küçük bir delta ekle (flip olmaz)
            float delta = Mathf.DeltaAngle(_prevPointerAngle, currentAngle);
            _prevPointerAngle = currentAngle;

            _targetAngle = Mathf.Clamp(_targetAngle + delta, -maxAngle, maxAngle);
        }

        private void Update()
        {
            // Bırakılınca merkeze dön
            if (!_held)
                _targetAngle = Mathf.MoveTowards(_targetAngle, 0f, returnSpeed * Time.deltaTime);

            // Yumuşatma: SmoothDamp (normal float, açı normalizasyonu yok)
            if (smoothing > 0f)
                _angle = Mathf.SmoothDamp(_angle, _targetAngle, ref _vel, smoothing);
            else
                _angle = _targetAngle;

            // Direksiyon görseli
            _rt.localEulerAngles = new Vector3(0f, 0f, invertWheelVisual ? -_angle : _angle);

            // Araca steer gönder
            var ci = CarInput.GetActive();
            if (ci != null)
            {
                float steer = Mathf.Clamp(_angle / maxAngle, -1f, 1f);
                ci.SetSteerAxis(-steer);
            }
        }

        private void OnDisable()
        {
            var ci = CarInput.GetActive();
            if (ci != null) ci.SetSteerAxis(0f);
            _targetAngle = _angle = 0f; _vel = 0f;
        }
    }
}
