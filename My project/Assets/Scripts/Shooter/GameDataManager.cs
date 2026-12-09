using System;
using UnityEngine;

namespace ShooterGame
{
    [Serializable]
    public struct CharacterInfo
    {
        public string id;
        public string displayName;
        public string resourcePath;
        public int price;
        public string description;
    }

    [Serializable]
    public struct WeaponInfo
    {
        public string id;
        public string displayName;
        public string resourcePath;
        public int price;
        public float damage;
        public float fireRate;
        public float range;
        public float spread;
        public int pellets;
        public int animStyle;
        public string description;
    }

    [Serializable]
    public struct AuraInfo
    {
        public string id;
        public string displayName;
        public int price;
        public Color color;
        public string description;
    }

    public class GameDataManager : MonoBehaviour
    {
        private const string PrefsCoinsKey = "Shooter_TotalCoins";
        private const string PrefsCharSelectedKey = "Shooter_SelectedChar";
        private const string PrefsWeaponSelectedKey = "Shooter_SelectedWeapon";
        private const string PrefsAuraSelectedKey = "Shooter_SelectedAura";
        private const string PrefsCharUnlockPrefix = "Shooter_UnlockChar_";
        private const string PrefsWeaponUnlockPrefix = "Shooter_UnlockWeapon_";
        private const string PrefsAuraUnlockPrefix = "Shooter_UnlockAura_";

        public static GameDataManager Instance { get; private set; }

        public static readonly CharacterInfo[] Characters =
        {
            new CharacterInfo { id = "char_01m_01", displayName = "Alex (Mac dinh)", resourcePath = "Shooter/Characters/npc_csl_00_character_01m_01", price = 0, description = "Chien binh khoi dau" },
            new CharacterInfo { id = "char_01f_01", displayName = "Maya", resourcePath = "Shooter/Characters/npc_csl_00_character_01f_01", price = 50, description = "Linh hoat va nhanh nhen" },
            new CharacterInfo { id = "char_02m_01", displayName = "Lucas", resourcePath = "Shooter/Characters/npc_csl_00_character_02m_01", price = 80, description = "Xa thu duong pho" },
            new CharacterInfo { id = "char_02f_01", displayName = "Elena", resourcePath = "Shooter/Characters/npc_csl_00_character_02f_01", price = 100, description = "Trinh sat rung xanh" },
            new CharacterInfo { id = "char_01m_02", displayName = "Marcus", resourcePath = "Shooter/Characters/npc_csl_00_character_01m_02", price = 120, description = "Doi truong xung kich" },
            new CharacterInfo { id = "char_01f_02", displayName = "Sophia", resourcePath = "Shooter/Characters/npc_csl_00_character_01f_02", price = 150, description = "Chien binh tinh nhue" }
        };

        public static readonly WeaponInfo[] Weapons =
        {
            new WeaponInfo { id = "pistol_r", displayName = "Pistol R (Dual)", resourcePath = "Shooter/Weapons/Pistol_R_PreSet", price = 0, damage = 26f, fireRate = 0.28f, range = 42f, spread = 1.2f, pellets = 1, animStyle = 0, description = "Sung luc doi | DMG 26" },
            new WeaponInfo { id = "ar_w", displayName = "AR-W Assault", resourcePath = "Shooter/Weapons/AR_W_PreSet", price = 60, damage = 32f, fireRate = 0.13f, range = 58f, spread = 2.0f, pellets = 1, animStyle = 1, description = "Sung truong nhanh | DMG 32" },
            new WeaponInfo { id = "ar_x", displayName = "AR-X Tactical", resourcePath = "Shooter/Weapons/AR_X_PreSet", price = 140, damage = 40f, fireRate = 0.11f, range = 65f, spread = 1.3f, pellets = 1, animStyle = 1, description = "Chinh xac cao | DMG 40" },
            new WeaponInfo { id = "shotgun_p", displayName = "Shotgun P", resourcePath = "Shooter/Weapons/ShotGun_P_PreSet", price = 200, damage = 24f, fireRate = 0.70f, range = 26f, spread = 8.0f, pellets = 6, animStyle = 2, description = "Shotgun 6 vien | DMG 24x6" },
            new WeaponInfo { id = "launcher_g", displayName = "Launcher G", resourcePath = "Shooter/Weapons/Launcher_G_PreSet", price = 300, damage = 95f, fireRate = 0.85f, range = 60f, spread = 1.0f, pellets = 1, animStyle = 1, description = "Sung hang nang | DMG 95" }
        };

        public static readonly AuraInfo[] Auras =
        {
            new AuraInfo { id = "none", displayName = "Khong co", price = 0, color = new Color(1f, 1f, 1f, 0f), description = "Mac dinh khong lop boc" },
            new AuraInfo { id = "red", displayName = "Lop boc Do", price = 30, color = new Color(1f, 0.2f, 0.2f, 0.28f), description = "+30 Mau toi da (HP)" },
            new AuraInfo { id = "green", displayName = "Lop boc Xanh la", price = 50, color = new Color(0.2f, 1f, 0.35f, 0.28f), description = "+60 Giap toi da (Armor)" },
            new AuraInfo { id = "blue", displayName = "Lop boc Xanh lam", price = 80, color = new Color(0.2f, 0.65f, 1f, 0.28f), description = "Giam 20% sat thuong nhan vao" },
            new AuraInfo { id = "orange", displayName = "Lop boc Cam", price = 120, color = new Color(1f, 0.55f, 0.1f, 0.28f), description = "+15% toc do ban & hoi giap" }
        };

