using System;
using UnityEngine;

public class PlayerExperience : MonoBehaviour
{
    [Header("Experience & Level")]
    public int currentXP = 0;
    public int level = 1;
    public int xpToNextLevel = 100;
    public float xpGrowthFactor = 1.25f;

    [Header("Magnet Settings")]
    public float pickupRange = 3.5f;

    public event Action<int, int> OnXPChanged;
    public event Action<int> OnLevelUp;

    void Start()
    {
        OnXPChanged?.Invoke(currentXP, xpToNextLevel);
    }

    public void AddXP(int amount)
    {
        if (amount <= 0) return;
        if (GameManager.Instance != null && GameManager.Instance.isGameOver) return;

        currentXP += amount;

        while (currentXP >= xpToNextLevel)
        {
            currentXP -= xpToNextLevel;
            level++;
            xpToNextLevel = Mathf.Max(1, Mathf.RoundToInt(xpToNextLevel * xpGrowthFactor));
            OnLevelUp?.Invoke(level);
        }

        OnXPChanged?.Invoke(currentXP, xpToNextLevel);
    }
}
