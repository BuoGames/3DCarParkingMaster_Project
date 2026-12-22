using TMPro;
using UnityEngine;

namespace AracPark
{
    public sealed class DailyChallengeHUD : MonoBehaviour
    {
        private const string TaskTextObjectName = "TaskText";
        private TMP_Text _label;

        public static void Ensure(Transform canvasRoot)
        {
            if (canvasRoot == null) return;
            var existing = canvasRoot.GetComponentInChildren<DailyChallengeHUD>(true);
            if (existing != null) return;

            // Metin objesini sahnede kullanıcı oluşturup yerleştirir. Kod yeni
            // bir TMP üretip konumunu zorla belirlemez.
            var labelObject = FindTaskText(canvasRoot);
            if (labelObject == null) return;
            var hud = labelObject.GetComponent<DailyChallengeHUD>();
            if (hud == null) hud = labelObject.gameObject.AddComponent<DailyChallengeHUD>();
            hud._label = labelObject;
        }

        private static TMP_Text FindTaskText(Transform canvasRoot)
        {
            foreach (var text in canvasRoot.GetComponentsInChildren<TMP_Text>(true))
                if (text != null && text.gameObject.name == TaskTextObjectName)
                    return text;
            return null;
        }

        private void Update()
        {
            if (_label == null) _label = GetComponent<TMP_Text>();
            if (_label == null) return;
            var data = GameSession.Instance != null ? GameSession.Instance.CurrentLevelData : null;
            string task = data != null && data.showParkingTask ? DailyChallengeService.ParkingTaskLabel(data.parkingTask) : string.Empty;
            string challenge = DailyChallengeService.Status(data);
            _label.enabled = !string.IsNullOrEmpty(task) || !string.IsNullOrEmpty(challenge);
            _label.text = task;
            if (!string.IsNullOrEmpty(challenge))
                _label.text += (string.IsNullOrEmpty(task) ? string.Empty : "\n") + challenge + "   •   Medals: " + MedalBank.Medals;
        }
    }
}
