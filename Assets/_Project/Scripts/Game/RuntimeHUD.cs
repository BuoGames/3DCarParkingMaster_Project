using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

namespace AracPark
{
    /// <summary>Oyun içi Win/Fail panellerini runtime'da koddan kurar.</summary>
    public static class RuntimeHUD
    {
        public static (GameObject win, GameObject fail) Build(GameManager gm)
        {
            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var go = new GameObject("GameHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1080, 1920);
            sc.matchWidthOrHeight = 0.5f;

            var win = Panel(go.transform, "WinPanel", new Color(0, 0, 0, 0.6f));
            win.SetActive(false);
            var heading = Label(win.transform, "PARK TAMAM!", 70, new Vector2(0, 280), new Color(0.3f, 1f, 0.45f));
            var stars = Label(win.transform, "☆☆☆", 48, new Vector2(0, 70), new Color(1f, 0.82f, 0.25f));
            var gold = Label(win.transform, "+0 Gold", 46, new Vector2(0, 150), Color.white);
            var winLogic = win.AddComponent<WinPanel>();
            winLogic.levelCompleteText = heading.GetComponent<TMP_Text>();
            winLogic.starsText = stars.GetComponent<TMP_Text>();
            winLogic.goldText = gold.GetComponent<TMP_Text>();
            Button(win.transform, "TEKRAR", new Vector2(-180, -210), new Color(0.3f, 0.5f, 0.9f), gm.Restart);
            Button(win.transform, "SONRAKİ", new Vector2(180, -210), new Color(0.25f, 0.8f, 0.35f), gm.NextLevel);

            var fail = Panel(go.transform, "FailPanel", new Color(0.3f, 0f, 0f, 0.66f));
            Label(fail.transform, "ÇARPTIN!", 70, new Vector2(0, 220), new Color(1f, 0.45f, 0.45f));
            Button(fail.transform, "TEKRAR DENE", new Vector2(0, -170), new Color(0.9f, 0.35f, 0.3f), gm.Restart);

            win.SetActive(false);
            fail.SetActive(false);
            DailyChallengeHUD.Ensure(go.transform);
            return (win, fail);
        }

        static GameObject Panel(Transform parent, string name, Color bg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = bg;
            return go;
        }

        static GameObject Label(Transform parent, string text, int size, Vector2 pos, Color col)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(900, size + 30); rt.anchoredPosition = pos;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = col; t.alignment = TextAlignmentOptions.Center;
            t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Overflow;
            return go;
        }

        static void Button(Transform parent, string label, Vector2 pos, Color col, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(320, 130); rt.anchoredPosition = pos;
            go.GetComponent<Image>().color = col;
            go.GetComponent<Button>().onClick.AddListener(onClick);
            Label(go.transform, label, 40, Vector2.zero, Color.white);
        }
    }
}
