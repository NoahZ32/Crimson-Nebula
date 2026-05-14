using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Instant energy arc that sweeps through all enemies in a cone in front of the player.
/// No projectile travels — damage is applied immediately via OverlapSphere + angle check.
/// A brief flat disc flash visualises the swing.
///
/// Weapon-specific upgrades:
///   Honed Edge     — damage multiplier
///   Extended Reach — slash radius
///   Wide Sweep     — arc angle
///   Double Strike  — hits twice per activation (with a tiny stagger)
/// </summary>
public class IonBlade : WeaponBase
{
    [Tooltip("Reach of the arc in world units.")]
    public float slashRadius = 4.5f;

    [Tooltip("Total arc width in degrees. Enemies outside this half-angle are not hit.")]
    public float slashAngle = 120f;

    [Tooltip("How many times the blade swings per activation. Normally 1; set to 2 by Double Strike upgrade.")]
    public int strikeCount = 1;

    // Flash visual lifetime
    private const float FlashDuration = 0.12f;

    protected override void OnWeaponStart()
    {
        weaponName        = "Ion Blade";
        weaponDescription = "Instant energy arc sweeps through all enemies in front of you.";
        rateOfFire        = 1.8f;
        damage            = 1.2f;
    }

    protected override bool TryFire()
    {
        Vector3 forward = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;

        for (int s = 0; s < strikeCount; s++)
            PerformSlash(forward);

        SpawnFlash(forward);
        return true;
    }

    public override List<LevelUpChoice> GetUpgrades() => new List<LevelUpChoice>
    {
        new LevelUpChoice { weaponContext = weaponName, displayName = "Honed Edge",     description = "Blade cuts significantly deeper.",            bonusLabel = "+0.4 Dmg Mult",  apply = () => damage      += 0.4f },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Extended Reach",  description = "Arc sweeps further from the player.",         bonusLabel = "+1.5 Reach",     apply = () => slashRadius += 1.5f },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Wide Sweep",      description = "Broader arc — hits enemies to the sides.",    bonusLabel = "+20° Arc",       apply = () => slashAngle  += 20f  },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Double Strike",   description = "Swings twice per activation.",                bonusLabel = "x2 Strikes",     apply = () => strikeCount  = Mathf.Min(strikeCount + 1, 3) },
    };

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private void PerformSlash(Vector3 forward)
    {
        bool hitAnything = false;
        Collider[] cols = Physics.OverlapSphere(transform.position, slashRadius);
        foreach (Collider c in cols)
        {
            EnemyBase e = c.GetComponent<EnemyBase>();
            if (e == null) continue;

            Vector3 toEnemy = (e.transform.position - transform.position);
            toEnemy.y = 0f;
            if (toEnemy == Vector3.zero) continue;

            if (Vector3.Angle(forward, toEnemy.normalized) > slashAngle * 0.5f) continue;

            float dmg = CalcDamage();
            e.TakeDamage(dmg);
            DamagePopup.Create(e.transform.position + Vector3.up, Mathf.RoundToInt(dmg));
            hitAnything = true;
        }
        SoundManager.Play(hitAnything ? SoundEvent.IonBladeHit : SoundEvent.IonBladeSwing);
    }

    private void SpawnFlash(Vector3 forward)
    {
        // Flat wide cylinder centred just ahead of the player — visually reads as a melee arc
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        flash.name = "IonSlashFlash";

        float radius = slashRadius * projectileSize;
        flash.transform.position   = transform.position + forward * (radius * 0.5f) + Vector3.up * 0.8f;
        flash.transform.localScale = new Vector3(radius * 1.6f, 0.04f, radius * 1.6f);
        flash.transform.rotation   = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

        Destroy(flash.GetComponent<Collider>());

        // Schedule destruction FIRST — so a material-setup failure can never leave the flash permanent.
        Destroy(flash, FlashDuration);

        Renderer r = flash.GetComponent<Renderer>();
        if (r != null)
        {
            // Load the pre-built transparent material from Resources — runtime
            // keyword/blendstate setup is unreliable across URP build targets.
            Material src = Resources.Load<Material>("FlashMaterial");
            if (src != null)
            {
                r.material = new Material(src);
            }
            else
            {
                Material mat = GameAssets.CreatePrimitiveMaterial(new Color(0f, 0.9f, 1f));
                if (mat != null) r.material = mat;
            }
        }
    }
}
