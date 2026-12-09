using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace ShooterGame
{
    public class MainMenuUI : MonoBehaviour
    {
        public static bool OpenShopDirectly;

        public enum ShopTab
        {
            Weapons = 0,
            Characters = 1,
            Auras = 2
        }

        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private SettingsPanelUI settingsPanel;

        [Header("Main Menu Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("Shop References")]
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private Button backButton;
        [SerializeField] private Button tabWeaponsButton;
        [SerializeField] private Button tabCharactersButton;
        [SerializeField] private Button tabAurasButton;
        [SerializeField] private Transform itemsContainer;

        private static readonly Color AccentOrange = new Color(0.91f, 0.608f, 0.176f, 1f);
        private ShopTab currentTab = ShopTab.Weapons;
        private readonly List<GameObject> spawnedCards = new List<GameObject>();

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (shopButton != null) shopButton.onClick.AddListener(OnOpenShopClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnOpenSettingsClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
            if (backButton != null) backButton.onClick.AddListener(OnBackToMenuClicked);

            if (tabWeaponsButton != null) tabWeaponsButton.onClick.AddListener(() => SwitchTab(ShopTab.Weapons));
            if (tabCharactersButton != null) tabCharactersButton.onClick.AddListener(() => SwitchTab(ShopTab.Characters));
            if (tabAurasButton != null) tabAurasButton.onClick.AddListener(() => SwitchTab(ShopTab.Auras));

            if (GameDataManager.Instance != null)
            {
                GameDataManager.Instance.OnDataChanged += RefreshShopUI;
            }

            if (OpenShopDirectly)
            {
                OpenShopDirectly = false;
                OnOpenShopClicked();
            }
            else
            {
                ShowMainMenu();
            }
        }

        private void OnDestroy()
        {
            if (GameDataManager.Instance != null)
            {
                GameDataManager.Instance.OnDataChanged -= RefreshShopUI;
            }
        }

        public void ShowMainMenu()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
            if (shopPanel != null) shopPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
            RefreshCoins();
        }

        public void OnOpenSettingsClicked()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (shopPanel != null) shopPanel.SetActive(false);
            if (settingsPanel != null)
            {
                settingsPanel.Open(() => ShowMainMenu());
            }
        }

        public void OnPlayClicked()
        {
            SceneManager.LoadScene("GameMap");
        }

        public void OnOpenShopClicked()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
            if (shopPanel != null) shopPanel.SetActive(true);
            SwitchTab(currentTab);
        }

        public void OnBackToMenuClicked()
        {
            ShowMainMenu();
        }

        public void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void SwitchTab(ShopTab tab)
        {
            currentTab = tab;
            UpdateTabButtonColors();
            RefreshShopUI();
        }

        private void UpdateTabButtonColors()
        {
            SetTabStyle(tabWeaponsButton, currentTab == ShopTab.Weapons);
            SetTabStyle(tabCharactersButton, currentTab == ShopTab.Characters);
            SetTabStyle(tabAurasButton, currentTab == ShopTab.Auras);
        }

        private void SetTabStyle(Button btn, bool active)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = active
                    ? new Color(AccentOrange.r, AccentOrange.g, AccentOrange.b, 0.92f)
                    : new Color(0.06f, 0.08f, 0.12f, 0.78f);
            }
            Outline outline = btn.GetComponent<Outline>();
            if (outline != null)
            {
                outline.effectColor = active ? AccentOrange : new Color(1f, 1f, 1f, 0.28f);
            }
            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>();
            if (txt != null)
            {
                txt.color = active ? new Color(0.05f, 0.06f, 0.08f, 1f) : Color.white;
            }
        }

        private void RefreshCoins()
        {
            if (coinsText != null && GameDataManager.Instance != null)
            {
                coinsText.text = $"Coins: {GameDataManager.Instance.TotalCoins}";
            }
        }

        private void RefreshShopUI()
        {
            RefreshCoins();
            if (itemsContainer == null || GameDataManager.Instance == null) return;

            for (int i = 0; i < spawnedCards.Count; i++)
            {
                if (spawnedCards[i] != null) Destroy(spawnedCards[i]);
            }
            spawnedCards.Clear();

            if (currentTab == ShopTab.Weapons)
            {
                for (int i = 0; i < GameDataManager.Weapons.Length; i++)
                {
                    int idx = i;
                    WeaponInfo info = GameDataManager.Weapons[i];
                    bool unlocked = GameDataManager.Instance.IsWeaponUnlocked(i);
                    bool selected = GameDataManager.Instance.SelectedWeaponIndex == i;
                    Sprite icon = Resources.Load<Sprite>("ShopIcons/" + info.id);
                    CreateItemCard(
                        info.displayName,
                        info.price,
                        unlocked,
                        selected,
                        icon,
                        Color.white,
                        () => GameDataManager.Instance.TrySelectOrBuyWeapon(idx)
                    );
                }
            }
            else if (currentTab == ShopTab.Characters)
            {
                for (int i = 0; i < GameDataManager.Characters.Length; i++)
                {
                    int idx = i;
                    CharacterInfo info = GameDataManager.Characters[i];
                    bool unlocked = GameDataManager.Instance.IsCharacterUnlocked(i);
                    bool selected = GameDataManager.Instance.SelectedCharacterIndex == i;
                    Sprite icon = Resources.Load<Sprite>("ShopIcons/" + info.id);
                    CreateItemCard(
                        info.displayName,
                        info.price,
                        unlocked,
                        selected,
                        icon,
                        Color.white,
                        () => GameDataManager.Instance.TrySelectOrBuyCharacter(idx)
                    );
                }
            }
            else
            {
                Sprite circleSprite = Resources.Load<Sprite>("ShopIcons/aura_circle");
                for (int i = 0; i < GameDataManager.Auras.Length; i++)
                {
                    int idx = i;
                    AuraInfo info = GameDataManager.Auras[i];
                    bool unlocked = GameDataManager.Instance.IsAuraUnlocked(i);
                    bool selected = GameDataManager.Instance.SelectedAuraIndex == i;
                    Color badgeColor = info.color.a > 0.01f
                        ? new Color(info.color.r, info.color.g, info.color.b, 0.92f)
                        : new Color(0.35f, 0.38f, 0.44f, 0.75f);
                    CreateItemCard(
                        info.displayName,
                        info.price,
                        unlocked,
                        selected,
                        circleSprite,
                        badgeColor,
                        () => GameDataManager.Instance.TrySelectOrBuyAura(idx)
                    );
                }
            }
        }

        private void CreateItemCard(string title, int price, bool unlocked, bool selected, Sprite iconSprite, Color iconTint, System.Action onAction)
        {
            GameObject card = new GameObject("ShopCard_" + title, typeof(RectTransform), typeof(Image), typeof(Outline));
            card.transform.SetParent(itemsContainer, false);
            spawnedCards.Add(card);

            Image bg = card.GetComponent<Image>();
            bg.color = selected ? new Color(0.11f, 0.13f, 0.16f, 0.95f) : new Color(0.07f, 0.09f, 0.12f, 0.92f);

            Outline cardOutline = card.GetComponent<Outline>();
            cardOutline.effectColor = selected ? AccentOrange : new Color(1f, 1f, 1f, 0.22f);
            cardOutline.effectDistance = selected ? new Vector2(2.5f, -2.5f) : new Vector2(1.2f, -1.2f);

            VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.spacing = 8;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            GameObject previewFrame = new GameObject("PreviewFrame", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            previewFrame.transform.SetParent(card.transform, false);
            previewFrame.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.07f, 0.75f);
            previewFrame.GetComponent<LayoutElement>().preferredHeight = 148;

            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(previewFrame.transform, false);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.08f, 0.08f);
            iconRt.anchorMax = new Vector2(0.92f, 0.92f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;

            Image iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
            iconImg.color = iconSprite != null ? iconTint : new Color(iconTint.r, iconTint.g, iconTint.b, 0.25f);

            TMP_Text titleTxt = CreateText(card.transform, title, 20, FontStyles.Bold, Color.white, 34, true);
            titleTxt.alignment = TextAlignmentOptions.Center;

            string priceLabel = unlocked ? (selected ? "DA MO KHOA" : "SAN SANG") : (price == 0 ? "Mien phi" : $"{price} Coins");
            TMP_Text priceTxt = CreateText(card.transform, priceLabel, 16, FontStyles.Bold, AccentOrange, 26, true);
            priceTxt.alignment = TextAlignmentOptions.Center;

            GameObject btnGo = new GameObject("ActionButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline), typeof(LayoutElement));
            btnGo.transform.SetParent(card.transform, false);
            btnGo.GetComponent<LayoutElement>().preferredHeight = 42;

            bool canAfford = GameDataManager.Instance.TotalCoins >= price;
            Image btnImg = btnGo.GetComponent<Image>();
            Button btn = btnGo.GetComponent<Button>();
            Outline btnOutline = btnGo.GetComponent<Outline>();
            btnOutline.effectDistance = new Vector2(1f, -1f);

            string btnLabel;
            Color btnTxtCol = Color.white;
            if (selected)
            {
                btnLabel = "DANG DUNG";
                btnImg.color = AccentOrange;
                btnOutline.effectColor = AccentOrange;
                btnTxtCol = new Color(0.05f, 0.06f, 0.08f, 1f);
                btn.interactable = false;
            }
            else if (unlocked)
            {
                btnLabel = "CHON";
                btnImg.color = new Color(0.14f, 0.22f, 0.34f, 0.95f);
                btnOutline.effectColor = new Color(0.45f, 0.72f, 1f, 0.7f);
                btn.interactable = true;
            }
            else if (canAfford)
            {
                btnLabel = $"MUA ({price})";
                btnImg.color = new Color(0.18f, 0.14f, 0.08f, 0.95f);
                btnOutline.effectColor = AccentOrange;
                btn.interactable = true;
            }
            else
            {
                btnLabel = "KHONG DU XU";
                btnImg.color = new Color(0.16f, 0.10f, 0.10f, 0.85f);
                btnOutline.effectColor = new Color(0.65f, 0.25f, 0.25f, 0.55f);
                btn.interactable = false;
            }

            TMP_Text btnTxt = CreateText(btnGo.transform, btnLabel, 15, FontStyles.Bold, btnTxtCol, 42, true);
            btnTxt.alignment = TextAlignmentOptions.Center;
            RectTransform btnTxtRt = btnTxt.GetComponent<RectTransform>();
            btnTxtRt.anchorMin = Vector2.zero;
            btnTxtRt.anchorMax = Vector2.one;
            btnTxtRt.offsetMin = Vector2.zero;
            btnTxtRt.offsetMax = Vector2.zero;

            btn.onClick.AddListener(() => onAction?.Invoke());
        }

        private TMP_Text CreateText(Transform parent, string content, float fontSize, FontStyles style, Color color, float height, bool autoSize)
        {
            GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;
            TextMeshProUGUI txt = go.GetComponent<TextMeshProUGUI>();
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.textWrappingMode = TextWrappingModes.Normal;
            if (autoSize)
            {
                txt.enableAutoSizing = true;
                txt.fontSizeMin = 11f;
                txt.fontSizeMax = fontSize;
            }
            return txt;
        }
    }
}
