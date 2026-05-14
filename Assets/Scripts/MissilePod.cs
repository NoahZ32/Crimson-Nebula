using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fires a simultaneous salvo of homing micro-missiles at nearby enemies.
/// Each missile independently locks onto a target; if there are fewer targets than
/// missiles, multiple missiles share targets.
/// Missiles are red-tinted and slightly larger than blaster bolts.
///
/// Weapon-specific upgrades:
///   Extra Missile — projectile count
///   Warhead       — damage multiplier
///   Lock-On Speed — missile homing turn rate
///   Rapid Reload  — fire rate
/// </summary>
public class MissilePod : WeaponBase
{
    [Tooltip("Max range in world units for target acquisition.")]
    public float targetRange = 40f;

    [Tooltip("Degrees per second missiles steer toward their target.")]
    public float homingTurnRate = 300f;

    private static readonly Color MissileColor = new Color(1f, 0.25f, 0.1f);

    protected override void OnWeaponStart()
    {
        weaponName        = "Missile Pod";
        weaponDescription = "Fires a salvo of homing micro-missiles at nearby enemies.";
        rateOfFire        = 0.5f;
        damage            = 0.9f;
        projectileCount   = 3;
        projectileSpeed   = 0.416f; // 20% slower again (cumulative -36% from original); missiles arc up before homing
    }

    protected override bool TryFire()
    {
        EnemyBase[] targets = FindNearbyEnemies();
        if (targets.Length == 0) return false;

        Vector3 baseOrigin = transform.position + Vector3.up * 1.2f;

        for (int i = 0; i < projectileCount; i++)
        {
            // Spread spawn points in a circle so missiles don't all stack on the same pixel
            float   spreadAngle  = projectileCount > 1 ? (360f / projectileCount) * i : 0f;
            Vector3 spreadOffset = Quaternion.Euler(0f, spreadAngle, 0f) * transform.right * 0.35f;
            Vector3 origin       = baseOrigin + spreadOffset;

            EnemyBase target = targets[i % targets.Length];
            SoundManager.Play(SoundEvent.MissileFire);
            PlayerProjectile.Spawn(
                origin, target, CalcDamage(),
                bounces:             0,
                sizeMultiplier:      projectileSize * 2.5f,
                speedMultiplier:     projectileSpeed,
                color:               MissileColor,
                homingTurnRate:      homingTurnRate,
                homingDelay:         0.15f,
                proximityFuseRadius: 3.5f);  // detonate on close approach — prevents overshoot loops
        }
        return true;
    }

    public override List<LevelUpChoice> GetUpgrades() => new List<LevelUpChoice>
    {
        new LevelUpChoice { weaponContext = weaponName, displayName = "Extra Missile",  description = "Fires one more missile per salvo.",          bonusLabel = "+1 Missile",       apply = () => projectileCount++ },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Warhead",        description = "Each missile carries a heavier payload.",     bonusLabel = "+0.3 Dmg Mult",    apply = () => damage          += 0.3f   },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Lock-On Speed",  description = "Missiles track targets more aggressively.",   bonusLabel = "+120° Turn Rate",  apply = () => homingTurnRate  += 120f   },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Rapid Reload",   description = "Shorter delay between salvos.",               bonusLabel = "+0.1 Fire Rate",   apply = () => rateOfFire      += 0.1f   },
    };

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private EnemyBase[] FindNearbyEnemies()
    {
        EnemyBase[]      all     = FindObjectsOfType<EnemyBase>();
        List<EnemyBase>  nearby  = new List<EnemyBase>();
        float            rangeSq = targetRange * targetRange;

        foreach (EnemyBase e in all)
        {
            if ((e.transform.position - transform.position).sqrMagnitude <= rangeSq)
                nearby.Add(e);
        }
        return nearby.ToArray();
    }
}
