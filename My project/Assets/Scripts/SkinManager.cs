using UnityEngine;

public class SkinManager : MonoBehaviour
{
    public static SkinManager Instance { get; private set; }

    [Header("Shield Colors (0: Red, 1: Blue, 2: Orange, 3: Green)")]
    public Material[] skinMaterials;
    public int[] skinPrices = new int[] { 10, 30, 50, 20 };

    private const string SELECTED_SKIN_KEY = "SelectedSkinIndex";
    private const string UNLOCKED_SKIN_PREFIX = "SkinUnlocked_";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        ApplySkinToPlayer();
    }

    public int GetSelectedSkin()
    {
        return PlayerPrefs.GetInt(SELECTED_SKIN_KEY, -1);
    }

    public void SelectSkin(int index)
    {
        PlayerPrefs.SetInt(SELECTED_SKIN_KEY, index);
        PlayerPrefs.Save();
        ApplySkinToPlayer();

        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.ApplyShieldEffect(index, false);
        }
    }

    public bool IsSkinUnlocked(int index)
    {
        return PlayerPrefs.GetInt(UNLOCKED_SKIN_PREFIX + index, 0) == 1;
    }

    public bool CanAfford(int index)
    {
        if (index < 0 || index >= skinPrices.Length) return false;
        return GetTotalCoins() >= skinPrices[index];
    }

    public bool BuySkin(int index)
    {
        if (index < 0 || index >= skinPrices.Length) return false;

        int price = skinPrices[index];
        int totalCoins = GetTotalCoins();

        if (totalCoins >= price)
        {
            AddTotalCoins(-price);
            PlayerPrefs.SetInt(UNLOCKED_SKIN_PREFIX + index, 1);
            PlayerPrefs.SetInt(SELECTED_SKIN_KEY, index);
            PlayerPrefs.Save();
            ApplySkinToPlayer();

            if (PlayerStats.Instance != null)
            {
                PlayerStats.Instance.ApplyShieldEffect(index, true);
            }

            return true;
        }

        return false;
    }

    public int GetTotalCoins()
    {
        return PlayerPrefs.GetInt("TotalCoins", 0);
    }

    public void AddTotalCoins(int amount)
    {
        int current = GetTotalCoins();
        PlayerPrefs.SetInt("TotalCoins", Mathf.Max(0, current + amount));
        PlayerPrefs.Save();
    }

    public void ApplySkinToPlayer()
    {
        PlayerMovement player = Object.FindAnyObjectByType<PlayerMovement>();
        if (player != null)
        {
            CharacterVisual visual = player.GetComponent<CharacterVisual>();
            if (visual != null)
            {
                visual.SetShieldColor(GetSelectedSkin());
            }
        }
    }
}
