using UnityEngine;
using UnityEngine.UI;

namespace AracPark
{
    public enum ControlScheme { Buttons = 0, Wheel = 1 }

    /// <summary>
    /// Kontrol modunu yönetir: Butonlar <-> Direksiyon+Pedal. Seçim PlayerPrefs'e kaydedilir.
    /// Ayar menüsündeki butona Toggle / SetButtons / SetWheel bağla.
    /// </summary>
    public class ControlSchemeManager : MonoBehaviour
    {
        [Tooltip("Buton modundaki UI grubu (gaz/fren/sol/sağ).")]
        [SerializeField] private GameObject buttonsGroup;
        [Tooltip("Direksiyon modundaki UI grubu (direksiyon + pedallar).")]
        [SerializeField] private GameObject wheelGroup;
        [Tooltip("Kayıt yoksa başlangıç modu.")]
        [SerializeField] private ControlScheme defaultScheme = ControlScheme.Buttons;
        [Header("Mode Toggle görselleri")]
        [SerializeField] private Image modeToggleImage;
        [SerializeField] private Sprite buttonsModeSprite;
        [SerializeField] private Sprite wheelModeSprite;

        private const string KEY = "arac_control_scheme";
        public ControlScheme Current { get; private set; }

        public void Setup(GameObject buttons, GameObject wheel, Image toggleImage = null, Sprite buttonsSprite = null, Sprite steeringSprite = null)
        {
            buttonsGroup = buttons;
            wheelGroup = wheel;
            if (toggleImage != null) modeToggleImage = toggleImage;
            if (buttonsSprite != null) buttonsModeSprite = buttonsSprite;
            if (steeringSprite != null) wheelModeSprite = steeringSprite;
        }

        private void Start()
        {
            if (modeToggleImage == null)
            {
                var toggle = transform.Find("Btn_ModeToggle");
                if (toggle != null) modeToggleImage = toggle.GetComponent<Image>();
            }
            Apply((ControlScheme)PlayerPrefs.GetInt(KEY, (int)defaultScheme));
        }

        public void SetScheme(ControlScheme scheme)
        {
            Apply(scheme);
            PlayerPrefs.SetInt(KEY, (int)scheme);
            PlayerPrefs.Save();
        }

        public void Toggle() => SetScheme(Current == ControlScheme.Buttons ? ControlScheme.Wheel : ControlScheme.Buttons);
        public void SetButtons() => SetScheme(ControlScheme.Buttons);
        public void SetWheel() => SetScheme(ControlScheme.Wheel);

        private void Apply(ControlScheme scheme)
        {
            Current = scheme;
            if (buttonsGroup != null) buttonsGroup.SetActive(scheme == ControlScheme.Buttons);
            if (wheelGroup != null) wheelGroup.SetActive(scheme == ControlScheme.Wheel);
            if (modeToggleImage != null)
            {
                var sprite = scheme == ControlScheme.Wheel ? wheelModeSprite : buttonsModeSprite;
                if (sprite != null) modeToggleImage.sprite = sprite;
                modeToggleImage.preserveAspect = true;
                modeToggleImage.color = Color.white;
            }
        }
    }
}
