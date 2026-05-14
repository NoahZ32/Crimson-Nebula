using UnityEngine;

/// <summary>
/// A group of interchangeable audio clips for a single sound event.
/// Drag any number of clips into the array — the SoundManager picks one at random,
/// never repeating the same clip twice in a row.
/// Swap clips freely in the Inspector without touching any code.
/// </summary>
[System.Serializable]
public class SoundClipGroup
{
    [Tooltip("All clips for this event. One is chosen at random on each play, never repeating consecutively.")]
    public AudioClip[] clips;

    [Range(0f, 1f), Tooltip("Playback volume (0 = silent, 1 = full).")]
    public float volume = 1f;

    [Range(0.5f, 2f), Tooltip("Minimum random pitch applied each play.")]
    public float pitchMin = 0.92f;

    [Range(0.5f, 2f), Tooltip("Maximum random pitch applied each play.")]
    public float pitchMax = 1.08f;
}

/// <summary>
/// ScriptableObject that maps every game sound event to a swappable clip group.
///
/// Create one via: Assets → Create → Crimson Nebula → Sound Event Bank
/// Assign it to the WorldSpawner's "Sound Event Bank" field.
///
/// To swap a sound: expand the matching group in the Inspector and drag in new clips.
/// No code changes needed.
/// </summary>
[CreateAssetMenu(fileName = "SoundEventBank", menuName = "Crimson Nebula/Sound Event Bank")]
public class SoundEventBank : ScriptableObject
{
    // -------------------------------------------------------------------------
    // Player
    // -------------------------------------------------------------------------

    [Header("Player")]
    [Tooltip("Suggested: player/footsteps/dirt1-4.wav or grass1-4.wav")]
    public SoundClipGroup playerFootstep;

    [Tooltip("Suggested: player/pl_pain5-7.wav")]
    public SoundClipGroup playerHit;

    [Tooltip("Suggested: player/pl_fallpain1.wav")]
    public SoundClipGroup playerDeath;

    [Tooltip("Suggested: player/heartbeat1.wav  — loops while health is critical")]
    public SoundClipGroup playerHeartbeat;

    // -------------------------------------------------------------------------
    // Weapons — Fire
    // -------------------------------------------------------------------------

    [Header("Weapons — Fire")]
    [Tooltip("Suggested: weapons/pistol/pistol_fire2.wav")]
    public SoundClipGroup blasterFire;

    [Tooltip("Suggested: weapons/shotgun/shotgun_dbl_fire.wav or shotgun_fire6.wav")]
    public SoundClipGroup scatterBlasterFire;

    [Tooltip("Suggested: weapons/gauss/fire1.wav or weapons/cguard/charging.wav")]
    public SoundClipGroup plasmaCannonFire;

    [Tooltip("Suggested: weapons/rpg/rocketfire1.wav")]
    public SoundClipGroup missileFire;

    [Tooltip("Suggested: weapons/stunstick/stunstick_swing1-2.wav")]
    public SoundClipGroup ionBladeSwing;

    [Tooltip("Suggested: weapons/stunstick/alyx_stunner1.wav + stunstick_fleshhit1-2.wav")]
    public SoundClipGroup ionBladeHit;

    [Tooltip("Suggested: weapons/iceaxe/iceaxe_swing1.wav")]
    public SoundClipGroup boomerangThrow;

    [Tooltip("Played when a boomerang disc arrives back at the player")]
    public SoundClipGroup boomerangReturn;

    // -------------------------------------------------------------------------
    // Weapons — Impact / Explosion
    // -------------------------------------------------------------------------

    [Header("Weapons — Impact")]
    [Tooltip("Suggested: ambient/explosions/explode_1-9.wav (many variants!)")]
    public SoundClipGroup plasmaExplode;

    [Tooltip("Suggested: weapons/explode3-5.wav or weapons/mortar/mortar_explode1-3.wav")]
    public SoundClipGroup missileExplode;

    [Tooltip("Suggested: weapons/physcannon/energy_bounce1-2.wav  — blaster bolt impact")]
    public SoundClipGroup projectileImpact;

    // -------------------------------------------------------------------------
    // Enemies — Generic (GroundEnemy1 + GroundEnemy2)
    // -------------------------------------------------------------------------

    [Header("Enemies — Generic")]
    [Tooltip("Suggested: physics/flesh/flesh_impact_bullet1-5.wav")]
    public SoundClipGroup enemyHit;

    [Tooltip("Suggested: npc/headcrab/die1-2.wav")]
    public SoundClipGroup enemyDeath;

    [Tooltip("Suggested: npc/headcrab/attack1-3.wav  — melee / ranged fire")]
    public SoundClipGroup enemyAttack;

    // -------------------------------------------------------------------------
    // Enemies — Flyer
    // -------------------------------------------------------------------------

