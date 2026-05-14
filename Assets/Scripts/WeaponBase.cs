using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Abstract base class for all player weapons.
///
/// Handles the shared fire-rate cooldown loop (respecting pause state and player death)
/// and exposes hooks for weapon-specific fire logic and per-frame update logic.
///
/// Subclasses must implement:
///   TryFire()   — called when the cooldown has elapsed; return true if the weapon actually fired.
///   GetUpgrades() — returns all available upgrade choices for the level-up UI.
///
/// Optional overrides:
///   OnWeaponStart() — runs once after _stats is resolved (analogous to Start).
///   WeaponUpdate()  — runs every frame before the cooldown check (use for projectile movement, etc.).
/// </summary>
public abstract class WeaponBase : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Shared weapon stats (all upgradeable by the level-up system)
    // -------------------------------------------------------------------------

    [Header("Weapon Identity")]
    public string weaponName        = "Weapon";
    public string weaponDescription = "";

    [Header("Weapon Stats")]
    [Tooltip("Base shots per second. Multiplied by the global attackSpeed stat at runtime.")]
    public float rateOfFire      = 1f;

    [Tooltip("Damage multiplier on top of GroundPlayerStats.damage.")]
    public float damage          = 1f;

    [Tooltip("How many projectiles are spawned per shot.")]
    public int   projectileCount = 1;

    [Tooltip("Scale multiplier applied to projectile visuals.")]
    public float projectileSize  = 1f;

    [Tooltip("Speed multiplier passed to spawned projectiles.")]
    public float projectileSpeed = 1f;

    [Tooltip("0–1 probability of a critical hit.")]
    public float critChance      = 0f;

    [Tooltip("Damage multiplier applied on a critical hit.")]
    public float critMultiplier  = 2f;

    // -------------------------------------------------------------------------
    // Runtime
    // -------------------------------------------------------------------------

    protected GroundPlayerStats _stats;
    private   float             _nextFireTime;

    // -------------------------------------------------------------------------
    // Unity (sealed to enforce the hook pattern — subclasses use OnWeaponStart / WeaponUpdate)
    // -------------------------------------------------------------------------

    protected virtual void Start()
    {
        if (_stats == null)
            _stats = GetComponent<GroundPlayerStats>();
        OnWeaponStart();
    }

    protected virtual void Update()
    {
        WeaponUpdate();

        if (_stats == null || !_stats.IsAlive) return;
        if (GroundPauseHUD.IsAnyMenuOpen) return;
        if (Time.time < _nextFireTime) return;

        if (TryFire())
            _nextFireTime = Time.time + 1f / Mathf.Max(0.01f, rateOfFire * (_stats != null ? _stats.attackSpeed.currentValue : 1f));
    }

    // -------------------------------------------------------------------------
    // Abstract / virtual hooks
    // -------------------------------------------------------------------------

    /// <summary>One-time weapon setup after _stats is resolved. Runs in Start().</summary>
    protected virtual void OnWeaponStart() { }

    /// <summary>Per-frame logic called every Update regardless of cooldown (use for in-flight projectile management).</summary>
    protected virtual void WeaponUpdate() { }

    /// <summary>Called when the fire cooldown has elapsed. Return true to trigger the cooldown reset.</summary>
    protected abstract bool TryFire();

    /// <summary>Returns all upgrade choices for this weapon to be shown on the level-up screen.</summary>
    public abstract List<LevelUpChoice> GetUpgrades();

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Calculates final damage for one hit, applying the weapon's damage multiplier and a crit roll.
    /// </summary>
    protected float CalcDamage()
    {
        float base_dmg = (_stats != null ? _stats.damage.currentValue : 10f) * damage;
        if (Random.value < critChance) base_dmg *= critMultiplier;
        return base_dmg;
    }

    /// <summary>
    /// Called by WeaponManager immediately after AddComponent to bind the stats reference
    /// before Start() runs next frame.
    /// </summary>
    public void Init(GroundPlayerStats stats) => _stats = stats;

    /// <summary>Creates a coloured 1×1 Texture2D — shared visual utility matching other HUD scripts.</summary>
    protected static Texture2D MakeTex(Color color)
    {
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }
}
