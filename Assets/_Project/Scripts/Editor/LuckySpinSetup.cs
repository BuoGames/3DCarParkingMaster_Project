#if UNITY_EDITOR
using AracPark;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class LuckySpinSetup
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";

    [MenuItem("Araç Park/Mevcut Şans Çarkını Bağla")]
    public static void ConfigureExistingWheel()
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        try
        {
            var panel = FindInScene(scene, "LuckySpinPanel");
            var window = FindDirect(panel, "Window");
            var wheelArt = FindDirect(window, "Wheel");
            var spinButtonObject = FindDirect(window, "Btn_Spin");
            var freeButtonObject = FindDirect(window, "Btn_WatchAd");
            var closeButtonObject = FindDirect(window, "Btn_Close");
            if (panel == null || window == null || wheelArt == null || spinButtonObject == null || freeButtonObject == null)
                throw new System.Exception("Existing LuckySpinPanel wheel or buttons could not be found.");
            if (panel.GetComponent<LuckySpinController>() != null)
                throw new System.Exception("LuckySpinController is already attached to LuckySpinPanel.");

            var slotIcons = new Image[8];
            var slotLabels = new TMP_Text[8];
            var spinRoot = MakeRect("WheelSpinRoot", window, Vector2.zero, ((RectTransform)wheelArt).sizeDelta);
            var wheelCenter = ((RectTransform)wheelArt).anchoredPosition;
            ((RectTransform)spinRoot).anchoredPosition = wheelCenter;

            // Move the existing wheel artwork and existing eight prize markers under one rotating parent.
            // SetParent(..., true) preserves their authored positions, sizes, and scales.
            wheelArt.SetParent(spinRoot, true);
            for (int i = 0; i < slotIcons.Length; i++)
            {
                var slot = FindDirect(window, "Slot_" + (i + 1));
                if (slot == null) throw new System.Exception("Existing Slot_" + (i + 1) + " is missing.");
                slot.SetParent(spinRoot, true);

                var slotRect = (RectTransform)slot;
                var iconTransform = FindDirect(slot, "RewardIcon");
                if (iconTransform == null)
                {
                    var iconRect = MakeRect("RewardIcon", slot, new Vector2(0f, 14f), new Vector2(38f, 38f));
                    var icon = iconRect.gameObject.AddComponent<Image>();
                    icon.color = Color.white;
                    icon.raycastTarget = false;
                    icon.preserveAspect = true;
                    slotIcons[i] = icon;
                }
                else slotIcons[i] = iconTransform.GetComponent<Image>();

                slotLabels[i] = slot.GetComponentInChildren<TMP_Text>(true);
                if (slotLabels[i] != null)
                {
                    var labelRect = (RectTransform)slotLabels[i].transform;
                    labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0.5f);
                    labelRect.pivot = new Vector2(0.5f, 0.5f);
                    labelRect.sizeDelta = new Vector2(Mathf.Min(78f, slotRect.sizeDelta.x - 6f), 22f);
                    labelRect.anchoredPosition = new Vector2(0f, -24f);
                    slotLabels[i].fontSize = 14f;
                    slotLabels[i].alignment = TextAlignmentOptions.Center;
                }
            }

            // Keep the existing rim, pointer, hub and authored button art in their current positions/layers.
            spinRoot.SetSiblingIndex(Mathf.Min(3, window.childCount - 1));
            var wheelBackground = FindDirect(window, "WheelBG");
            if (wheelBackground != null && spinRoot.GetSiblingIndex() <= wheelBackground.GetSiblingIndex())
                spinRoot.SetSiblingIndex(wheelBackground.GetSiblingIndex() + 1);

            var spinButton = FindButton(spinButtonObject);
            var freeButton = FindButton(freeButtonObject);
            var closeButton = closeButtonObject != null ? FindButton(closeButtonObject) : null;
            if (spinButton == null || freeButton == null)
                throw new System.Exception("Spin and Free Spin Buttons must have Button components.");

            var spinLabel = spinButtonObject.GetComponentInChildren<TMP_Text>(true);
            var freeLabel = freeButtonObject.GetComponentInChildren<TMP_Text>(true);
            if (spinLabel != null) spinLabel.text = "SPIN";
            if (freeLabel != null) freeLabel.text = "AD SPIN";
            var adBadge = FindDirect(window, "Badge_Ad");
            if (adBadge != null) adBadge.gameObject.SetActive(false);

            var status = MakeText("SpinStatus", window, "Spin every 12 hours • Ad spin every 3 minutes", 18f, new Vector2(680f, 28f), new Vector2(0f, -492f));
            status.alignment = TextAlignmentOptions.Center;
            var wallet = MakeText("SpinWallet", window, "GOLD 0     GEMS 0     FUEL 0", 16f, new Vector2(680f, 26f), new Vector2(0f, -524f));
            wallet.alignment = TextAlignmentOptions.Center;
            wallet.color = new Color(0.75f, 0.84f, 0.98f);

            var controller = panel.gameObject.AddComponent<LuckySpinController>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("wheel").objectReferenceValue = spinRoot;
            SetArray(serialized.FindProperty("rewardIcons"), slotIcons);
            SetArray(serialized.FindProperty("rewardLabels"), slotLabels);
            serialized.FindProperty("spinButton").objectReferenceValue = spinButton;
            serialized.FindProperty("spinButtonText").objectReferenceValue = spinLabel;
            serialized.FindProperty("freeSpinButton").objectReferenceValue = freeButton;
            serialized.FindProperty("freeSpinButtonText").objectReferenceValue = freeLabel;
            serialized.FindProperty("closeButton").objectReferenceValue = closeButton;
            serialized.FindProperty("statusText").objectReferenceValue = status;
            serialized.FindProperty("walletText").objectReferenceValue = wallet;
            ConfigureRewards(serialized.FindProperty("rewards"));
            serialized.ApplyModifiedPropertiesWithoutUndo();

            ClearPersistentListeners(spinButton);
            ClearPersistentListeners(freeButton);
            UnityEventTools.AddPersistentListener(spinButton.onClick, controller.SpinPaid);
            UnityEventTools.AddPersistentListener(freeButton.onClick, controller.SpinFree);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Lucky Spin: connected the existing wheel, prize slots, Spin button and daily Free Spin button.");
        }
        finally
        {
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void ConfigureRewards(SerializedProperty array)
    {
        array.arraySize = 8;
        int[] types = { 0, 1, 2, 3, 4, 5, 6, 1 };
        string[] labels = { "NEW CAR", "500", "50", "NO ADS 24H", "FUEL +5", "300 + 25", "TIME +30s", "1000" };
        int[] gold = { 0, 500, 0, 0, 0, 300, 0, 1000 };
        int[] gems = { 100, 0, 50, 0, 0, 25, 0, 0 };
        int[] fuel = { 0, 0, 0, 0, 5, 0, 0, 0 };
        int[] seconds = { 0, 0, 0, 0, 0, 0, 30, 0 };
        float[] weights = { 0.6f, 18f, 15f, 0f, 15f, 12f, 14f, 10f };
        for (int i = 0; i < array.arraySize; i++)
        {
            var item = array.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("type").enumValueIndex = types[i];
            item.FindPropertyRelative("label").stringValue = labels[i];
            item.FindPropertyRelative("icon").objectReferenceValue = null;
            item.FindPropertyRelative("goldAmount").intValue = gold[i];
            item.FindPropertyRelative("gemAmount").intValue = gems[i];
            item.FindPropertyRelative("fuelAmount").intValue = fuel[i];
            item.FindPropertyRelative("timeSeconds").intValue = seconds[i];
            item.FindPropertyRelative("weight").floatValue = weights[i];
            item.FindPropertyRelative("available").boolValue = i != 3;
        }
    }

    private static void SetArray(SerializedProperty array, Object[] objects)
    {
        array.arraySize = objects.Length;
        for (int i = 0; i < objects.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = objects[i];
    }

    private static void ClearPersistentListeners(Button button)
    {
        var click = button.onClick;
        for (int i = click.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(click, i);
    }

    private static Transform FindInScene(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (var item in transforms) if (item.name == name) return item;
        }
        return null;
    }

    private static Transform FindDirect(Transform parent, string name)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
            if (parent.GetChild(i).name == name) return parent.GetChild(i);
        return null;
    }

    private static Button FindButton(Transform root)
    {
        return root != null ? root.GetComponent<Button>() ?? root.GetComponentInChildren<Button>(true) : null;
    }

    private static RectTransform MakeRect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static TMP_Text MakeText(string name, Transform parent, string value, float fontSize, Vector2 size, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var text = go.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }
}
#endif
