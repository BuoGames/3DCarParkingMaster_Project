using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AracPark
{
    public enum GameState { Playing, Won, Failed }
    public enum FailReason { Unknown, Crash, TimeUp, OutOfFuel }

    /// <summary>Bölüm akışını yönetir: Win/Fail durumu, paneller, Gold ödülü, tekrar/next.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Tooltip("Kazanınca açılacak panel.")]
        [SerializeField] private GameObject winPanel;
        [Tooltip("Kaybedince açılacak panel.")]
        [SerializeField] private GameObject failPanel;
        [Tooltip("Bölümü tamamlayınca kazanılan Gold.")]
        [SerializeField] private int goldReward = 50;
        [Tooltip("Bölümü tamamlayınca kazanılan Gem.")]
        [SerializeField] private int gemReward = 10;
        [Tooltip("Kazanınca/kaybedince zamanı durdur (Time.timeScale = 0).")]
        [SerializeField] private bool pauseOnEnd = true;
        [Tooltip("Çarpınca Fail panelinin kaç saniye SONRA açılacağı (savrulmayı görebilmek için).")]
        [SerializeField] private float failPanelDelay = 1.5f;

        public GameState State { get; private set; } = GameState.Playing;
        public float PlayTime => _playTime;   // park için geçen süre (saniye)
        private float _playTime;
        public FailReason LastFailReason { get; private set; }
        public bool ReviveUsed { get; private set; }
        public bool RewardPassUsed { get; private set; }
        private bool _nextLevelPending;
        public int GoldReward => goldReward;
        public int GemReward => gemReward;
        public int CollisionCount { get; private set; }
        public int StarsEarned { get; private set; } = 1;
        public int MedalsEarned { get; private set; }
        public event Action OnWin;
        public event Action OnFail;

        public void Setup(GameObject win, GameObject fail) { winPanel = win; failPanel = fail; }

        private void Awake() { Instance = this; }

        private void Start()
        {
            if (winPanel) winPanel.SetActive(false);
            if (failPanel) failPanel.SetActive(false);
            State = GameState.Playing;
            Time.timeScale = 1f;
            _playTime = 0f;
            ReviveUsed = false;
            RewardPassUsed = false;
            _nextLevelPending = false;
        }

        private void Update()
        {
            if (State == GameState.Playing) _playTime += Time.deltaTime;
        }

        public void Win()
        {
            if (State != GameState.Playing) return;
            if (GameAudio.Instance != null) GameAudio.Instance.PlayWin();
            var level = GameSession.Instance != null ? GameSession.Instance.CurrentLevelData : null;
            StarsEarned = CalculateStars(level, _playTime, CollisionCount);
            int levelNumber = level != null ? level.levelNumber : Mathf.Max(1, PlayerPrefs.GetInt("level", 1));
            string starsKey = "stars_level_" + levelNumber;
            int previousBest = PlayerPrefs.GetInt(starsKey, 0);
            MedalsEarned = Mathf.Max(0, StarsEarned - previousBest);
            MedalBank.Add(MedalsEarned);
            if (StarsEarned > previousBest) PlayerPrefs.SetInt(starsKey, StarsEarned);
            if (GameSession.Instance != null) GameSession.Instance.OnPlayerWon();
            MedalsEarned += DailyChallengeService.RegisterWin(level, _playTime, CollisionCount);
            State = GameState.Won;
            GameAnalytics.LevelComplete(levelNumber, _playTime, StarsEarned, CollisionCount);
            AppReview.Prepare(levelNumber);
            GoldBank.Add(goldReward);
            GemBank.Add(gemReward);
            if (GameHud.Instance != null) GameHud.Instance.RefreshCurrencies();
            MissionProgressService.RegisterWin(StarsEarned, CollisionCount);
            // İlerleme: bölümü geçince kayıtlı "level" bir sonrakine yükselir
            int cur = GameSession.Instance != null ? GameSession.Instance.CurrentLevelNumber : PlayerPrefs.GetInt("level", 1);
            PlayerPrefs.SetInt("level", Mathf.Max(PlayerPrefs.GetInt("level", 1), cur + 1));
            PlayerPrefs.Save();
            if (winPanel) winPanel.SetActive(true);
            if (pauseOnEnd) Time.timeScale = 0f;
            OnWin?.Invoke();
        }

        public void RegisterCollision()
        {
            if (State == GameState.Playing) CollisionCount++;
        }

        private static int CalculateStars(LevelData level, float time, int collisions)
        {
            bool hasTargets = level != null && level.threeStarMaxTime > 0f;
            float threeTime = hasTargets ? level.threeStarMaxTime : 25f;
            float twoTime = hasTargets && level.twoStarMaxTime > 0f ? Mathf.Max(threeTime, level.twoStarMaxTime) : 50f;
            int threeHits = hasTargets ? Mathf.Max(0, level.threeStarMaxCollisions) : 0;
            int twoHits = hasTargets ? Mathf.Max(threeHits, level.twoStarMaxCollisions) : 2;
            if (time <= threeTime && collisions <= threeHits) return 3;
            if (time <= twoTime && collisions <= twoHits) return 2;
            return 1;
        }

        public void Fail() => Fail(FailReason.Unknown);

        public void Fail(FailReason reason)
        {
            if (State != GameState.Playing) return;
            LastFailReason = reason;
            State = GameState.Failed;
            GameAnalytics.LevelFail(GameSession.Instance != null ? GameSession.Instance.CurrentLevelNumber : 0, _playTime, reason.ToString());
            if (GameSession.Instance != null) GameSession.Instance.OnPlayerFailed();
            OnFail?.Invoke();

            // Panel ve dondurmayı geciktir: bu süre boyunca oyun akmaya devam eder,
            // böylece çarptığımız araç savrulur, biz de izleriz. Sonra panel açılır.
            if (reason != FailReason.OutOfFuel && failPanelDelay > 0f && isActiveAndEnabled) StartCoroutine(ShowFailAfter(failPanelDelay));
            else ShowFailNow();
        }

        private IEnumerator ShowFailAfter(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (State == GameState.Failed) ShowFailNow();   // bu arada Revive/Restart olduysa açma
        }

        private void ShowFailNow()
        {
            if (failPanel) failPanel.SetActive(true);
            if (GameAudio.Instance != null) GameAudio.Instance.PlayFail();
            if (pauseOnEnd) Time.timeScale = 0f;
        }

        /// <summary>Watch Ad ile devam: Fail'den oyuna döner, süre limiti varsa ekstra süre ekler.</summary>
        public void Revive(float extraSeconds)
        {
            if (State != GameState.Failed) return;
            ReviveUsed = true;
            State = GameState.Playing;
            Time.timeScale = 1f;
            if (failPanel) failPanel.SetActive(false);
            if (GameHud.Instance != null) GameHud.Instance.AddTime(extraSeconds);
            var ct = CameraTarget.Active;
            if (ct != null) { var oc = ct.GetComponent<ObstacleCollision>(); if (oc != null) oc.GraceFor(1.5f); }
        }

        /// <summary>Completes a failed level after a fully watched rewarded ad.</summary>
        public void PassFailedLevelWithReward()
        {
            if (State != GameState.Failed || RewardPassUsed) return;
            RewardPassUsed = true;
            State = GameState.Playing;
            Time.timeScale = 1f;
            if (failPanel) failPanel.SetActive(false);
            Win();
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            if (GameSession.Instance != null) { GameSession.Instance.Rebuild(); return; }
            var sc = SceneManager.GetActiveScene();
            if (sc.buildIndex >= 0) SceneManager.LoadScene(sc.buildIndex);
            else SceneManager.LoadScene(sc.name);
        }

        /// <summary>Oyunu yeniden başlatmadan durumu sıfırlar (Tekrar / yeni oturum için).</summary>
        public void ResetState()
        {
            State = GameState.Playing;
            Time.timeScale = 1f;
            _playTime = 0f;
            ReviveUsed = false;
            RewardPassUsed = false;
            _nextLevelPending = false;
            CollisionCount = 0;
            StarsEarned = 1;
            MedalsEarned = 0;
            if (winPanel) winPanel.SetActive(false);
            if (failPanel) failPanel.SetActive(false);
            if (GameHud.Instance != null) GameHud.Instance.ResetForNewRun();
        }

        public void NextLevel()
        {
            if (_nextLevelPending) return;
            int completedLevel = GameSession.Instance != null ? GameSession.Instance.CurrentLevelNumber : Mathf.Max(1, PlayerPrefs.GetInt("level", 1) - 1);
            // First three levels are ad-free; show after levels 5, 7, 9, ...
            if (completedLevel >= 5 && completedLevel % 2 == 1 && AdMobMediationManager.Instance != null)
            {
                _nextLevelPending = true;
                AdMobMediationManager.Instance.ShowInterstitial(ContinueToNextLevel);
                return;
            }
            _nextLevelPending = true;
            StartCoroutine(ReviewThenContinue());
        }

        private IEnumerator ReviewThenContinue()
        {
            yield return AppReview.ShowIfReady();
            ContinueToNextLevel();
        }

        private void ContinueToNextLevel()
        {
            _nextLevelPending = false;
            Time.timeScale = 1f;
            if (GameSession.Instance != null && GameSession.Instance.LoadNext()) return;
            // Sonraki level yoksa menüye dön, yoksa mevcut sahneyi yeniden yükle
            if (Application.CanStreamedLevelBeLoaded("MainMenu")) SceneManager.LoadScene("MainMenu");
            else Restart();
        }
    }
}
