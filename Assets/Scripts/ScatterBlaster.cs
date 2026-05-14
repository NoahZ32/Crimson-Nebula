using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fires a burst of ballistic bolts in a spread cone simultaneously.
/// High damage output at close range, falls off with distance. Shotgun feel.
/// Bolts are orange to visually distinguish them from the homing blue blaster.
///
/// Weapon-specific upgrades:
///   Extra Pellet  — projectile count
///   Heavy Shot    — damage multiplier
///   Tight Pattern — reduces spread angle (more accurate at range)
///   Rapid Scatter — fire rate
/// </summary>
public class ScatterBlaster : WeaponBase
{
    [Tooltip("Full spread angle of the shot cone in degrees (circular, like a shotgun).")]
    public float spreadAngle = 30f;

    private static readonly Color BoltColor = new Color(1f, 0.5f, 0.1f);

    protected override void OnWeaponStart()
    {
        weaponName        = "Scatter Blaster";
        weaponDescription = "Fires a burst of bolts in a wide cone. Deadly up close.";
        rateOfFire        = 0.7f;
        damage            = 0.7f;
        projectileCount   = 5;
    }

    protected override bool TryFire()
    {
        Vector3 origin = transform.position + Vector3.up * 1.2f;

        // Find the world point the crosshair is aimed at via a screen-center raycast.
        // Using RaycastAll lets us skip the player's own colliders cleanly.
        Vector3 aimPoint;
        // Use the camera attached to the player hierarchy directly.
        // Camera.main requires the "MainCamera" tag which may not be set on the prefab.
        Camera cam = GetComponentInChildren<Camera>();
        if (cam == null) cam = Camera.main;

        if (cam != null)
        {
            Ray           screenRay = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit[]  hits      = Physics.RaycastAll(screenRay, 500f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            aimPoint = screenRay.origin + screenRay.direction * 500f; // fallback
            foreach (RaycastHit h in hits)
            {
                // Skip the player's own colliders
                if (h.collider.GetComponentInParent<GroundPlayerStats>() != null) continue;
                // Only accept terrain surface or enemy hits — ignore all world props
                // (rocks, chests, boss spawner) so they can't deflect the crosshair aim.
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

        // Spread each pellet around the aim direction in a circular disc pattern.
        Vector3    baseDir  = (aimPoint - origin).normalized;
        Quaternion aimRot   = Quaternion.LookRotation(baseDir);
        float      halfTan  = Mathf.Tan(spreadAngle * 0.5f * Mathf.Deg2Rad);

        for (int i = 0; i < projectileCount; i++)
        {
            Vector2 disc = Random.insideUnitCircle * halfTan;
            Vector3 dir  = aimRot * new Vector3(disc.x, disc.y, 1f).normalized;
            PlayerProjectile.Spawn(origin, dir, CalcDamage(), 0, projectileSize, projectileSpeed, BoltColor);
        }
        SoundManager.Play(SoundEvent.ScatterBlasterFire);
        return true;
    }

    public override List<LevelUpChoice> GetUpgrades() => new List<LevelUpChoice>
    {
        new LevelUpChoice { weaponContext = weaponName, displayName = "Extra Pellet",  description = "Adds one more bolt to each burst.",         bonusLabel = "+1 Pellet",      apply = () => projectileCount++ },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Heavy Shot",    description = "Each pellet hits harder.",                  bonusLabel = "+0.25 Dmg Mult", apply = () => damage      += 0.25f },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Tight Pattern", description = "Tighter spread — more accurate at range.", bonusLabel = "-8° Spread",     apply = () => spreadAngle  = Mathf.Max(10f, spreadAngle - 8f) },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Rapid Scatter", description = "Fires bursts more frequently.",             bonusLabel = "+0.2 Fire Rate", apply = () => rateOfFire  += 0.2f  },
    };
}
