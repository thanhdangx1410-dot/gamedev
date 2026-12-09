using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace ShooterGame
{
    public class ShooterGameManager : MonoBehaviour
    {
        public static ShooterGameManager Instance { get; private set; }

        [Header("Panels")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private SettingsPanelUI settingsPanel;

        [Header("Game Over Summary")]
        [SerializeField] private TMP_Text timeSummaryText;
        [SerializeField] private TMP_Text killsSummaryText;
        [SerializeField] private TMP_Text coinsSummaryText;

        [Header("Pause Buttons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseMainMenuButton;

        [Header("Game Over Buttons")]
        [SerializeField] private Button restartButton;
        [SerializeField] private Button gameOverMainMenuButton;
        [SerializeField] private Button gameOverSettingsButton;
        [SerializeField] private Button gameOverQuitButton;

        public bool IsPaused { get; private set; }
        public bool IsGameOver { get; private set; }
        public float SurvivalTimeSeconds { get; private set; }
        public int EnemiesKilled { get; private set; }
        public int CoinsEarned { get; private set; }

        public void UpdateSurvivalTime(float seconds)
        {
            SurvivalTimeSeconds = seconds;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            IsPaused = false;
            IsGameOver = false;

            if (pausePanel != null) pausePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);

            if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
            if (pauseMainMenuButton != null) pauseMainMenuButton.onClick.AddListener(ReturnToMainMenu);

            if (restartButton != null) restartButton.onClick.AddListener(RestartGame);
            if (gameOverMainMenuButton != null) gameOverMainMenuButton.onClick.AddListener(OpenShopFromGameOver);
            if (gameOverSettingsButton != null) gameOverSettingsButton.onClick.AddListener(OpenGameOverSettings);
            if (gameOverQuitButton != null) gameOverQuitButton.onClick.AddListener(QuitGame);

            ThirdPersonShooterCamera.LockCursor(true);
        }

        private void Update()
        {
            if (IsGameOver) return;

            bool escPressed = Keyboard.current != null
                ? Keyboard.current.escapeKey.wasPressedThisFrame
                : Input.GetKeyDown(KeyCode.Escape);

            if (escPressed)
            {
                if (IsPaused) ResumeGame();
                else PauseGame();
            }
        }

        public void RegisterEnemyKilled()
        {
            EnemiesKilled++;
            if (ShooterHUD.Instance != null)
            {
                ShooterHUD.Instance.UpdateKills(EnemiesKilled);
            }
        }

        public void RegisterCoinsEarned(int amount)
        {
            CoinsEarned += amount;
        }

        public void PauseGame()
        {
            if (IsGameOver) return;
            IsPaused = true;
            Time.timeScale = 0f;
            if (pausePanel != null) pausePanel.SetActive(true);
            ThirdPersonShooterCamera.LockCursor(false);
        }

        public void ResumeGame()
        {
            if (IsGameOver) return;
            IsPaused = false;
            Time.timeScale = 1f;
            if (pausePanel != null) pausePanel.SetActive(false);
            ThirdPersonShooterCamera.LockCursor(true);
        }

        public void TriggerGameOver()
        {
            if (IsGameOver) return;
            IsGameOver = true;
            IsPaused = false;
            Time.timeScale = 0f;

            CollectAllRemainingCoins();

            if (pausePanel != null) pausePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(true);

            int total = Mathf.Max(0, Mathf.FloorToInt(SurvivalTimeSeconds));
            int mins = total / 60;
            int secs = total % 60;
            if (timeSummaryText != null) timeSummaryText.text = $"Thoi gian song sot: {mins:00}:{secs:00}";
            if (killsSummaryText != null) killsSummaryText.text = $"Quai da ha: {EnemiesKilled}";
            if (coinsSummaryText != null) coinsSummaryText.text = $"Xu kiem duoc: +{CoinsEarned} Xu";

            ThirdPersonShooterCamera.LockCursor(false);
        }

        private void CollectAllRemainingCoins()
        {
            LootCoin[] remaining = FindObjectsByType<LootCoin>(FindObjectsSortMode.None);
            for (int i = 0; i < remaining.Length; i++)
            {
                if (remaining[i] != null)
                {
                    remaining[i].CollectOnGameOver();
                }
            }
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("GameMap");
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            ThirdPersonShooterCamera.LockCursor(false);
            MainMenuUI.OpenShopDirectly = false;
            SceneManager.LoadScene("MainMenu");
        }

        public void OpenShopFromGameOver()
        {
            Time.timeScale = 1f;
            ThirdPersonShooterCamera.LockCursor(false);
            MainMenuUI.OpenShopDirectly = true;
            SceneManager.LoadScene("MainMenu");
        }

        public void OpenGameOverSettings()
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (settingsPanel != null)
            {
                settingsPanel.Open(() =>
                {
                    if (gameOverPanel != null) gameOverPanel.SetActive(true);
                });
            }
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
