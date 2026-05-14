using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fires slow-moving plasma orbs that detonate on impact, dealing AoE damage.
/// Low fire rate, high burst — excels against grouped enemies.
///
/// Weapon-specific upgrades:
///   Wider Blast  — splash radius
///   Overcharged  — damage multiplier
///   Rapid Plasma — fire rate
///   Twin Orb     — fires two orbs simultaneously (max 4)
/// </summary>
public class PlasmaCannon : WeaponBase
{
    [Tooltip("Radius of the plasma detonation in world units.")]
    public float splashRadius = 5f;

    protected override void OnWeaponStart()
    {
        weaponName        = "Plasma Cannon";
        weaponDescription = "Slow-moving orb that detonates on impact. Devastating AoE.";
        rateOfFire        = 0.2f;
        damage            = 2.2f;
    }

    protected override bool TryFire()
    {
        Vector3 origin = transform.position + Vector3.up * 1.4f;

        // Crosshair aim — same raycast technique as ScatterBlaster.
        Vector3 aimPoint;
        Camera cam = GetComponentInChildren<Camera>();
        if (cam == null) cam = Camera.main;

        if (cam != null)
        {
            Ray          screenRay = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit[] hits      = Physics.RaycastAll(screenRay, 500f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            aimPoint = screenRay.origin + screenRay.direction * 500f; // fallback
            foreach (RaycastHit h in hits)
            {
                if (h.collider.GetComponentInParent<GroundPlayerStats>() != null) continue;
                if (h.collider is TerrainCollider || h.collider.GetComponent<EnemyBase>() != null)
                {
                    aimPoint = h.point;
                    break;
                }
            }
        }
        else
        {
            aimPoint = origin + transform.forward * 500f;
        }

        Vector3 baseDir = (aimPoint - origin).normalized;

        for (int i = 0; i < projectileCount; i++)
        {
            // Spread orbs evenly in a horizontal fan if firing more than one
            float   angle = projectileCount > 1
                ? Mathf.Lerp(-18f, 18f, (float)i / (projectileCount - 1))
                : 0f;
            Vector3 dir   = Quaternion.Euler(0f, angle, 0f) * baseDir;
            PlasmaOrb.Spawn(origin, dir, CalcDamage(), splashRadius, projectileSize, projectileSpeed);
        }
        SoundManager.Play(SoundEvent.PlasmaCannonFire);
        return true;
    }

    public override List<LevelUpChoice> GetUpgrades() => new List<LevelUpChoice>
    {
        new LevelUpChoice { weaponContext = weaponName, displayName = "Wider Blast",  description = "Increases the detonation radius.",          bonusLabel = "+2 Splash Radius", apply = () => splashRadius    += 2f   },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Overcharged",  description = "Plasma orbs hit significantly harder.",     bonusLabel = "+0.5 Dmg Mult",    apply = () => damage          += 0.5f },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Rapid Plasma", description = "Fires plasma orbs more frequently.",        bonusLabel = "+0.1 Fire Rate",   apply = () => rateOfFire      += 0.1f },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Twin Orb",     description = "Fires two orbs simultaneously.",            bonusLabel = "+1 Orb",           apply = () => projectileCount  = Mathf.Min(projectileCount + 1, 4) },
    };
}
