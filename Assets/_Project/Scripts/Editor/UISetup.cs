#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

namespace AracPark
{
    /// <summary>
    /// Menü: "Araç Park > UI Kontrolleri Kur". Canvas + buton modu + direksiyon/pedal modu
    /// + mod değiştir butonu kurar, hepsini scriptlere bağlar. Girdi otomatik aktif araca gider.
    /// </summary>
    public static class UISetup
    {
        [MenuItem("Araç Park/UI Kontrolleri Kur")]
        public static void Build()
        {
            EnsureEventSystem();

            // Canvas
            var canvasGo = new GameObject("ControlCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            var manager = canvasGo.AddComponent<ControlSchemeManager>();

            // Gruplar
            var buttonsGroup = MakeFullRect(canvasGo.transform, "ButtonsGroup");
            var wheelGroup   = MakeFullRect(canvasGo.transform, "WheelGroup");

            // --- Buton modu ---
            MakeHold(buttonsGroup.transform, "Btn_Left",  CarButtonAction.Left,  new Vector2(0f,0f), new Vector2(175f,190f),  new Vector2(210f,210f), new Color(0.2f,0.5f,0.9f), "◄");
            MakeHold(buttonsGroup.transform, "Btn_Right", CarButtonAction.Right, new Vector2(0f,0f), new Vector2(425f,190f),  new Vector2(210f,210f), new Color(0.2f,0.5f,0.9f), "►");
            MakeHold(buttonsGroup.transform, "Btn_Brake", CarButtonAction.Brake, new Vector2(1f,0f), new Vector2(-425f,190f), new Vector2(210f,210f), new Color(0.9f,0.3f,0.25f), "FREN");
            MakeHold(buttonsGroup.transform, "Btn_Gas",   CarButtonAction.Gas,   new Vector2(1f,0f), new Vector2(-175f,190f), new Vector2(210f,210f), new Color(0.25f,0.8f,0.35f), "GAZ");

            // --- Direksiyon modu ---
            MakeWheel(wheelGroup.transform, "SteeringWheel", new Vector2(0f,0f), new Vector2(300f,320f), new Vector2(440f,440f));
            MakeHold(wheelGroup.transform, "Pedal_Brake", CarButtonAction.Brake, new Vector2(1f,0f), new Vector2(-420f,260f), new Vector2(230f,320f), new Color(0.9f,0.3f,0.25f), "FREN");
            MakeHold(wheelGroup.transform, "Pedal_Gas",   CarButtonAction.Gas,   new Vector2(1f,0f), new Vector2(-170f,260f), new Vector2(230f,320f), new Color(0.25f,0.8f,0.35f), "GAZ");

            var modeToggle = MakeSettingsButton(canvasGo.transform, manager);
            manager.Setup(
                buttonsGroup,
                wheelGroup,
                modeToggle.GetComponent<Image>(),
                LoadModeSprite("Mode_Icon_V2_0"),
                LoadModeSprite("Mode_Icon_V2_1"));
            wheelGroup.SetActive(false); // editörde buton modu görünsün; Play'de PlayerPrefs karar verir

            Selection.activeGameObject = canvasGo;
            Debug.Log("Araç Park: UI kontrolleri kuruldu (buton + direksiyon modu). Sağ üstteki MOD butonu modu değiştirir. Girdi otomatik aktif araca gider.");
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static GameObject MakeFullRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return go;
        }

        private static void MakeHold(Transform parent, string name, CarButtonAction action,
            Vector2 anchor, Vector2 pos, Vector2 size, Color col, string label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UIHoldButton));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition = pos;
            go.GetComponent<Image>().color = col;
            go.GetComponent<UIHoldButton>().SetAction(action);
            AddLabel(rt, label);
        }

        private static void MakeWheel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UISteeringWheel));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition = pos;
            go.GetComponent<Image>().color = new Color(0.25f, 0.25f, 0.28f, 0.9f);
            AddLabel(rt, "DİREKSİYON");
        }

        private static GameObject MakeSettingsButton(Transform parent, ControlSchemeManager manager)
        {
            var go = new GameObject("Btn_ModeToggle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(1f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(300f, 128.2f); rt.anchoredPosition = new Vector2(-180f, -120f);
            var image = go.GetComponent<Image>();
            image.color = Color.white;
            image.preserveAspect = true;
            var btn = go.GetComponent<Button>();
            UnityEventTools.AddPersistentListener(btn.onClick, manager.Toggle);
            return go;
        }

        private static Sprite LoadModeSprite(string spriteName)
        {
            const string path = "Assets/Texture/UI/Mode_Icon_V2.png";
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Sprite sprite && sprite.name == spriteName) return sprite;
            return null;
        }

        private static void AddLabel(RectTransform parent, string text)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = text;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;
            t.fontSize = 46;
            t.raycastTarget = false;
        }
    }
}
#endif
