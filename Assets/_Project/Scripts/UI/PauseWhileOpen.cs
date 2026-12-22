using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Takılı olduğu panel açıkken oyunu duraklatır. Birden fazla panel üst üste
    /// açıksa oyun ancak sonuncusu kapanınca devam eder. GameHud runtime'da ekler.
    /// </summary>
    public sealed class PauseWhileOpen : MonoBehaviour
    {
        private static int _openCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _openCount = 0;

        public static void Attach(GameObject panel)
        {
            if (panel != null && panel.GetComponent<PauseWhileOpen>() == null)
                panel.AddComponent<PauseWhileOpen>();
        }

        private void OnEnable()
        {
            _openCount++;
            Time.timeScale = 0f;
        }

        private void OnDisable()
        {
            _openCount = Mathf.Max(0, _openCount - 1);
            if (_openCount > 0) return;
            // Win/Fail ekranının dondurmasını bozma.
            var gm = GameManager.Instance;
            if (gm == null || gm.State == GameState.Playing) Time.timeScale = 1f;
        }
    }
}
