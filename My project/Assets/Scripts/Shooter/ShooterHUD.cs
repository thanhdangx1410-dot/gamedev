using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ShooterGame
{
    public class ShooterHUD : MonoBehaviour
    {
        public static ShooterHUD Instance { get; private set; }

        [Header("Battle Royale UI Vitals")]
        [SerializeField] private Image mainHealthImage;
        [SerializeField] private Image[] armorImages;
        [SerializeField] private TMP_Text cashAmountText;
        [SerializeField] private TMP_Text armorAmountText;
        [SerializeField] private Image damageFlashPanel;

        [Header("Shooter Info Texts")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text weaponNameText;
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private TMP_Text killsText;

        [Header("Crosshair")]
        [SerializeField] private Transform crosshairTransform;
        [SerializeField] private Image[] crosshairBars;

        private Coroutine flashRoutine;
        private Coroutine hitmarkerRoutine;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (GameDataManager.Instance != null)
            {
                GameDataManager.Instance.OnDataChanged += RefreshCoins;
            }
            RefreshCoins();
            UpdateSurvivalTime(0f);
            UpdateWave(1);
            UpdateKills(0);
        }

        public void UpdateSurvivalTime(float seconds)
        {
            if (timerText == null) return;
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int mins = total / 60;
            int secs = total % 60;
            timerText.text = $"{mins:00}:{secs:00}";
        }

        private void OnDestroy()
        {
            if (GameDataManager.Instance != null)
            {
                GameDataManager.Instance.OnDataChanged -= RefreshCoins;
            }
        }

        public void RefreshCoins()
        {
            if (cashAmountText != null && GameDataManager.Instance != null)
            {
                cashAmountText.text = GameDataManager.Instance.TotalCoins.ToString("0");
            }
        }

        public void UpdateVitals(float hp, float maxHp, float armor, float maxArmor)
        {
            if (mainHealthImage != null)
            {
                mainHealthImage.fillAmount = maxHp > 0f ? Mathf.Clamp01(hp / maxHp) : 0f;
            }

            if (armorAmountText != null)
            {
                armorAmountText.text = Mathf.CeilToInt(armor).ToString();
            }

            if (armorImages != null && armorImages.Length > 0)
            {
                float perSegment = maxArmor / armorImages.Length;
                for (int i = 0; i < armorImages.Length; i++)
                {
                    if (armorImages[i] == null) continue;
                    float segValue = Mathf.Clamp01((armor - i * perSegment) / Mathf.Max(1f, perSegment));
                    armorImages[i].fillAmount = segValue;
                }
            }
        }

        public void UpdateWeaponName(string weaponName)
        {
            if (weaponNameText != null)
            {
                weaponNameText.text = $"Weapon: {weaponName}";
            }
        }

        public void UpdateWave(int wave)
        {
            if (waveText != null)
            {
                waveText.text = $"WAVE {wave}";
            }
        }

        public void UpdateKills(int kills)
        {
            if (killsText != null)
            {
                killsText.text = $"Kills: {kills}";
            }
        }

        public void TriggerDamageFlash()
        {
            if (damageFlashPanel == null) return;
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(DamageFlashCoroutine());
        }

        public void TriggerHitmarker()
        {
            if (crosshairTransform == null && (crosshairBars == null || crosshairBars.Length == 0)) return;
            if (hitmarkerRoutine != null) StopCoroutine(hitmarkerRoutine);
            hitmarkerRoutine = StartCoroutine(HitmarkerCoroutine());
        }

        private IEnumerator HitmarkerCoroutine()
        {
            Color hitColor = new Color(1f, 0.18f, 0.18f, 1f);
            Color normalColor = new Color(1f, 1f, 1f, 0.85f);

            if (crosshairTransform != null) crosshairTransform.localScale = Vector3.one * 1.38f;
            if (crosshairBars != null)
            {
                for (int i = 0; i < crosshairBars.Length; i++)
                {
                    if (crosshairBars[i] != null) crosshairBars[i].color = hitColor;
                }
            }

            yield return new WaitForSeconds(0.12f);

            if (crosshairTransform != null) crosshairTransform.localScale = Vector3.one;
            if (crosshairBars != null)
            {
                for (int i = 0; i < crosshairBars.Length; i++)
                {
                    if (crosshairBars[i] != null) crosshairBars[i].color = normalColor;
                }
            }
        }

        private IEnumerator DamageFlashCoroutine()
        {
            damageFlashPanel.color = new Color(0.85f, 0.1f, 0.1f, 0.38f);
            yield return new WaitForSeconds(0.14f);
            damageFlashPanel.color = new Color(0.85f, 0.1f, 0.1f, 0f);
        }
    }
}
