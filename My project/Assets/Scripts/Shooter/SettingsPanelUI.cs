using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ShooterGame
{
    public class SettingsPanelUI : MonoBehaviour
    {
        [Header("Sliders")]
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeValueText;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private TMP_Text sensitivityValueText;
        [SerializeField] private Slider brightnessSlider;
        [SerializeField] private TMP_Text brightnessValueText;

        [Header("Difficulty Buttons")]
        [SerializeField] private Button diffEasyButton;
        [SerializeField] private Button diffNormalButton;
        [SerializeField] private Button diffHardButton;

        [Header("Actions")]
        [SerializeField] private Button resetButton;
        [SerializeField] private Button backButton;

        private Action onBackAction;
        private bool isRefreshing;

        private void Awake()
        {
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
            if (brightnessSlider != null) brightnessSlider.onValueChanged.AddListener(OnBrightnessChanged);

            if (diffEasyButton != null) diffEasyButton.onClick.AddListener(() => SelectDifficulty(0));
            if (diffNormalButton != null) diffNormalButton.onClick.AddListener(() => SelectDifficulty(1));
            if (diffHardButton != null) diffHardButton.onClick.AddListener(() => SelectDifficulty(2));

            if (resetButton != null) resetButton.onClick.AddListener(OnResetClicked);
            if (backButton != null) backButton.onClick.AddListener(OnBackClicked);
        }

        private void OnEnable()
        {
            RefreshUI();
        }

        public void Open(Action onBack)
        {
            onBackAction = onBack;
            gameObject.SetActive(true);
            RefreshUI();
        }

        public void RefreshUI()
        {
            if (GameSettingsManager.Instance == null) return;
            isRefreshing = true;

            if (volumeSlider != null)
            {
                volumeSlider.minValue = 0f;
                volumeSlider.maxValue = 1f;
                volumeSlider.value = GameSettingsManager.Instance.MasterVolume;
            }
            if (volumeValueText != null)
            {
                volumeValueText.text = $"{Mathf.RoundToInt(GameSettingsManager.Instance.MasterVolume * 100f)}%";
            }

            if (sensitivitySlider != null)
            {
                sensitivitySlider.minValue = 0.5f;
                sensitivitySlider.maxValue = 5.0f;
                sensitivitySlider.value = GameSettingsManager.Instance.MouseSensitivity;
            }
            if (sensitivityValueText != null)
            {
                sensitivityValueText.text = GameSettingsManager.Instance.MouseSensitivity.ToString("0.0");
            }

            if (brightnessSlider != null)
            {
                brightnessSlider.minValue = 0f;
                brightnessSlider.maxValue = 1f;
                brightnessSlider.value = GameSettingsManager.Instance.BrightnessFog;
            }
            if (brightnessValueText != null)
            {
                brightnessValueText.text = $"{Mathf.RoundToInt(GameSettingsManager.Instance.BrightnessFog * 100f)}%";
            }

            UpdateGroupColors(GameSettingsManager.Instance.Difficulty, diffEasyButton, diffNormalButton, diffHardButton);
            isRefreshing = false;
        }

        private void UpdateGroupColors(int selected, Button b0, Button b1, Button b2)
        {
            SetBtnHighlight(b0, selected == 0);
            SetBtnHighlight(b1, selected == 1);
            SetBtnHighlight(b2, selected == 2);
        }

        private void SetBtnHighlight(Button btn, bool active)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = active ? new Color(0.91f, 0.608f, 0.176f, 0.95f) : new Color(0.10f, 0.13f, 0.18f, 0.95f);
            }
            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>();
            if (txt != null)
            {
                txt.color = active ? new Color(0.05f, 0.06f, 0.08f, 1f) : Color.white;
            }
        }

        private void OnVolumeChanged(float val)
        {
            if (isRefreshing || GameSettingsManager.Instance == null) return;
            GameSettingsManager.Instance.SetMasterVolume(val);
            if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        private void OnSensitivityChanged(float val)
        {
            if (isRefreshing || GameSettingsManager.Instance == null) return;
            GameSettingsManager.Instance.SetMouseSensitivity(val);
            if (sensitivityValueText != null) sensitivityValueText.text = val.ToString("0.0");
        }

        private void OnBrightnessChanged(float val)
        {
            if (isRefreshing || GameSettingsManager.Instance == null) return;
            GameSettingsManager.Instance.SetBrightnessFog(val);
            if (brightnessValueText != null) brightnessValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        private void SelectDifficulty(int level)
        {
            if (GameSettingsManager.Instance == null) return;
            GameSettingsManager.Instance.SetDifficulty(level);
            UpdateGroupColors(level, diffEasyButton, diffNormalButton, diffHardButton);
        }

        private void OnResetClicked()
        {
            if (GameSettingsManager.Instance == null) return;
            GameSettingsManager.Instance.ResetToDefaults();
            RefreshUI();
        }

        private void OnBackClicked()
        {
            gameObject.SetActive(false);
            onBackAction?.Invoke();
        }
    }
}