    [Header("Enemies — Flyer")]
    [Tooltip("Suggested: npc/scanner/cbot_fly_loop.wav  — looped on the flyer's GO")]
    public SoundClipGroup flyerHum;

    [Tooltip("Suggested: npc/scanner/scanner_alert1.wav")]
    public SoundClipGroup flyerAlert;

    [Tooltip("Suggested: npc/scanner/scanner_pain1-2.wav")]
    public SoundClipGroup flyerHit;

    [Tooltip("Suggested: npc/scanner/scanner_explode_crash2.wav")]
    public SoundClipGroup flyerDeath;

    [Tooltip("Suggested: npc/scanner/combat_scan1-5.wav")]
    public SoundClipGroup flyerShoot;

    // -------------------------------------------------------------------------
    // World / Interactables
    // -------------------------------------------------------------------------

    [Header("World")]
    [Tooltip("Suggested: items/ammocrate_open.wav")]
    public SoundClipGroup chestOpen;

    [Tooltip("Suggested: common/wpn_denyselect.wav  — played when player can't afford")]
    public SoundClipGroup chestDeny;

    [Tooltip("Suggested: items/battery_pickup.wav or items/ammo_pickup.wav")]
    public SoundClipGroup itemPickup;

    [Tooltip("Suggested: music/stingers/industrial_suspense1.wav")]
    public SoundClipGroup levelUp;

    // -------------------------------------------------------------------------
    // Music
    // -------------------------------------------------------------------------

    [Header("Music")]
    [Tooltip("Space scene background music. Add multiple tracks — played sequentially, round-robin.")]
    public SoundClipGroup musicSpace;

    [Tooltip("Planet surface background music. Add multiple tracks — played sequentially, round-robin.")]
    public SoundClipGroup musicGround;

    // -------------------------------------------------------------------------
    // UI
    // -------------------------------------------------------------------------

    [Header("UI")]
    [Tooltip("Suggested: ui/buttonclick.wav")]
    public SoundClipGroup uiClick;

    [Tooltip("Suggested: ui/buttonrollover.wav")]
    public SoundClipGroup uiHover;

    [Tooltip("Suggested: common/wpn_select.wav  — level-up card chosen")]
    public SoundClipGroup uiConfirm;

    [Tooltip("Suggested: common/wpn_denyselect.wav")]
    public SoundClipGroup uiDeny;

    // -------------------------------------------------------------------------
    // Lookup
    // -------------------------------------------------------------------------

    /// <summary>Returns the SoundClipGroup for a given event. Returns null if unrecognised.</summary>
    public SoundClipGroup GetGroup(SoundEvent evt)
    {
        switch (evt)
        {
            case SoundEvent.PlayerFootstep:      return playerFootstep;
            case SoundEvent.PlayerHit:           return playerHit;
            case SoundEvent.PlayerDeath:         return playerDeath;
            case SoundEvent.PlayerHeartbeat:     return playerHeartbeat;

            case SoundEvent.BlasterFire:         return blasterFire;
            case SoundEvent.ScatterBlasterFire:  return scatterBlasterFire;
            case SoundEvent.PlasmaCannonFire:    return plasmaCannonFire;
            case SoundEvent.MissileFire:         return missileFire;
            case SoundEvent.IonBladeSwing:       return ionBladeSwing;
            case SoundEvent.IonBladeHit:         return ionBladeHit;
            case SoundEvent.BoomerangThrow:      return boomerangThrow;
            case SoundEvent.BoomerangReturn:     return boomerangReturn;

            case SoundEvent.PlasmaExplode:       return plasmaExplode;
            case SoundEvent.MissileExplode:      return missileExplode;
            case SoundEvent.ProjectileImpact:    return projectileImpact;

            case SoundEvent.EnemyHit:            return enemyHit;
            case SoundEvent.EnemyDeath:          return enemyDeath;
            case SoundEvent.EnemyAttack:         return enemyAttack;

            case SoundEvent.FlyerHum:            return flyerHum;
            case SoundEvent.FlyerAlert:          return flyerAlert;
            case SoundEvent.FlyerHit:            return flyerHit;
            case SoundEvent.FlyerDeath:          return flyerDeath;
            case SoundEvent.FlyerShoot:          return flyerShoot;

            case SoundEvent.ChestOpen:           return chestOpen;
            case SoundEvent.ChestDeny:           return chestDeny;
            case SoundEvent.ItemPickup:          return itemPickup;
            case SoundEvent.LevelUp:             return levelUp;

            case SoundEvent.UIClick:             return uiClick;
            case SoundEvent.UIHover:             return uiHover;
            case SoundEvent.UIConfirm:           return uiConfirm;
            case SoundEvent.UIDeny:              return uiDeny;

            case SoundEvent.MusicSpace:          return musicSpace;
            case SoundEvent.MusicGround:         return musicGround;

            default: return null;
        }
    }
}
