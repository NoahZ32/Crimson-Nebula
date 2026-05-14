using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Default weapon in slot 0 — auto-fires homing bolts at the nearest enemy with line-of-sight.
/// Extends WeaponBase; the cooldown loop, pause check, and crit logic are all inherited.
///
/// Weapon-specific upgrades (picked via level-up UI):
///   Hot Barrel       — fire rate
///   High Velocity    — projectile speed
///   Hollow Points    — damage multiplier
///   Critical Optics  — crit chance
///   Bouncing Bolts   — bolt bounces to next enemy after a hit
/// </summary>
public class BlasterPistol : WeaponBase
{
    // -------------------------------------------------------------------------
    // Inspector
    // -------------------------------------------------------------------------

    [Tooltip("Height above the player's pivot to spawn bolts from (roughly chest height).")]
    public float fireHeightOffset = 1.2f;

    [Tooltip("Base targeting range in units.")]
    public float baseRange = 35f;

    [Tooltip("Range multiplier. Items/upgrades that modify range set this. " +
             "Also reads rangeMultiplierBonus from GroundPlayerStats for chest-item bonuses.")]
    public float rangeMultiplier = 1f;

    [Tooltip("Projectile bounces granted by the Bouncing Bolts upgrade. " +
             "Each copy adds one additional chain target after a hit.")]
    public int bounces = 0;

    // -------------------------------------------------------------------------
    // WeaponBase overrides
    // -------------------------------------------------------------------------

    protected override void OnWeaponStart()
    {
        weaponName        = "Blaster Pistol";
        weaponDescription = "Auto-fires homing bolts at the nearest enemy with line of sight.";
        rateOfFire        = 1f;
        damage            = 1f;
    }

    protected override bool TryFire()
    {
        EnemyBase target = FindClosestEnemy();
        if (target == null) return false;

        Vector3 origin = transform.position + Vector3.up * fireHeightOffset;
        PlayerProjectile.Spawn(origin, target, CalcDamage(), bounces, projectileSize, projectileSpeed);
        SoundManager.Play(SoundEvent.BlasterFire);
        return true;
    }

    public override List<LevelUpChoice> GetUpgrades() => new List<LevelUpChoice>
    {
        new LevelUpChoice { weaponContext = weaponName, displayName = "Hot Barrel",      description = "Fires bolts 30% faster.",               bonusLabel = "+0.3 Fire Rate",   apply = () => rateOfFire  += 0.3f  },
        new LevelUpChoice { weaponContext = weaponName, displayName = "High Velocity",   description = "Bolts travel 60% faster.",              bonusLabel = "+60% Proj Speed",  apply = () => projectileSpeed += 0.6f },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Hollow Points",   description = "Each bolt hits harder.",                bonusLabel = "+0.3 Dmg Mult",    apply = () => damage      += 0.3f  },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Critical Optics", description = "+15% chance to deal double damage.",   bonusLabel = "+15% Crit Chance", apply = () => critChance  += 0.15f },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Bouncing Bolts",  description = "Bolt chains to the next enemy on hit.",bonusLabel = "+1 Bounce",        apply = () => bounces++            },
    };

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private EnemyBase FindClosestEnemy()
    {
        EnemyBase[] enemies       = FindObjectsOfType<EnemyBase>();
        EnemyBase   closest       = null;
        float       closestSqDist = float.MaxValue;
        Vector3     origin        = transform.position + Vector3.up * fireHeightOffset;

        float statRangeBonus   = _stats != null ? _stats.rangeMultiplierBonus : 0f;
        float effectiveRange   = baseRange * rangeMultiplier * (1f + statRangeBonus);
        float rangeSqThreshold = effectiveRange * effectiveRange;

        foreach (EnemyBase e in enemies)
        {
            float sqDist = (e.transform.position - transform.position).sqrMagnitude;
            if (sqDist > rangeSqThreshold) continue;
            if (!HasLineOfSight(origin, e)) continue;

            if (sqDist < closestSqDist)
            {
                closestSqDist = sqDist;
                closest       = e;
            }
        }

        return closest;
    }

    private bool HasLineOfSight(Vector3 origin, EnemyBase enemy)
    {
        Vector3 target = enemy.transform.position + Vector3.up;
        Vector3 dir    = target - origin;
        float   dist   = dir.magnitude;

        if (!Physics.Raycast(origin, dir / dist, out RaycastHit hit, dist))
            return true;

        return hit.collider.GetComponent<EnemyBase>() == enemy;
    }
}
