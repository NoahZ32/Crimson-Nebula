/// <summary>
/// Describes a single roguelike item — its display text and the stat it modifies.
/// Used by LevelUpChoiceUI (three random picks) and ChestInteractable (weighted loot roll).
/// </summary>
public class ItemData
{
    public string id;
    public string displayName;
    public string description;

    /// <summary>
    /// The stat to modify. Passed to GroundPlayerStats.ApplyItemBonus().
    /// Valid values: "health", "damage", "speed", "attackspeed", "bounces", "range"
    /// </summary>
    public string statName;

    /// <summary>Flat bonus applied to the stat.</summary>
    public float bonus;

    /// <summary>
    /// Relative weight for chest loot rolls.
    /// Higher weight = more common. Level-up picks always use equal probability.
    /// </summary>
    public int weight;

    /// <summary>Human-readable bonus string, e.g. "+25 Max HP" or "+1 Bounce(s)".</summary>
    public string BonusLabel
    {
        get
        {
            string sign = bonus >= 0 ? "+" : "";
            switch (statName)
            {
                case "health":      return $"{sign}{bonus:F0} Max HP";
                case "damage":      return $"{sign}{bonus:F0} Damage";
                case "speed":       return $"{sign}{bonus:F1} Move Speed";
                case "attackspeed": return $"{sign}{bonus:F2} Atk Speed";
                case "bounces":     return $"{sign}{(int)bonus} Bounce(s)";
                case "range":       return $"{sign}{bonus * 100f:F0}% Range";
                case "regen":       return $"{sign}{bonus:F0} HP/s Regen";
                case "nextfree":    return $"{sign}{bonus * 100f:F0}% Free Chest";
                default:            return $"{sign}{bonus}";
            }
        }
    }
}
