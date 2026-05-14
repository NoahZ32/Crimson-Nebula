using UnityEngine;

/// <summary>
/// Central registry of all roguelike items.
/// Used by LevelUpChoiceUI (random picks) and ChestInteractable (weighted drops).
/// </summary>
public static class ItemDatabase
{
    public static readonly ItemData[] All = new ItemData[]
    {
        new ItemData { id = "iron_heart",     displayName = "Iron Heart",       description = "Reinforced plating boosts survivability.",         statName = "health",      bonus = 25f,   weight = 30 },
        new ItemData { id = "adrenaline",     displayName = "Adrenaline Surge", description = "A potent dose that keeps you alive longer.",       statName = "health",      bonus = 40f,   weight = 15 },
        new ItemData { id = "combat_stims",   displayName = "Combat Stims",     description = "Enhanced reflexes — you move faster.",             statName = "speed",       bonus = 1.5f,  weight = 25 },
        new ItemData { id = "serrated_edge",  displayName = "Serrated Edge",    description = "Sharper rounds tear through armour.",              statName = "damage",      bonus = 5f,    weight = 25 },
        new ItemData { id = "warhead_rounds", displayName = "Warhead Rounds",   description = "High-explosive bolts hit significantly harder.",   statName = "damage",      bonus = 10f,   weight = 12 },
        new ItemData { id = "quick_draw",     displayName = "Quick Draw",       description = "Faster trigger finger — more shots per second.",   statName = "attackspeed", bonus = 0.20f, weight = 20 },
        new ItemData { id = "overclock",      displayName = "Overclock",        description = "Weapon systems pushed beyond rated limits.",       statName = "attackspeed", bonus = 0.35f, weight = 10 },
        new ItemData { id = "stim_pack",    displayName = "Stim Pack",       description = "Emergency recovery — immediately restores HP.",    statName = "health",   bonus = 35f,   weight = 20 },
        new ItemData { id = "ext_barrel",  displayName = "Extended Barrel", description = "Targeting systems extended — Blaster range +50%.", statName = "range",    bonus = 0.5f,  weight = 15 },
        new ItemData { id = "nano_med",    displayName = "Repair Nanites",  description = "Microscopic drones repair hull plating over time.", statName = "regen",    bonus = 2f,    weight = 14 },
        new ItemData { id = "lucky_token", displayName = "Lucky Token",     description = "A worn coin — sometimes the stars align.",          statName = "nextfree", bonus = 0.10f, weight = 8  },
    };

    /// <summary>
    /// Returns <paramref name="count"/> distinct items chosen uniformly at random.
    /// Used by the level-up choice UI — every item in the pool has equal probability.
    /// </summary>
    public static ItemData[] GetRandomChoices(int count)
    {
        count = Mathf.Min(count, All.Length);

        // Fisher-Yates shuffle on a shallow copy
        ItemData[] pool = (ItemData[])All.Clone();
        for (int i = pool.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        ItemData[] result = new ItemData[count];
        System.Array.Copy(pool, result, count);
        return result;
    }

    /// <summary>
    /// Rolls one item using each ItemData's weight field.
    /// Used by chest loot drops — rarer items have lower weight values.
    /// </summary>
    public static ItemData RollChestItem()
    {
        int totalWeight = 0;
        foreach (ItemData item in All) totalWeight += item.weight;

        int roll       = Random.Range(0, totalWeight);
        int cumulative = 0;
        foreach (ItemData item in All)
        {
            cumulative += item.weight;
            if (roll < cumulative) return item;
        }
        return All[All.Length - 1];
    }
}