        public int TotalCoins { get; private set; }
        public int SelectedCharacterIndex { get; private set; }
        public int SelectedWeaponIndex { get; private set; }
        public int SelectedAuraIndex { get; private set; }

        public event Action OnDataChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureInstanceOnLaunch()
        {
            if (Instance != null) return;
            GameObject go = new GameObject("GameDataManager");
            go.AddComponent<GameDataManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadData();
        }

        public void LoadData()
        {
            if (!PlayerPrefs.HasKey(PrefsCoinsKey))
            {
                PlayerPrefs.SetInt(PrefsCoinsKey, 100);
            }
            TotalCoins = PlayerPrefs.GetInt(PrefsCoinsKey, 100);

            PlayerPrefs.SetInt(PrefsCharUnlockPrefix + 0, 1);
            PlayerPrefs.SetInt(PrefsWeaponUnlockPrefix + 0, 1);
            PlayerPrefs.SetInt(PrefsAuraUnlockPrefix + 0, 1);

            SelectedCharacterIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefsCharSelectedKey, 0), 0, Characters.Length - 1);
            SelectedWeaponIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefsWeaponSelectedKey, 0), 0, Weapons.Length - 1);
            SelectedAuraIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefsAuraSelectedKey, 0), 0, Auras.Length - 1);

            if (!IsCharacterUnlocked(SelectedCharacterIndex)) SelectedCharacterIndex = 0;
            if (!IsWeaponUnlocked(SelectedWeaponIndex)) SelectedWeaponIndex = 0;
            if (!IsAuraUnlocked(SelectedAuraIndex)) SelectedAuraIndex = 0;

            PlayerPrefs.Save();
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            TotalCoins += amount;
            PlayerPrefs.SetInt(PrefsCoinsKey, TotalCoins);
            PlayerPrefs.Save();
            OnDataChanged?.Invoke();
        }

        public bool IsCharacterUnlocked(int index)
        {
            if (index == 0) return true;
            return PlayerPrefs.GetInt(PrefsCharUnlockPrefix + index, 0) == 1;
        }

        public bool IsWeaponUnlocked(int index)
        {
            if (index == 0) return true;
            return PlayerPrefs.GetInt(PrefsWeaponUnlockPrefix + index, 0) == 1;
        }

        public bool IsAuraUnlocked(int index)
        {
            if (index == 0) return true;
            return PlayerPrefs.GetInt(PrefsAuraUnlockPrefix + index, 0) == 1;
        }

        public bool TrySelectOrBuyCharacter(int index)
        {
            if (index < 0 || index >= Characters.Length) return false;
            if (IsCharacterUnlocked(index))
            {
                SelectedCharacterIndex = index;
                PlayerPrefs.SetInt(PrefsCharSelectedKey, index);
                PlayerPrefs.Save();
                OnDataChanged?.Invoke();
                return true;
            }
            int price = Characters[index].price;
            if (TotalCoins < price) return false;
            TotalCoins -= price;
            PlayerPrefs.SetInt(PrefsCoinsKey, TotalCoins);
            PlayerPrefs.SetInt(PrefsCharUnlockPrefix + index, 1);
            SelectedCharacterIndex = index;
            PlayerPrefs.SetInt(PrefsCharSelectedKey, index);
            PlayerPrefs.Save();
            OnDataChanged?.Invoke();
            return true;
        }

        public bool TrySelectOrBuyWeapon(int index)
        {
            if (index < 0 || index >= Weapons.Length) return false;
            if (IsWeaponUnlocked(index))
            {
                SelectedWeaponIndex = index;
                PlayerPrefs.SetInt(PrefsWeaponSelectedKey, index);
                PlayerPrefs.Save();
                OnDataChanged?.Invoke();
                return true;
            }
            int price = Weapons[index].price;
            if (TotalCoins < price) return false;
            TotalCoins -= price;
            PlayerPrefs.SetInt(PrefsCoinsKey, TotalCoins);
            PlayerPrefs.SetInt(PrefsWeaponUnlockPrefix + index, 1);
            SelectedWeaponIndex = index;
            PlayerPrefs.SetInt(PrefsWeaponSelectedKey, index);
            PlayerPrefs.Save();
            OnDataChanged?.Invoke();
            return true;
        }

        public bool TrySelectOrBuyAura(int index)
        {
            if (index < 0 || index >= Auras.Length) return false;
            if (IsAuraUnlocked(index))
            {
                SelectedAuraIndex = index;
                PlayerPrefs.SetInt(PrefsAuraSelectedKey, index);
                PlayerPrefs.Save();
                OnDataChanged?.Invoke();
                return true;
            }
            int price = Auras[index].price;
            if (TotalCoins < price) return false;
            TotalCoins -= price;
            PlayerPrefs.SetInt(PrefsCoinsKey, TotalCoins);
            PlayerPrefs.SetInt(PrefsAuraUnlockPrefix + index, 1);
            SelectedAuraIndex = index;
            PlayerPrefs.SetInt(PrefsAuraSelectedKey, index);
            PlayerPrefs.Save();
            OnDataChanged?.Invoke();
            return true;
        }

        public CharacterInfo GetSelectedCharacter() => Characters[SelectedCharacterIndex];
        public WeaponInfo GetSelectedWeapon() => Weapons[SelectedWeaponIndex];
        public AuraInfo GetSelectedAura() => Auras[SelectedAuraIndex];
    }
}
