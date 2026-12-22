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
    /// Menü: "Araç Park > Oyun Akışı Kur (Win/Fail + Park Yeri)".
    /// Obstacles layer'ı + araç çarpışma algısı + park alanı + Win/Fail panelleri + GameManager.
    /// </summary>
    public static class GameFlowSetup
    {
        [MenuItem("Araç Park/Oyun Akışı Kur (Win-Fail + Park Yeri)")]
        public static void Build()
        {
            int obstacleLayer = EnsureLayer("Obstacles");
            LayerMask mask = obstacleLayer >= 0 ? (1 << obstacleLayer) : 0;

            // Araca çarpışma algısı ekle
            var car = Object.FindFirstObjectByType<CarController>();
            if (car != null)
            {
                var oc = car.GetComponent<ObstacleCollision>();
                if (oc == null) oc = car.gameObject.AddComponent<ObstacleCollision>();
                oc.SetObstacleLayers(mask);
            }
            else Debug.LogWarning("Araç Park: Sahnede CarController bulunamadı, çarpışma algısı eklenmedi. Önce 'Test Aracı + Sahne Kur' çalıştır.");

            // Park alanı
            CreateParkingSpot();

            // EventSystem + panel canvas
            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var canvasGo = new GameObject("GameUICanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10; // kontrollerin ÜstÜnde
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            var gm = canvasGo.AddComponent<GameManager>();

            var winPanel = BuildWinPanel(canvasGo.transform, gm);
            var failPanel = BuildFailPanel(canvasGo.transform, gm);
            gm.Setup(winPanel, failPanel);

            winPanel.SetActive(false);
            failPanel.SetActive(false);

            Selection.activeGameObject = canvasGo;
            Debug.Log("Araç Park: Oyun akışı kuruldu. Engelleri 'Obstacles' layer'ına al; park alanına hizalı durunca kazanırsın.");
        }

        private static void CreateParkingSpot()
        {
            var go = new GameObject("ParkingSpot", typeof(BoxCollider), typeof(ParkingSpot));
            go.transform.position = new Vector3(6f, 0.5f, 6f);
            var box = go.GetComponent<BoxCollider>();
            box.size = new Vector3(2.4f, 1f, 5f);
            box.isTrigger = true;

            // Zemin işareti (yeşil, yatık quad)
            var decal = GameObject.CreatePrimitive(PrimitiveType.Quad);
            decal.name = "Decal";
            Object.DestroyImmediate(decal.GetComponent<Collider>());
            decal.transform.SetParent(go.transform, false);
            decal.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            decal.transform.localPosition = new Vector3(0f, -0.49f, 0f);
            decal.transform.localScale = new Vector3(2.4f, 5f, 1f);
            var sh = Shader.Find("Sprites/Default");
            if (sh != null)
            {
                var r = decal.GetComponent<Renderer>();
                r.sharedMaterial = new Material(sh) { color = new Color(0.2f, 0.9f, 0.35f, 0.5f) };
            }
        }

        private static GameObject BuildWinPanel(Transform parent, GameManager gm)
        {
            var panel = MakePanel(parent, "WinPanel", new Color(0f, 0f, 0f, 0.6f));
            panel.SetActive(false);
            var title = MakeText(panel.transform, "Title", "PARK TAMAM!", 90, new Vector2(0f, 300f), new Vector2(900f, 200f), new Color(0.3f, 1f, 0.4f));
            var stars = MakeText(panel.transform, "Stars", "☆☆☆", 58, new Vector2(0f, 140f), new Vector2(900f, 100f), new Color(1f, 0.82f, 0.25f));

            var goldGo = MakeText(panel.transform, "Gold", "+0 Gold", 56, new Vector2(0f, 35f), new Vector2(900f, 120f), Color.white);
            var winLogic = panel.AddComponent<WinPanel>();
            winLogic.levelCompleteText = title.GetComponent<TMP_Text>();
            winLogic.starsText = stars.GetComponent<TMP_Text>();
            winLogic.goldText = goldGo.GetComponent<TMP_Text>();

            MakeButton(panel.transform, "Btn_Next", "SONRAKİ", new Vector2(170f, -250f), new Vector2(300f, 140f), new Color(0.25f, 0.8f, 0.35f), gm.NextLevel);
            MakeButton(panel.transform, "Btn_Retry", "TEKRAR", new Vector2(-170f, -250f), new Vector2(300f, 140f), new Color(0.3f, 0.5f, 0.9f), gm.Restart);
            return panel;
        }

        private static GameObject BuildFailPanel(Transform parent, GameManager gm)
        {
            var panel = MakePanel(parent, "FailPanel", new Color(0.3f, 0f, 0f, 0.65f));
            MakeText(panel.transform, "Title", "ÇARPTIN!", 90, new Vector2(0f, 250f), new Vector2(900f, 200f), new Color(1f, 0.4f, 0.4f));
            MakeButton(panel.transform, "Btn_Retry", "TEKRAR DENE", new Vector2(0f, -200f), new Vector2(420f, 150f), new Color(0.9f, 0.35f, 0.3f), gm.Restart);
            return panel;
        }

        // ---------- yardımcılar ----------

        private static GameObject MakePanel(Transform parent, string name, Color bg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = bg;
            return go;
        }

        private static GameObject MakeText(Transform parent, string name, string text, int size, Vector2 pos, Vector2 dim, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = dim; rt.anchoredPosition = pos;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = col; t.alignment = TextAlignmentOptions.Center;
            t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return go;
        }

        private static void MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color col, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition = pos;
            go.GetComponent<Image>().color = col;
            MakeText(rt, "Label", label, 44, Vector2.zero, size, Color.white);
            UnityEventTools.AddPersistentListener(go.GetComponent<Button>().onClick, onClick);
        }

        private static int EnsureLayer(string layerName)
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (asset.Length == 0) return -1;
            var tagManager = new SerializedObject(asset[0]);
            var layers = tagManager.FindProperty("layers");

            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == layerName) return i;

            for (int i = 8; i < layers.arraySize; i++)
            {
                var sp = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(sp.stringValue))
                {
                    sp.stringValue = layerName;
                    tagManager.ApplyModifiedProperties();
                    return i;
                }
            }
            Debug.LogWarning("Araç Park: Boş layer slotu yok, 'Obstacles' eklenemedi. Elle ekleyip maskeyi ayarla.");
            return -1;
        }
    }
}
#endif
