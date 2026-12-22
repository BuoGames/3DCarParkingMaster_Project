using UnityEngine;
using UnityEngine.EventSystems;

namespace AracPark
{
    public enum CarButtonAction { Gas, Brake, Left, Right }

    /// <summary>
    /// Basılı tutuldukça aktif araca girdi gönderir (parmak çekilince bırakır).
    /// Hem buton modundaki 4 buton hem de direksiyon modundaki gaz/fren pedalı için.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UIHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [Tooltip("Bu butonun yaptığı iş.")]
        [SerializeField] private CarButtonAction action = CarButtonAction.Gas;

        public void SetAction(CarButtonAction a) => action = a;

        public void OnPointerDown(PointerEventData e) => Send(true);
        public void OnPointerUp(PointerEventData e) => Send(false);
        private void OnDisable() => Send(false);

        private void Send(bool pressed)
        {
            var ci = CarInput.GetActive();
            if (ci == null) return;
            switch (action)
            {
                case CarButtonAction.Gas:   ci.SetGas(pressed);   break;
                case CarButtonAction.Brake: ci.SetBrake(pressed); break;
                case CarButtonAction.Left:  ci.SetLeft(pressed);  break;
                case CarButtonAction.Right: ci.SetRight(pressed); break;
            }
        }
    }
}
