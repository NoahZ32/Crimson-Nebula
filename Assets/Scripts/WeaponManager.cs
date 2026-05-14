using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages the player's 5 weapon slots and builds the level-up choice pool.
///
/// Slot 0 is always the BlasterPistol (set by WorldSpawner via Init()).
/// Slots 1-4 are filled with new weapons chosen during level-up.
///
/// GetChoices(n):
///   - While empty slots exist: pool = all equipped weapon upgrades + new weapon offers.
///   - When all slots are full: pool = only upgrade options from equipped weapons.
///   The pool is shuffled and the first n entries are returned.
/// </summary>
public class WeaponManager : MonoBehaviour
{
    public const int SlotCount = 5;

    private WeaponBase[]      _slots = new WeaponBase[SlotCount];
    private GroundPlayerStats _stats;
    private int               _filledSlots;

    public bool AllSlotsFilled => _filledSlots >= SlotCount;

    // -------------------------------------------------------------------------
    // Slot info for HUD rendering
    // -------------------------------------------------------------------------

    public struct WeaponSlotInfo
    {
        public bool   filled;
        public string abbreviation;
        public string weaponName;
        public Color  color;
    }

    /// <summary>
    /// Returns display info for all 5 slots.
    /// Abbreviation uses the first letter of the weapon name; if two equipped weapons
    /// share a first letter, both use their first two letters instead.
    /// </summary>
    public WeaponSlotInfo[] GetSlotInfo()
    {
        // Collect first chars of filled slots to detect duplicates
        char[] firstChars = new char[SlotCount];
        for (int i = 0; i < SlotCount; i++)
            firstChars[i] = _slots[i] != null && _slots[i].weaponName.Length > 0
                ? char.ToUpper(_slots[i].weaponName[0]) : '\0';

        WeaponSlotInfo[] info = new WeaponSlotInfo[SlotCount];
        for (int i = 0; i < SlotCount; i++)
        {
            if (_slots[i] == null) { info[i] = new WeaponSlotInfo { filled = false }; continue; }

            // Dupe check
            bool isDupe = false;
            for (int j = 0; j < SlotCount; j++)
            {
                if (j == i || _slots[j] == null) continue;
                if (firstChars[j] == firstChars[i]) { isDupe = true; break; }
            }

            string name = _slots[i].weaponName;
            string abbr = (isDupe && name.Length >= 2)
                ? name.Substring(0, 2).ToUpper()
                : (name.Length > 0 ? name[0].ToString().ToUpper() : "?");

            info[i] = new WeaponSlotInfo
            {
                filled       = true,
                abbreviation = abbr,
                weaponName   = name,
                color        = GetWeaponColor(_slots[i])
            };
        }
        return info;
    }

    private static Color GetWeaponColor(WeaponBase w)
    {
        if (w is BlasterPistol)  return new Color(0.2f, 0.65f, 1f);
        if (w is PlasmaCannon)   return new Color(0.1f, 0.9f,  0.45f);
        if (w is IonBlade)       return new Color(0f,   0.9f,  1f);
        if (w is ScatterBlaster) return new Color(1f,   0.5f,  0.1f);
        if (w is BoomerangDisc)  return new Color(1f,   0.85f, 0.1f);
        if (w is MissilePod)     return new Color(1f,   0.25f, 0.1f);
        return Color.white;
    }

    // -------------------------------------------------------------------------
    // Init (called by WorldSpawner)
    // -------------------------------------------------------------------------

    /// <summary>Binds the stats reference and registers the default BlasterPistol in slot 0.</summary>
    public void Init(GroundPlayerStats stats, BlasterPistol blaster)
    {
        _stats       = stats;
        _slots[0]    = blaster;
        _filledSlots = 1;
    }

    // -------------------------------------------------------------------------
    // Choice generation
    // -------------------------------------------------------------------------

    /// <summary>
    /// Builds a shuffled pool of level-up choices and returns the first <paramref name="count"/>.
    /// </summary>
    public List<LevelUpChoice> GetChoices(int count)
    {
        List<LevelUpChoice> pool = new List<LevelUpChoice>();

        // Upgrades from all equipped weapons
        for (int i = 0; i < SlotCount; i++)
        {
            if (_slots[i] == null) continue;
            pool.AddRange(_slots[i].GetUpgrades());
        }

        // New weapon offers (only if slots are available)
        if (!AllSlotsFilled)
            AddNewWeaponOffers(pool);

        // Fisher-Yates shuffle
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        int take = Mathf.Min(count, pool.Count);
        return pool.GetRange(0, take);
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private void AddNewWeaponOffers(List<LevelUpChoice> pool)
    {
        if (GetComponent<PlasmaCannon>() == null)
            pool.Add(NewWeaponOffer<PlasmaCannon>(
                "Plasma Cannon",
                "Slow-moving orb detonates on impact — devastating area damage.",
                "Unlock Weapon"));

        if (GetComponent<IonBlade>() == null)
            pool.Add(NewWeaponOffer<IonBlade>(
                "Ion Blade",
                "Instant energy arc sweeps through all enemies in front of you.",
                "Unlock Weapon"));

        if (GetComponent<ScatterBlaster>() == null)
            pool.Add(NewWeaponOffer<ScatterBlaster>(
                "Scatter Blaster",
                "Fires a burst of bolts in a wide cone. Deadly at close range.",
                "Unlock Weapon"));

        if (GetComponent<BoomerangDisc>() == null)
            pool.Add(NewWeaponOffer<BoomerangDisc>(
                "Boomerang Disc",
                "Spinning disc travels out and returns, hitting enemies on both passes.",
                "Unlock Weapon"));

        if (GetComponent<MissilePod>() == null)
            pool.Add(NewWeaponOffer<MissilePod>(
                "Missile Pod",
                "Fires a simultaneous salvo of homing micro-missiles.",
                "Unlock Weapon"));
    }

    private LevelUpChoice NewWeaponOffer<T>(string name, string desc, string bonus)
        where T : WeaponBase
    {
        return new LevelUpChoice
        {
            weaponContext = "NEW WEAPON",
            displayName   = name,
            description   = desc,
            bonusLabel    = bonus,
            isNewWeapon   = true,
            apply         = () => EquipWeapon<T>()
        };
    }

    /// <summary>Debug-only: equip a weapon by type if not already equipped and a slot is available.</summary>
    public void DebugEquipWeapon<T>() where T : WeaponBase
    {
        if (GetComponent<T>() != null || AllSlotsFilled) return;
        EquipWeapon<T>();
    }

    private void EquipWeapon<T>() where T : WeaponBase
    {
        for (int i = 1; i < SlotCount; i++)
        {
            if (_slots[i] != null) continue;

            T weapon = gameObject.AddComponent<T>();
            weapon.Init(_stats);
            _slots[i] = weapon;
            _filledSlots++;

            Debug.Log($"[WeaponManager] Equipped {typeof(T).Name} in slot {i}. ({_filledSlots}/{SlotCount} slots filled)");
            return;
        }
        Debug.LogWarning("[WeaponManager] EquipWeapon called but no empty slot found.");
    }
}
