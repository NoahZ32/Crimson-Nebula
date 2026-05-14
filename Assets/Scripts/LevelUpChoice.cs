/// <summary>
/// A single selectable option shown on the level-up choice screen.
/// Represents either an upgrade to an equipped weapon or an offer to unlock a new weapon.
/// </summary>
public class LevelUpChoice
{
    /// <summary>Small label shown above the card — weapon name (e.g. "Blaster Pistol") or "NEW WEAPON".</summary>
    public string weaponContext;

    public string displayName;
    public string description;
    public string bonusLabel;

    /// <summary>True for weapon unlock choices — used to visually distinguish the card.</summary>
    public bool isNewWeapon;

    /// <summary>Executed when the player selects this choice.</summary>
    public System.Action apply;
}
