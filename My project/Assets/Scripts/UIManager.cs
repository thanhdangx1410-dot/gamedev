using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Panels")]
    public GameObject startPanel;
    public GameObject gameplayHudPanel;
    public GameObject gameOverPanel;
    public GameObject shopPanel;

    [Header("Texts")]
    public TextMeshProUGUI inGameScoreText;
    public TextMeshProUGUI gameOverScoreText;
    public TextMeshProUGUI shopCoinsText;
    public TextMeshProUGUI hudStatsText;

    private bool openedFromGameOver = false;
    private bool openedFromGameplay = false;
    private static bool autoPlayOnLoad = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
    }

    void Start()
    {
        FindPanels();
        BuildGameplayHUD();
        RegisterButtons();

        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.OnStatsChanged += RefreshGameplayHUD;
        }

        if (autoPlayOnLoad)
        {
            autoPlayOnLoad = false;
            PlayGame();
        }
        else
        {
            ShowStartMenu();
        }
    }

    void OnDestroy()
    {
        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.OnStatsChanged -= RefreshGameplayHUD;
        }
    }

    void FindPanels()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas != null)
        {
            Transform[] allChildren = canvas.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in allChildren)
            {
                string tName = t.name.ToLower();

                if (tName == "startpanel") startPanel = t.gameObject;
                else if (tName == "gameoverpanel") gameOverPanel = t.gameObject;
                else if (tName == "shoppanel") shopPanel = t.gameObject;
                else if (tName == "scoretext") inGameScoreText = t.GetComponent<TextMeshProUGUI>();
                else if (tName == "finalscoretext") gameOverScoreText = t.GetComponent<TextMeshProUGUI>();
                else if (tName.Contains("cointext")) shopCoinsText = t.GetComponent<TextMeshProUGUI>();
                else
                {
                    TextMeshProUGUI strayTmp = t.GetComponent<TextMeshProUGUI>();
                    if (strayTmp != null && strayTmp.text.Trim() == "New Text")
                    {
                        t.gameObject.SetActive(false);
                    }
                }
            }
        }

        ArrangePanelLayouts();
    }

    void BuildGameplayHUD()
    {
        if (gameplayHudPanel != null) return;

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        gameplayHudPanel = new GameObject("GameplayHUD");
        gameplayHudPanel.transform.SetParent(canvas.transform, false);

        RectTransform hudRect = gameplayHudPanel.AddComponent<RectTransform>();
        hudRect.anchorMin = new Vector2(0f, 1f);
        hudRect.anchorMax = new Vector2(0f, 1f);
        hudRect.pivot = new Vector2(0f, 1f);
        hudRect.anchoredPosition = new Vector2(20f, -20f);
        hudRect.sizeDelta = new Vector2(360f, 120f);

        GameObject statsObj = new GameObject("HudStatsText");
        statsObj.transform.SetParent(gameplayHudPanel.transform, false);
        RectTransform txtRect = statsObj.AddComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;

        hudStatsText = statsObj.AddComponent<TextMeshProUGUI>();
        hudStatsText.fontSize = 20f;
        hudStatsText.fontStyle = FontStyles.Bold;
        hudStatsText.color = Color.white;
        hudStatsText.alignment = TextAlignmentOptions.TopLeft;
        hudStatsText.raycastTarget = false;

        GameObject hudShopBtnObj = new GameObject("InGameShopButton");
        hudShopBtnObj.transform.SetParent(gameplayHudPanel.transform, false);
        RectTransform shopBtnRect = hudShopBtnObj.AddComponent<RectTransform>();
        shopBtnRect.anchorMin = new Vector2(1f, 1f);
        shopBtnRect.anchorMax = new Vector2(1f, 1f);
        shopBtnRect.pivot = new Vector2(1f, 1f);
        shopBtnRect.sizeDelta = new Vector2(120f, 44f);

        hudRect.anchorMin = Vector2.zero;
        hudRect.anchorMax = Vector2.one;
        hudRect.pivot = new Vector2(0.5f, 0.5f);
        hudRect.offsetMin = Vector2.zero;
        hudRect.offsetMax = Vector2.zero;

        txtRect.anchorMin = new Vector2(0f, 1f);
        txtRect.anchorMax = new Vector2(0f, 1f);
        txtRect.pivot = new Vector2(0f, 1f);
        txtRect.anchoredPosition = new Vector2(20f, -20f);
        txtRect.sizeDelta = new Vector2(360f, 120f);

        shopBtnRect.anchoredPosition = new Vector2(-20f, -20f);

        Image btnImg = hudShopBtnObj.AddComponent<Image>();
        btnImg.color = new Color(0.92f, 0.62f, 0.12f, 0.95f);

        Button shopBtn = hudShopBtnObj.AddComponent<Button>();
        shopBtn.targetGraphic = btnImg;
        shopBtn.onClick.AddListener(OpenShop);

        GameObject btnTxtObj = new GameObject("Text");
        btnTxtObj.transform.SetParent(hudShopBtnObj.transform, false);
        RectTransform btnTxtRect = btnTxtObj.AddComponent<RectTransform>();
        btnTxtRect.anchorMin = Vector2.zero;
        btnTxtRect.anchorMax = Vector2.one;
        btnTxtRect.offsetMin = Vector2.zero;
        btnTxtRect.offsetMax = Vector2.zero;

        TextMeshProUGUI btnTxt = btnTxtObj.AddComponent<TextMeshProUGUI>();
        btnTxt.text = "SHOP";
        btnTxt.fontSize = 20f;
        btnTxt.fontStyle = FontStyles.Bold;
        btnTxt.color = Color.white;
        btnTxt.alignment = TextAlignmentOptions.Center;
        btnTxt.raycastTarget = false;

        RefreshGameplayHUD();
    }

    public void RefreshGameplayHUD()
    {
        if (hudStatsText == null) return;

        int scoreVal = GameManager.Instance != null ? GameManager.Instance.score : 0;
        int coinsVal = SkinManager.Instance != null ? SkinManager.Instance.GetTotalCoins() : 0;

        if (PlayerStats.Instance != null)
        {
            hudStatsText.text =
                "Score: " + scoreVal + "  |  Coins: " + coinsVal +
                "\nHP: " + PlayerStats.Instance.currentHP + "/" + PlayerStats.Instance.maxHP +
                "  |  Lives: " + PlayerStats.Instance.lives +
                "\n" + PlayerStats.Instance.GetShieldStatusText();
        }
        else
        {
            hudStatsText.text = "Score: " + scoreVal + "  |  Coins: " + coinsVal;
        }
    }

    void StretchFullScreen(GameObject panel)
    {
        if (panel == null) return;
        RectTransform rt = panel.GetComponent<RectTransform>();
        if (rt == null) return;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    void ArrangePanelLayouts()
    {
        if (startPanel != null)
        {
            StretchFullScreen(startPanel);
            Image startBg = startPanel.GetComponent<Image>();
            if (startBg != null)
            {
                startBg.color = new Color(0.05f, 0.08f, 0.14f, 0.42f);
            }

            Button[] startButtons = startPanel.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < startButtons.Length; i++)
            {
                Button btn = startButtons[i];
                if (btn.transform.parent != startPanel.transform)
                {
                    btn.transform.SetParent(startPanel.transform, false);
                }

                string bName = btn.gameObject.name.ToLower();
                RectTransform rt = btn.GetComponent<RectTransform>();
                if (bName == "playbutton")
                {
                    btn.gameObject.SetActive(false);
                }
                else if (bName.Contains("play"))
                {
                    if (rt != null) rt.anchoredPosition = new Vector2(0f, 35f);
                    TextMeshProUGUI btnTxt = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (btnTxt != null) btnTxt.text = "PLAY";
                }
                else if (bName.Contains("shop") || bName.Contains("shp"))
                {
                    if (rt != null) rt.anchoredPosition = new Vector2(0f, -55f);
                    TextMeshProUGUI btnTxt = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (btnTxt != null) btnTxt.text = "SHOP";
                }
            }
        }

        if (gameOverPanel != null)
        {
            StretchFullScreen(gameOverPanel);
            TextMeshProUGUI[] overTexts = gameOverPanel.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < overTexts.Length; i++)
            {
                overTexts[i].raycastTarget = false;
            }

            if (gameOverScoreText != null)
            {
                RectTransform scoreRt = gameOverScoreText.GetComponent<RectTransform>();
                if (scoreRt != null)
                {
                    scoreRt.anchoredPosition = new Vector2(0f, 95f);
                }
            }

            Button[] overButtons = gameOverPanel.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < overButtons.Length; i++)
            {
                Button btn = overButtons[i];
                if (btn.transform.parent != gameOverPanel.transform)
                {
                    btn.transform.SetParent(gameOverPanel.transform, false);
                }

                RectTransform rt = btn.GetComponent<RectTransform>();
                if (rt == null) continue;
                string bName = btn.gameObject.name.ToLower();
                if (bName.Contains("restart"))
                {
                    rt.anchoredPosition = new Vector2(0f, 5f);
                }
                else if (bName.Contains("shop") || bName.Contains("shp"))
                {
                    rt.anchoredPosition = new Vector2(0f, -85f);
                }
            }
        }

        if (shopPanel != null)
        {
            StretchFullScreen(shopPanel);
        }
    }

    void RegisterButtons()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        Button[] buttons = canvas.GetComponentsInChildren<Button>(true);

        foreach (Button btn in buttons)
        {
            string bName = btn.gameObject.name.ToLower();

            if (bName.Contains("play"))
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(PlayGame);
            }
            else if (bName.Contains("restart"))
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(RestartGame);
            }
            else if ((bName.Contains("shop") || bName.Contains("shp")) && !bName.Contains("panel"))
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(OpenShop);
            }
            else if (bName.Contains("back"))
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(CloseShop);
            }
            else if (bName == "red")
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnClickSkinButton(0));
            }
            else if (bName == "blue")
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnClickSkinButton(1));
            }
            else if (bName == "orange")
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnClickSkinButton(2));
            }
            else if (bName == "green")
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnClickSkinButton(3));
            }
        }
    }

    public void ShowStartMenu()
    {
        Time.timeScale = 0f;

        if (startPanel != null) startPanel.SetActive(true);
        if (gameplayHudPanel != null) gameplayHudPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (shopPanel != null) shopPanel.SetActive(false);
        if (inGameScoreText != null) inGameScoreText.gameObject.SetActive(false);
        if (ExperienceUI.Instance != null) ExperienceUI.Instance.SetHudVisible(false);

        if (SkinManager.Instance != null)
        {
            SkinManager.Instance.ApplySkinToPlayer();
        }
    }

    public void PlayGame()
    {
        Time.timeScale = 1f;

        if (startPanel != null) startPanel.SetActive(false);
        if (gameplayHudPanel != null) gameplayHudPanel.SetActive(true);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (shopPanel != null) shopPanel.SetActive(false);
        if (inGameScoreText != null) inGameScoreText.gameObject.SetActive(false);
        if (ExperienceUI.Instance != null) ExperienceUI.Instance.SetHudVisible(true);

        RefreshGameplayHUD();

        if (SkinManager.Instance != null)
        {
            SkinManager.Instance.ApplySkinToPlayer();
        }
    }

    public void ShowGameOver(int finalScore)
    {
        if (startPanel != null) startPanel.SetActive(false);
        if (gameplayHudPanel != null) gameplayHudPanel.SetActive(false);
        if (shopPanel != null) shopPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        if (inGameScoreText != null) inGameScoreText.gameObject.SetActive(false);
        if (ExperienceUI.Instance != null) ExperienceUI.Instance.SetHudVisible(false);

        if (gameOverScoreText != null)
        {
            gameOverScoreText.text = "Final Score: " + finalScore;
        }

        if (SkinManager.Instance != null)
        {
            SkinManager.Instance.AddTotalCoins(finalScore);
        }
    }

    public void OpenShop()
    {
        if (gameOverPanel != null && gameOverPanel.activeSelf)
        {
            openedFromGameOver = true;
            openedFromGameplay = false;
        }
        else if (gameplayHudPanel != null && gameplayHudPanel.activeSelf)
        {
            openedFromGameOver = false;
            openedFromGameplay = true;
            Time.timeScale = 0f;
        }
        else
        {
            openedFromGameOver = false;
            openedFromGameplay = false;
        }

        if (startPanel != null) startPanel.SetActive(false);
        if (gameplayHudPanel != null) gameplayHudPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (shopPanel != null) shopPanel.SetActive(true);
        if (inGameScoreText != null) inGameScoreText.gameObject.SetActive(false);
        if (ExperienceUI.Instance != null) ExperienceUI.Instance.SetHudVisible(false);

        UpdateShopUI();
    }

    public void CloseShop()
    {
        if (shopPanel != null) shopPanel.SetActive(false);

        if (openedFromGameplay)
        {
            openedFromGameplay = false;
            PlayGame();
        }
        else if (openedFromGameOver)
        {
            openedFromGameOver = false;
            RestartGame();
        }
        else
        {
            ShowStartMenu();
        }
    }

    public void RestartGame()
    {
        autoPlayOnLoad = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void UpdateShopUI()
    {
        if (SkinManager.Instance == null) return;

        if (shopCoinsText != null)
        {
            shopCoinsText.text = "Coins: " + SkinManager.Instance.GetTotalCoins();
        }

        int selectedSkin = SkinManager.Instance.GetSelectedSkin();
        string[] skinNames = new string[] { "red", "blue", "orange", "green" };
        string[] skillLabels = new string[] { "RED (Heal)", "BLUE (10x)", "ORANGE (+5)", "GREEN (+1)" };

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        Button[] buttons = canvas.GetComponentsInChildren<Button>(true);

        foreach (Button btn in buttons)
        {
            string bName = btn.gameObject.name.ToLower();

            for (int i = 0; i < skinNames.Length; i++)
            {
                if (bName == skinNames[i])
                {
                    TextMeshProUGUI txt = btn.GetComponentInChildren<TextMeshProUGUI>();
                    if (txt != null)
                    {
                        if (selectedSkin == i)
                        {
                            txt.text = skillLabels[i] + "\nDANG DUNG";
                            txt.color = Color.green;
                        }
                        else if (SkinManager.Instance.IsSkinUnlocked(i))
                        {
                            txt.text = skillLabels[i] + "\nCHON";
                            txt.color = Color.white;
                        }
                        else
                        {
                            int price = SkinManager.Instance.skinPrices[i];
                            bool canBuy = SkinManager.Instance.CanAfford(i);
                            txt.text = skillLabels[i] + "\nMUA (" + price + ")";
                            txt.color = canBuy ? Color.yellow : Color.red;
                        }
                    }
                }
            }
        }
    }

    public void OnClickSkinButton(int skinIndex)
    {
        if (SkinManager.Instance == null) return;

        if (SkinManager.Instance.IsSkinUnlocked(skinIndex))
        {
            SkinManager.Instance.SelectSkin(skinIndex);
        }
        else
        {
            if (SkinManager.Instance.CanAfford(skinIndex))
            {
                SkinManager.Instance.BuySkin(skinIndex);
            }
        }

        UpdateShopUI();
        RefreshGameplayHUD();
    }
}
