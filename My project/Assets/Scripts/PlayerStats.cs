using System;
using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    [Header("Health & Lives")]
    public int maxHP = 100;
    public int currentHP = 100;
    public int lives = 1;
    public int collisionDamage = 50;
    public float invincibilityDuration = 1.5f;

    [Header("Active Shield")]
    public int activeShieldIndex = -1;
    public int blueShieldCharges = 0;
    public int maxBlueShieldCharges = 10;

    private float invincibleTimer = 0f;

    public event Action OnStatsChanged;

    void Awake()
    {
        Instance = this;
        currentHP = maxHP;
        lives = 1;
        invincibleTimer = 0f;
    }

    void Start()
    {
        if (SkinManager.Instance != null)
        {
            int selected = SkinManager.Instance.GetSelectedSkin();
            if (selected >= 0)
            {
                ApplyShieldEffect(selected, false);
            }
        }
        NotifyChanged();
    }

    void Update()
    {
        if (invincibleTimer > 0f)
        {
            invincibleTimer -= Time.deltaTime;
        }
    }

    public bool IsInvincible()
    {
        return invincibleTimer > 0f;
    }

    public void ApplyShieldEffect(int skinIndex, bool triggerInstantBonus)
    {
        activeShieldIndex = skinIndex;

        if (skinIndex == 0)
        {
            currentHP = maxHP;
        }
        else if (skinIndex == 1)
        {
            blueShieldCharges = maxBlueShieldCharges;
        }
        else if (skinIndex == 2 && triggerInstantBonus)
        {
            lives += 5;
        }
        else if (skinIndex == 3 && triggerInstantBonus)
        {
            lives += 1;
        }

        CharacterVisual visual = GetComponent<CharacterVisual>();
        if (visual != null)
        {
            visual.SetShieldColor(skinIndex);
        }

        NotifyChanged();
    }

    public bool TryAbsorbObstacleWithBlueShield()
    {
        if (activeShieldIndex == 1 && blueShieldCharges > 0)
        {
            blueShieldCharges--;
            if (blueShieldCharges <= 0)
            {
                activeShieldIndex = -1;
                CharacterVisual visual = GetComponent<CharacterVisual>();
                if (visual != null)
                {
                    visual.SetShieldColor(-1);
                }
            }
            NotifyChanged();
            return true;
        }
        return false;
    }

    public bool TakeObstacleDamage()
    {
        if (invincibleTimer > 0f)
        {
            return false;
        }

        currentHP -= collisionDamage;
        if (currentHP > 0)
        {
            invincibleTimer = invincibilityDuration;
            NotifyChanged();
            return false;
        }

        lives--;
        if (lives > 0)
        {
            currentHP = maxHP;
            invincibleTimer = invincibilityDuration + 0.5f;
            NotifyChanged();
            return false;
        }

        currentHP = 0;
        lives = 0;
        NotifyChanged();
        return true;
    }

    public string GetShieldStatusText()
    {
        if (activeShieldIndex == 0) return "Shield: Red (Full HP)";
        if (activeShieldIndex == 1) return "Shield: Blue (" + blueShieldCharges + "/" + maxBlueShieldCharges + ")";
        if (activeShieldIndex == 2) return "Shield: Orange (+5 Lives)";
        if (activeShieldIndex == 3) return "Shield: Green (+1 Life)";
        return "Shield: None";
    }

    public void NotifyChanged()
    {
        OnStatsChanged?.Invoke();
    }
}
