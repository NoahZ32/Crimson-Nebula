using UnityEngine;

[System.Serializable]
public class PlayerStat
{
    public string statName;
    public float baseValue;
    public float currentValue;
    public float growthPerLevel;

    public PlayerStat(string name, float baseVal, float growth)
    {
        statName = name;
        baseValue = baseVal;
        currentValue = baseVal;
        growthPerLevel = growth;
    }

    public void LevelUp(int levels = 1)
    {
        currentValue += growthPerLevel * levels;
    }

    public void Reset()
    {
        currentValue = baseValue;
    }

    /// <summary>
    /// Apply a bonus to the current value (for items/powerups)
    /// </summary>
    public void ApplyBonus(float bonus)
    {
        currentValue += bonus;
    }

    /// <summary>
    /// Alias for growthPerLevel (for compatibility)
    /// </summary>
    public float bonusPerLevel => growthPerLevel;
}
