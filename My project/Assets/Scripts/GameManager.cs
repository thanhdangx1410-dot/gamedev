using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI References")]
    public TextMeshProUGUI scoreText;

    [Header("Game State")]
    public int score = 0;
    public bool isGameOver = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        Time.timeScale = 1f;

        if (scoreText == null)
        {
            GameObject textObj = GameObject.Find("ScoreText");
            if (textObj != null)
            {
                scoreText = textObj.GetComponent<TextMeshProUGUI>();
            }
        }

        UpdateScoreUI();
    }

    public void AddScore(int amount)
    {
        if (isGameOver) return;

        score += amount;
        UpdateScoreUI();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.RefreshGameplayHUD();
        }
    }

    void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = "Score: " + score;
        }

        if (UIManager.Instance != null && UIManager.Instance.inGameScoreText != null)
        {
            UIManager.Instance.inGameScoreText.text = "Score: " + score;
        }
    }

    public void GameOver()
    {
        if (isGameOver) return;
        isGameOver = true;

        Debug.Log("💥 GAME OVER! Final Score: " + score);

        if (scoreText != null)
        {
            scoreText.text = "GAME OVER!\nScore: " + score;
            scoreText.color = Color.red;
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowGameOver(score);
        }
        else
        {
            Invoke(nameof(RestartGame), 2f);
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
