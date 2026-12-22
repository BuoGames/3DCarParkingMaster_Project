using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AracPark
{
    /// <summary>Builds a Scroll View list from one Inspector-assigned Mission_1 template.</summary>
    public sealed class MissionsPanelController : MonoBehaviour
    {
        [Serializable]
        public sealed class MissionDefinition
        {
            [TextArea] public string title;
            public MissionObjective objective;
            [Min(1)] public int target = 1;
            [Min(0)] public int goldReward = 100;
            [Min(0)] public int medalReward = 1;
        }

        [Header("Scroll View and Mission_1 template")]
        [Tooltip("Scroll View > Viewport > Content. New rows are added under this Transform.")]
        [SerializeField] private RectTransform scrollContent;
        [Tooltip("The single authored Mission_1 card. Its children are reused for every generated mission row.")]
        [SerializeField] private GameObject missionTemplate;
        [Tooltip("Drag Mission_1's main Text (TMP) here.")]
        [SerializeField] private TMP_Text templateDescriptionText;
        [Tooltip("Drag Mission_1/Btn_Continue here.")]
        [SerializeField] private Button templateContinueButton;
        [Tooltip("Drag the TMP label under Btn_Continue here.")]
        [SerializeField] private TMP_Text templateButtonText;
        [Min(0f)] [SerializeField] private float rowSpacing = 12f;

        [Header("Daily mission list — edit titles, objectives, goals and rewards here")]
        [SerializeField] private MissionDefinition[] missions = CreateDefaultMissions();

        private readonly List<RowInstance> _rows = new List<RowInstance>();
        private bool _built;
        private string _descriptionPath;
        private string _buttonPath;
        private string _buttonTextPath;

        private sealed class RowInstance
        {
            public TMP_Text description;
            public Button button;
            public TMP_Text buttonText;
        }

        private static MissionDefinition[] CreateDefaultMissions() => new[]
        {
            new MissionDefinition { title = "Complete 1 level", objective = MissionObjective.CompletedLevels, target = 1, goldReward = 150, medalReward = 1 },
            new MissionDefinition { title = "Finish a level without collisions", objective = MissionObjective.CollisionFreeWins, target = 1, goldReward = 100, medalReward = 2 },
            new MissionDefinition { title = "Earn 3 stars in a level", objective = MissionObjective.ThreeStarWins, target = 1, goldReward = 250, medalReward = 3 },
            new MissionDefinition { title = "Complete 3 levels", objective = MissionObjective.CompletedLevels, target = 3, goldReward = 300, medalReward = 2 },
            new MissionDefinition { title = "Finish 2 levels without collisions", objective = MissionObjective.CollisionFreeWins, target = 2, goldReward = 250, medalReward = 3 },
            new MissionDefinition { title = "Earn 3 stars twice", objective = MissionObjective.ThreeStarWins, target = 2, goldReward = 400, medalReward = 4 },
            new MissionDefinition { title = "Complete 5 levels", objective = MissionObjective.CompletedLevels, target = 5, goldReward = 600, medalReward = 5 }
        };

        private void OnEnable()
        {
            if (!_built) BuildRows();
            RefreshRows();
        }

        private void OnDestroy()
        {
            foreach (var row in _rows)
                if (row.button != null) row.button.onClick.RemoveAllListeners();
        }

        private void BuildRows()
        {
            if (missions == null || missions.Length == 0) missions = CreateDefaultMissions();
            if (!ResolveTemplateReferences())
            {
                Debug.LogError("Missions: assign Scroll Content, Mission_1, its Text TMP and Btn_Continue references in the Inspector.", this);
                return;
            }

            _descriptionPath = RelativePath(missionTemplate.transform, templateDescriptionText.transform);
            _buttonPath = RelativePath(missionTemplate.transform, templateContinueButton.transform);
            _buttonTextPath = RelativePath(missionTemplate.transform, templateButtonText.transform);

            // Remove older manually saved rows; Mission_1 is the only authored card template.
            var oldCards = new List<GameObject>();
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
                if (child != missionTemplate.transform && child.name.StartsWith("Mission_") && child.name != "Mission_1")
                    oldCards.Add(child.gameObject);
            foreach (var oldCard in oldCards)
            {
                oldCard.SetActive(false);
                Destroy(oldCard);
            }

            // Duplicate every card while the template's child names still match the saved paths.
            // Child names are changed only after all copies have been created.
            var cards = new List<GameObject>(missions.Length);
            for (int i = 0; i < missions.Length; i++)
            {
                GameObject card = i == 0 ? missionTemplate : Instantiate(missionTemplate, scrollContent, false);
                if (card.transform.parent != scrollContent) card.transform.SetParent(scrollContent, false);
                card.name = "Mission_" + (i + 1);
                cards.Add(card);
            }

            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                var description = i == 0 ? templateDescriptionText : FindRelative<TMP_Text>(card.transform, _descriptionPath);
                var button = i == 0 ? templateContinueButton : FindRelative<Button>(card.transform, _buttonPath);
                var buttonText = i == 0 ? templateButtonText : FindRelative<TMP_Text>(card.transform, _buttonTextPath);
                if (description == null) description = FindTMPOutsideButton(card.transform);
                if (button == null) button = card.GetComponentInChildren<Button>(true);
                if (buttonText == null && button != null) buttonText = button.GetComponentInChildren<TMP_Text>(true);
                if (description == null || button == null || buttonText == null)
                {
                    Debug.LogError("Missions: could not find cloned TMP/Button references for " + card.name + ".", card);
                    continue;
                }

                RenameChildren(card.transform, i + 1);
                int index = i;
                button.onClick.AddListener(() => OnMissionButton(index));
                _rows.Add(new RowInstance { description = description, button = button, buttonText = buttonText });
            }

            UpdateScrollContentSize();
            _built = _rows.Count == missions.Length;
        }

        private bool ResolveTemplateReferences()
        {
            if (missionTemplate == null)
            {
                var found = FindNamed(transform, "Mission_1");
                if (found != null) missionTemplate = found.gameObject;
            }
            if (missionTemplate == null) return false;

            if (scrollContent == null)
            {
                var content = FindNamed(transform, "Content");
                if (content != null) scrollContent = content as RectTransform;
            }
            if (scrollContent == null) scrollContent = missionTemplate.transform.parent as RectTransform;

            if (templateDescriptionText == null)
                templateDescriptionText = FindTMPOutsideButton(missionTemplate.transform);
            if (templateContinueButton == null)
                templateContinueButton = missionTemplate.GetComponentInChildren<Button>(true);
            if (templateButtonText == null && templateContinueButton != null)
                templateButtonText = templateContinueButton.GetComponentInChildren<TMP_Text>(true);

            return scrollContent != null && templateDescriptionText != null && templateContinueButton != null && templateButtonText != null;
        }

        private void RefreshRows()
        {
            for (int i = 0; i < _rows.Count && i < missions.Length; i++)
            {
                var mission = missions[i];
                var row = _rows[i];
                if (mission == null) continue;
                int target = Mathf.Max(1, mission.target);
                int progress = MissionProgressService.Progress(mission.objective, target);
                bool complete = progress >= target;
                bool claimed = MissionProgressService.IsClaimed(i);
                row.description.text = mission.title + "\n<size=80%>" + progress + "/" + target +
                    "  •  +" + mission.goldReward + " Gold  •  +" + mission.medalReward + " Medals</size>";
                row.buttonText.text = claimed ? "CLAIMED" : complete ? "CLAIM" : "CONTINUE";
                row.button.interactable = !claimed;
            }
        }

        private void OnMissionButton(int index)
        {
            if (missions == null || index < 0 || index >= missions.Length || missions[index] == null) return;
            var mission = missions[index];
            int target = Mathf.Max(1, mission.target);
            bool complete = MissionProgressService.Progress(mission.objective, target) >= target;
            if (complete)
            {
                MissionProgressService.Claim(index, mission.goldReward, mission.medalReward, true);
                var menu = FindObjectOfType<MainMenuController>();
                if (menu != null) menu.Refresh();
                RefreshRows();
            }
            else if (Application.CanStreamedLevelBeLoaded("Game")) SceneManager.LoadScene("Game");
            else Debug.LogWarning("Missions: Game scene is not in Build Settings.");
        }

        private void UpdateScrollContentSize()
        {
            if (scrollContent == null || scrollContent.GetComponent<VerticalLayoutGroup>() != null) return;
            var templateRect = missionTemplate.transform as RectTransform;
            if (templateRect == null) return;
            float rowHeight = templateRect.rect.height + rowSpacing;
            for (int i = 1; i < _rows.Count; i++)
            {
                var card = _rows[i].button.transform;
                while (card.parent != scrollContent) card = card.parent;
                var cardRect = card as RectTransform;
                if (cardRect != null) cardRect.anchoredPosition = templateRect.anchoredPosition + Vector2.down * (rowHeight * i);
            }
            var size = scrollContent.sizeDelta;
            size.y = Mathf.Max(size.y, templateRect.rect.height + rowHeight * Mathf.Max(0, _rows.Count - 1));
            scrollContent.sizeDelta = size;
        }

        private static TMP_Text FindTMPOutsideButton(Transform root)
        {
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                var button = text.GetComponentInParent<Button>();
                if (button == null) return text;
            }
            return null;
        }

        private static Transform FindNamed(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                var found = FindNamed(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private static string RelativePath(Transform root, Transform target)
        {
            if (target == root) return string.Empty;
            var names = new Stack<string>();
            for (var current = target; current != null && current != root; current = current.parent)
                names.Push(current.name);
            return string.Join("/", names);
        }

        private static T FindRelative<T>(Transform root, string path) where T : Component
        {
            var target = string.IsNullOrEmpty(path) ? root : root.Find(path);
            return target != null ? target.GetComponent<T>() : null;
        }

        private static void RenameChildren(Transform root, int rowNumber)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                var child = root.GetChild(i);
                string baseName = child.name;
                int suffix = baseName.LastIndexOf('_');
                if (suffix > 0 && int.TryParse(baseName.Substring(suffix + 1), out _))
                    baseName = baseName.Substring(0, suffix);
                child.name = baseName + "_" + rowNumber;
                RenameChildren(child, rowNumber);
            }
        }
    }
}
