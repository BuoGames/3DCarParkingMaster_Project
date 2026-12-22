using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Görsel tekerlekler. Ön tekerlekler aracın GERÇEK direksiyon açısını kullanır
    /// (CarController.CurrentSteerAngle) -> araçla birebir uyumlu. Hepsi hıza göre yuvarlanır.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class CarWheels : MonoBehaviour
    {
        [Tooltip("Araç fiziği. Boş bırakırsan üst objede otomatik aranır.")]
        [SerializeField] private CarController car;

        [Header("Tekerlek kökleri (identity rotasyonlu olmalı)")]
        [Tooltip("Sol ön tekerlek kökü. Kendi modelini bunun altına child koyabilirsin.")]
        [SerializeField] private Transform frontLeft;
        [Tooltip("Sağ ön tekerlek kökü.")]
        [SerializeField] private Transform frontRight;
        [Tooltip("Sol arka tekerlek kökü.")]
        [SerializeField] private Transform rearLeft;
        [Tooltip("Sağ arka tekerlek kökü.")]
        [SerializeField] private Transform rearRight;

        [Header("Görsel")]
        [Tooltip("Tekerlek yarıçapı (m). Yuvarlanma dönme hızını belirler (sadece görsel).")]
        [SerializeField] private float wheelRadius = 0.3f;

        private float _spin;
        private TrafficCarBase _traffic;

        public void Setup(CarController c, Transform fl, Transform fr, Transform rl, Transform rr)
        {
            car = c; frontLeft = fl; frontRight = fr; rearLeft = rl; rearRight = rr;
        }

        private void Awake()
        {
            if (car == null) car = GetComponentInParent<CarController>();
            _traffic = GetComponentInParent<TrafficCarBase>();
        }

        private void Update()
        {
            // Lazy lookup — TrafficCarBase runtime'da AddComponent ile ekleniyor
            if (_traffic == null) _traffic = GetComponentInParent<TrafficCarBase>();

            float steerAngle;
            float fwdSpeed;
            if (_traffic != null && _traffic.enabled)
            {
                steerAngle = _traffic.SteerAngle;
                fwdSpeed = _traffic.ForwardSpeed;
            }
            else if (car != null && car.enabled)
            {
                steerAngle = car.CurrentSteerAngle;
                fwdSpeed = car.ForwardSpeed;
            }
            else
            {
                steerAngle = 0f;
                fwdSpeed = 0f;
            }

            float circumference = 2f * Mathf.PI * Mathf.Max(0.05f, wheelRadius);
            float degPerSec = fwdSpeed / circumference * 360f;
            _spin += degPerSec * Time.deltaTime;
            if (_spin > 36000f) _spin -= 36000f;
            else if (_spin < -36000f) _spin += 36000f;

            Apply(frontLeft, steerAngle);
            Apply(frontRight, steerAngle);
            Apply(rearLeft, 0f);
            Apply(rearRight, 0f);
        }

        private void Apply(Transform w, float steerAngle)
        {
            if (w == null) return;
            w.localRotation = Quaternion.Euler(0f, steerAngle, 0f) * Quaternion.Euler(_spin, 0f, 0f);
        }
    }
}
