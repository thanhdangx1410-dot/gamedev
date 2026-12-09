using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ExperienceUI : MonoBehaviour
{
    public static ExperienceUI Instance { get; private set; }

    [Header("XP Bar UI")]
    public Slider xpSlider;
    public Image xpFillImage;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI xpValueText;

    [Header("Level Up Panel")]
    public GameObject levelUpPanel;
    public TextMeshProUGUI levelUpTitleText;

    private GameObject hudRoot;
    private PlayerExperience playerExperience;
    private PlayerMovement playerMovement;
    private Spawner spawner;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        playerExperience = Object.FindAnyObjectByType<PlayerExperience>();
        playerMovement = Object.FindAnyObjectByType<PlayerMovement>();
        spawner = Object.FindAnyObjectByType<Spawner>();

        BuildHUDIfNeeded();
        BuildLevelUpPanelIfNeeded();
        SetHudVisible(false);

        if (playerExperience != null)
        {
            playerExperience.OnXPChanged += HandleXPChanged;
            playerExperience.OnLevelUp += HandleLevelUp;
            HandleXPChanged(playerExperience.currentXP, playerExperience.xpToNextLevel);
            UpdateLevelLabel(playerExperience.level);
        }
    }

    void OnDestroy()
    {
        if (playerExperience != null)
        {
            playerExperience.OnXPChanged -= HandleXPChanged;
            playerExperience.OnLevelUp -= HandleLevelUp;
        }
    }

    public void SetHudVisible(bool visible)
    {
        if (hudRoot != null)
        {
            hudRoot.SetActive(visible);
        }
    }

    void HandleXPChanged(int current, int max)
    {
        float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;

        if (xpSlider != null)
        {
            xpSlider.value = ratio;
        }

        if (xpFillImage != null)
        {
            xpFillImage.fillAmount = ratio;
        }

        if (xpValueText != null)
        {
            xpValueText.text = current + " / " + max + " XP";
        }
    }

    void HandleLevelUp(int newLevel)
    {
        UpdateLevelLabel(newLevel);

        if (levelUpPanel != null)
        {
            if (levelUpTitleText != null)
            {
                levelUpTitleText.text = "LEVEL UP! (Level " + newLevel + ")";
            }
            levelUpPanel.SetActive(true);
            Time.timeScale = 0f;
        }
    }

    void UpdateLevelLabel(int level)
    {
        if (levelText != null)
        {
            levelText.text = "Level " + level;
        }
    }

    public void UpgradeMoveSpeed()
    {
        if (playerMovement == null) playerMovement = Object.FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            playerMovement.forwardSpeed *= 1.15f;
            playerMovement.horizontalSpeed *= 1.15f;
        }
        CloseLevelUpPanel();
    }

    public void UpgradePickupRange()
    {
        if (playerExperience == null) playerExperience = Object.FindAnyObjectByType<PlayerExperience>();
        if (playerExperience != null)
        {
            playerExperience.pickupRange += 1.5f;
        }
        CloseLevelUpPanel();
    }

    public void UpgradeSpawnRate()
    {
        if (spawner == null) spawner = Object.FindAnyObjectByType<Spawner>();
        if (spawner != null)
        {
            spawner.itemSpacing = Mathf.Max(4f, spawner.itemSpacing * 0.8f);
        }
        CloseLevelUpPanel();
    }

    void CloseLevelUpPanel()
    {
        if (levelUpPanel != null)
        {
            levelUpPanel.SetActive(false);
        }
        Time.timeScale = 1f;
    }

    void BuildHUDIfNeeded()
    {
        if (xpSlider != null && levelText != null) return;

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        hudRoot = new GameObject("XpHudContainer");
        hudRoot.transform.SetParent(canvas.transform, false);
        RectTransform rootRect = hudRoot.AddComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 1f);
        rootRect.anchorMax = new Vector2(0.5f, 1f);
        rootRect.pivot = new Vector2(0.5f, 1f);
        rootRect.anchoredPosition = new Vector2(0f, -16f);
        rootRect.sizeDelta = new Vector2(460f, 54f);

        GameObject bgObj = new GameObject("XpBarBg");
        bgObj.transform.SetParent(hudRoot.transform, false);
        RectTransform bgRect = bgObj.AddComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0.5f);
        bgRect.anchorMax = new Vector2(1f, 0.5f);
        bgRect.anchoredPosition = new Vector2(0f, -10f);
        bgRect.sizeDelta = new Vector2(0f, 20f);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.1f, 0.12f, 0.16f, 0.85f);

        GameObject fillArea = new GameObject("FillArea");
        fillArea.transform.SetParent(bgObj.transform, false);
        RectTransform areaRect = fillArea.AddComponent<RectTransform>();
        areaRect.anchorMin = Vector2.zero;
        areaRect.anchorMax = Vector2.one;
        areaRect.offsetMin = new Vector2(3f, 3f);
        areaRect.offsetMax = new Vector2(-3f, -3f);

        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(fillArea.transform, false);
        RectTransform fillRect = fillObj.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        xpFillImage = fillObj.AddComponent<Image>();
        xpFillImage.color = new Color(0.15f, 0.85f, 0.95f, 1f);
        xpFillImage.type = Image.Type.Filled;
        xpFillImage.fillMethod = Image.FillMethod.Horizontal;
        xpFillImage.fillAmount = 0f;

        xpSlider = bgObj.AddComponent<Slider>();
        xpSlider.interactable = false;
        xpSlider.targetGraphic = xpFillImage;
        xpSlider.fillRect = fillRect;
        xpSlider.minValue = 0f;
        xpSlider.maxValue = 1f;
        xpSlider.value = 0f;

        GameObject levelObj = new GameObject("LevelText");
        levelObj.transform.SetParent(hudRoot.transform, false);
        RectTransform levelRect = levelObj.AddComponent<RectTransform>();
        levelRect.anchorMin = new Vector2(0f, 1f);
        levelRect.anchorMax = new Vector2(0.5f, 1f);
        levelRect.pivot = new Vector2(0f, 1f);
        levelRect.anchoredPosition = new Vector2(0f, 0f);
        levelRect.sizeDelta = new Vector2(200f, 26f);
        levelText = levelObj.AddComponent<TextMeshProUGUI>();
        levelText.text = "Level 1";
        levelText.fontSize = 20f;
        levelText.fontStyle = FontStyles.Bold;
        levelText.color = Color.white;
        levelText.alignment = TextAlignmentOptions.Left;

        GameObject xpTxtObj = new GameObject("XpValueText");
        xpTxtObj.transform.SetParent(hudRoot.transform, false);
        RectTransform xpTxtRect = xpTxtObj.AddComponent<RectTransform>();
        xpTxtRect.anchorMin = new Vector2(0.5f, 1f);
        xpTxtRect.anchorMax = new Vector2(1f, 1f);
        xpTxtRect.pivot = new Vector2(1f, 1f);
        xpTxtRect.anchoredPosition = new Vector2(0f, 0f);
        xpTxtRect.sizeDelta = new Vector2(220f, 26f);
        xpValueText = xpTxtObj.AddComponent<TextMeshProUGUI>();
        xpValueText.text = "0 / 100 XP";
        xpValueText.fontSize = 18f;
        xpValueText.color = new Color(0.7f, 0.95f, 1f, 1f);
        xpValueText.alignment = TextAlignmentOptions.Right;
    }

    void BuildLevelUpPanelIfNeeded()
    {
        if (levelUpPanel != null)
        {
            levelUpPanel.SetActive(false);
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        levelUpPanel = new GameObject("LevelUpPanel");
        levelUpPanel.transform.SetParent(canvas.transform, false);
        RectTransform panelRect = levelUpPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        Image overlay = levelUpPanel.AddComponent<Image>();
        overlay.color = new Color(0f, 0f, 0f, 0.72f);

        GameObject cardObj = new GameObject("Card");
        cardObj.transform.SetParent(levelUpPanel.transform, false);
        RectTransform cardRect = cardObj.AddComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(440f, 340f);
        Image cardImg = cardObj.AddComponent<Image>();
        cardImg.color = new Color(0.14f, 0.17f, 0.24f, 0.98f);

        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(cardObj.transform, false);
        RectTransform titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -20f);
        titleRect.sizeDelta = new Vector2(400f, 44f);
        levelUpTitleText = titleObj.AddComponent<TextMeshProUGUI>();
        levelUpTitleText.text = "LEVEL UP!";
        levelUpTitleText.fontSize = 28f;
        levelUpTitleText.fontStyle = FontStyles.Bold;
        levelUpTitleText.color = new Color(1f, 0.85f, 0.25f, 1f);
        levelUpTitleText.alignment = TextAlignmentOptions.Center;

        CreateUpgradeButton(cardObj.transform, "SpeedUpgradeBtn", "Tang Toc Do (+15% Speed)", new Vector2(0f, 45f), UpgradeMoveSpeed);
        CreateUpgradeButton(cardObj.transform, "RangeUpgradeBtn", "Tang Tam Hut XP (+1.5m)", new Vector2(0f, -35f), UpgradePickupRange);
        CreateUpgradeButton(cardObj.transform, "SpawnUpgradeBtn", "Tang Tan Suat Spawn (+20%)", new Vector2(0f, -115f), UpgradeSpawnRate);

        levelUpPanel.SetActive(false);
    }

    void CreateUpgradeButton(Transform parent, string btnName, string label, Vector2 anchoredPos, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(btnName);
        btnObj.transform.SetParent(parent, false);
        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(360f, 58f);

        Image img = btnObj.AddComponent<Image>();
        img.color = new Color(0.22f, 0.52f, 0.78f, 1f);

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform txtRect = txtObj.AddComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = new Vector2(10f, 0f);
        txtRect.offsetMax = new Vector2(-10f, 0f);

        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 20f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
    }
}
