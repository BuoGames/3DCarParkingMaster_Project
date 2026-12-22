#if UNITY_EDITOR
using System;
using AracPark;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MainMenuPanelsSetup
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private static readonly Color DimColor = new Color(0.015f, 0.035f, 0.075f, 0.76f);
    private static readonly Color WindowColor = new Color(0.055f, 0.09f, 0.15f, 1f);
    private static readonly Color AccentColor = new Color(0.17f, 0.48f, 0.98f, 1f);

    [MenuItem("Araç Park/Main Menu Panellerini Kur")]
    public static void Build()
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            MainMenuController controller = null;
            Transform canvasRoot = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (controller == null) controller = root.GetComponentInChildren<MainMenuController>(true);
                if (root.name == "MainMenuCanvas") canvasRoot = root.transform;
            }

            if (controller == null || canvasRoot == null)
                throw new InvalidOperationException("MainMenuCanvas or MainMenuController was not found in MainMenu scene.");
            if (canvasRoot.Find("MainMenuPanels") != null)
                throw new InvalidOperationException("MainMenuPanels already exists. Edit the existing panels in the scene instead of generating duplicates.");

            var panelRoot = new GameObject("MainMenuPanels", typeof(RectTransform));
            panelRoot.transform.SetParent(canvasRoot, false);
            Stretch((RectTransform)panelRoot.transform);

            var names = new[]
            {
                "Settings", "DailyRewards", "Missions", "Events", "Shop",
                "LuckySpin", "Leaderboard", "Trophies", "Cars", "Stars"
            };
            var titles = new[]
            {
                "SETTINGS", "DAILY REWARDS", "MISSIONS", "EVENTS", "SHOP",
                "LUCKY SPIN", "LEADERBOARD", "TROPHIES", "CARS", "STARS"
            };
            var descriptions = new[]
            {
                "Settings controls go here. Replace this placeholder with your UI.",
                "Daily reward content goes here. Replace this placeholder with your UI.",
                "Mission list goes here. Replace this placeholder with your UI.",
                "Event content goes here. Replace this placeholder with your UI.",
                "Gold and Gem offers go here. Replace this placeholder with your UI.",
                "Spin rewards go here. Replace this placeholder with your UI.",
                "Leaderboard content goes here. Replace this placeholder with your UI.",
                "Trophy collection goes here. Replace this placeholder with your UI.",
                "Car information goes here. The Garage button remains separate.",
                "Star records go here. Replace this placeholder with your UI."
            };

            var panels = new GameObject[names.Length];
            for (int i = 0; i < panels.Length; i++)
                panels[i] = MakePanel(panelRoot.transform, controller, names[i], titles[i], descriptions[i]);

            var so = new SerializedObject(controller);
            so.FindProperty("settingsPanel").objectReferenceValue = panels[0];
            so.FindProperty("dailyRewardsPanel").objectReferenceValue = panels[1];
            so.FindProperty("missionsPanel").objectReferenceValue = panels[2];
            so.FindProperty("eventsPanel").objectReferenceValue = panels[3];
            so.FindProperty("shopPanel").objectReferenceValue = panels[4];
            so.FindProperty("luckySpinPanel").objectReferenceValue = panels[5];
            so.FindProperty("leaderboardPanel").objectReferenceValue = panels[6];
            so.FindProperty("trophiesPanel").objectReferenceValue = panels[7];
            so.FindProperty("carsPanel").objectReferenceValue = panels[8];
            so.FindProperty("starsPanel").objectReferenceValue = panels[9];
            var array = so.FindProperty("menuPanels");
            array.arraySize = panels.Length;
            for (int i = 0; i < panels.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = panels[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Main Menu: created editable, closeable panels for all non-Garage menu actions.");
        }
        finally
        {
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static GameObject MakePanel(Transform parent, MainMenuController controller, string name, string title, string description)
    {
        var overlay = new GameObject(name + "Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        overlay.transform.SetParent(parent, false);
        Stretch((RectTransform)overlay.transform);
        var overlayImage = overlay.GetComponent<Image>();
        overlayImage.color = DimColor;
        overlayImage.raycastTarget = true;

        var window = new GameObject("Window", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        window.transform.SetParent(overlay.transform, false);
        var windowRect = (RectTransform)window.transform;
        windowRect.anchorMin = windowRect.anchorMax = new Vector2(0.5f, 0.5f);
        windowRect.pivot = new Vector2(0.5f, 0.5f);
        windowRect.sizeDelta = new Vector2(760f, 640f);
        var windowImage = window.GetComponent<Image>();
        windowImage.color = WindowColor;
        windowImage.raycastTarget = true;

        var titleText = MakeText("Title", window.transform, title, 42f, FontStyles.Bold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(610f, 66f));
        titleText.alignment = TextAlignmentOptions.Center;

        var close = new GameObject("CloseButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        close.transform.SetParent(window.transform, false);
        var closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-18f, -18f);
        closeRect.sizeDelta = new Vector2(56f, 56f);
        var closeImage = close.GetComponent<Image>();
        closeImage.color = AccentColor;
        var closeButton = close.GetComponent<Button>();
        closeButton.targetGraphic = closeImage;
        UnityEventTools.AddPersistentListener(closeButton.onClick, controller.ClosePanels);
        var closeText = MakeText("Label", close.transform, "×", 44f, FontStyles.Bold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        closeText.alignment = TextAlignmentOptions.Center;
        Stretch(closeText.rectTransform);

        var divider = new GameObject("Divider", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        divider.transform.SetParent(window.transform, false);
        var dividerRect = (RectTransform)divider.transform;
        dividerRect.anchorMin = dividerRect.anchorMax = new Vector2(0.5f, 1f);
        dividerRect.pivot = new Vector2(0.5f, 1f);
        dividerRect.anchoredPosition = new Vector2(0f, -132f);
        dividerRect.sizeDelta = new Vector2(680f, 3f);
        divider.GetComponent<Image>().color = AccentColor;

        var content = MakeText("ContentPlaceholder", window.transform, description, 28f, FontStyles.Normal, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 250f));
        content.alignment = TextAlignmentOptions.Center;
        content.enableWordWrapping = true;
        content.raycastTarget = false;

        overlay.SetActive(false);
        return overlay;
    }

    private static TMP_Text MakeText(string name, Transform parent, string value, float size, FontStyles style, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 dimensions)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        var text = go.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }
}
#endif
