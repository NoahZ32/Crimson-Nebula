using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// SoundEvent enum
// Every game sound is identified by one of these values.
// Add new entries here when you add new events; then add a matching field
// to SoundEventBank and a case to SoundEventBank.GetGroup().
// ─────────────────────────────────────────────────────────────────────────────
public enum SoundEvent
{
    // Player
    PlayerFootstep,
    PlayerHit,
    PlayerDeath,
    PlayerHeartbeat,

    // Weapons — fire
    BlasterFire,
    ScatterBlasterFire,
    PlasmaCannonFire,
    MissileFire,
    IonBladeSwing,
    IonBladeHit,
    BoomerangThrow,
    BoomerangReturn,

    // Weapons — impact
    PlasmaExplode,
    MissileExplode,
    ProjectileImpact,

    // Enemies — generic
    EnemyHit,
    EnemyDeath,
    EnemyAttack,

    // Enemies — flyer
    FlyerHum,
    FlyerAlert,
    FlyerHit,
    FlyerDeath,
    FlyerShoot,

    // World
    ChestOpen,
    ChestDeny,
    ItemPickup,
    LevelUp,

    // UI
    UIClick,
    UIHover,
    UIConfirm,
    UIDeny,

    // Music
    MusicSpace,
    MusicGround,
}

/// <summary>
/// Central audio manager for Crimson Nebula.
///
/// USAGE
///   2-D (non-positional):   SoundManager.Play(SoundEvent.BlasterFire);
///   3-D (world position):   SoundManager.PlayAt(SoundEvent.PlasmaExplode, hitPos);
///   Loop on a GO:           SoundManager.PlayLoopOn(SoundEvent.FlyerHum, flyerGO);
///   Low-health heartbeat:   SoundManager.StartHeartbeat() / StopHeartbeat();
///
/// All calls are safe no-ops when the bank has no clips assigned for an event,
/// so you can wire everything up before populating the ScriptableObject.
///
/// SWAPPING SOUNDS
///   Open the SoundEventBank asset, expand the event you want to change, and
///   drag in different clips. No code changes needed.
///
/// PAUSE BEHAVIOUR
///   Calls that set isUiSound = false are silenced while GroundPauseHUD.IsAnyMenuOpen
///   is true. UI calls always play regardless (needed for the menu itself).
/// </summary>
public class SoundManager : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────────────────
    // Singleton
    // ─────────────────────────────────────────────────────────────────────────

    public static SoundManager Instance { get; private set; }

    // ─────────────────────────────────────────────────────────────────────────
    // Inspector
    // ─────────────────────────────────────────────────────────────────────────

    [Tooltip("The ScriptableObject that maps every SoundEvent to one or more audio clips. " +
             "Assign via WorldSpawner — this is set at runtime.")]
    [SerializeField] private SoundEventBank _bank;

    [Tooltip("How many simultaneous one-shot SFX can play at once. " +
             "If all slots are busy, the oldest sound is stolen.")]
    [SerializeField] private int sfxPoolSize = 14;

    [Tooltip("3-D sound: distance at which volume starts falling off.")]
    [SerializeField] private float sfx3DMinDistance = 4f;

    [Tooltip("3-D sound: distance at which volume reaches zero.")]
    [SerializeField] private float sfx3DMaxDistance = 60f;

    [Range(0f, 1f), Tooltip("Global volume multiplier applied to every sound. " +
                             "Reduces all sounds proportionally without touching individual clip groups.")]
    [SerializeField] private float masterVolume = 0.7f;

    // ─────────────────────────────────────────────────────────────────────────
    // Private state
    // ─────────────────────────────────────────────────────────────────────────

    private AudioSource[] _sfxPool;
    private int           _sfxPoolHead;   // next slot to try for round-robin

    private AudioSource   _heartbeatSource;
    private AudioSource   _musicSource;
    private int           _musicTrackIndex;
    private Coroutine     _musicCoroutine;
    private SoundEvent    _currentMusicEvent;

    // Tracks the last clip index played per event to avoid consecutive repeats.
    private readonly Dictionary<SoundEvent, int> _lastIndex = new Dictionary<SoundEvent, int>();

    // ─────────────────────────────────────────────────────────────────────────
    // Unity
    // ─────────────────────────────────────────────────────────────────────────

    // Ensures SoundManager exists before any scene code runs,
    // so PlayMusic/Play calls from RuntimeInitializeOnLoadMethod callbacks never hit a null Instance.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void AutoCreate()
    {
        if (Instance != null) return;
        var go = new GameObject("SoundManager");
        go.AddComponent<SoundManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildPool();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void BuildPool()
    {
        _sfxPool = new AudioSource[sfxPoolSize];
        for (int i = 0; i < sfxPoolSize; i++)
        {
            _sfxPool[i]              = gameObject.AddComponent<AudioSource>();
            _sfxPool[i].playOnAwake  = false;
            _sfxPool[i].spatialBlend = 0f;  // 2-D by default; overridden for 3-D calls
        }

        _heartbeatSource              = gameObject.AddComponent<AudioSource>();
        _heartbeatSource.playOnAwake  = false;
        _heartbeatSource.loop         = true;
        _heartbeatSource.spatialBlend = 0f;

        _musicSource              = gameObject.AddComponent<AudioSource>();
        _musicSource.playOnAwake  = false;
        _musicSource.loop         = false;   // coroutine advances tracks manually
        _musicSource.spatialBlend = 0f;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Bank injection (called by WorldSpawner)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Assigns the clip bank. Called by WorldSpawner.SpawnAll().</summary>
    public void SetBank(SoundEventBank bank)
    {
        _bank = bank;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API — 2-D (non-positional)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Play a 2-D (non-positional) sound.
    /// Set <paramref name="isUiSound"/> = true for menu/HUD sounds that should
    /// play even when the game is paused.
    /// </summary>
    public static void Play(SoundEvent evt, bool isUiSound = false)
    {
        if (Instance == null) return;
        if (!isUiSound && GroundPauseHUD.IsAnyMenuOpen) return;
        if (Instance._bank == null) return;

        SoundClipGroup group = Instance._bank.GetGroup(evt);
        if (!HasClips(group)) return;

        AudioClip   clip   = Instance.PickClip(evt, group);
        AudioSource source = Instance.GetFreeSource();

        source.spatialBlend = 0f;
        source.volume       = group.volume * Instance.masterVolume * GetMixScale(evt);
        source.pitch        = Random.Range(group.pitchMin, group.pitchMax);
        source.PlayOneShot(clip);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API — 3-D (world-space positional)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Play a 3-D positional sound at a world position.
    /// Creates a temporary GameObject that is destroyed after the clip ends.
    /// </summary>
    public static void PlayAt(SoundEvent evt, Vector3 position)
    {
        if (Instance == null) return;
        if (GroundPauseHUD.IsAnyMenuOpen) return;
        if (Instance._bank == null) return;

        SoundClipGroup group = Instance._bank.GetGroup(evt);
        if (!HasClips(group)) return;

        AudioClip clip = Instance.PickClip(evt, group);

        // Spawn a temporary GO for proper 3-D audio rolloff + pitch control.
        GameObject tempGO = new GameObject($"SFX_{evt}");
        tempGO.transform.position = position;

        AudioSource src = tempGO.AddComponent<AudioSource>();
        src.clip         = clip;
        src.volume       = group.volume * Instance.masterVolume * GetMixScale(evt);
        src.pitch        = Random.Range(group.pitchMin, group.pitchMax);
        src.spatialBlend = 1f;
        src.rolloffMode  = AudioRolloffMode.Linear;
        src.minDistance  = Instance.sfx3DMinDistance;
        src.maxDistance  = Instance.sfx3DMaxDistance;
        src.Play();

        // Destroy after the clip finishes (compensate for pitch-stretched duration).
        Instance.StartCoroutine(Instance.DestroyAfterClip(tempGO, clip.length / src.pitch));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API — Looping sound on a specific GameObject
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Attach a looping 3-D sound to <paramref name="target"/> and start it.
    /// Returns the AudioSource so the caller can stop or destroy it.
    /// The source is cleaned up automatically when target is destroyed.
    /// </summary>
    public static AudioSource PlayLoopOn(SoundEvent evt, GameObject target)
    {
        if (Instance == null || Instance._bank == null) return null;

        SoundClipGroup group = Instance._bank.GetGroup(evt);
        if (!HasClips(group)) return null;

        AudioClip clip = Instance.PickClip(evt, group);

        AudioSource src  = target.AddComponent<AudioSource>();
        src.clip         = clip;
        src.volume       = group.volume * Instance.masterVolume * GetMixScale(evt);
        src.pitch        = Random.Range(group.pitchMin, group.pitchMax);
        src.loop         = true;
        src.spatialBlend = 1f;
        src.rolloffMode  = AudioRolloffMode.Linear;
        src.minDistance  = Instance.sfx3DMinDistance;
        src.maxDistance  = Instance.sfx3DMaxDistance;
        src.Play();
        return src;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API — Heartbeat (low-health loop)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Start the heartbeat loop. No-op if already playing.</summary>
    public static void StartHeartbeat()
    {
        if (Instance == null || Instance._bank == null) return;

        SoundClipGroup group = Instance._bank.GetGroup(SoundEvent.PlayerHeartbeat);
        if (!HasClips(group)) return;
        if (Instance._heartbeatSource.isPlaying) return;

        AudioClip clip = Instance.PickClip(SoundEvent.PlayerHeartbeat, group);
        Instance._heartbeatSource.clip   = clip;
        Instance._heartbeatSource.volume = group.volume * Instance.masterVolume * GetMixScale(SoundEvent.PlayerHeartbeat);
        Instance._heartbeatSource.pitch  = 1f;
        Instance._heartbeatSource.Play();
    }

    /// <summary>Stop the heartbeat loop.</summary>
    public static void StopHeartbeat()
    {
        if (Instance != null) Instance._heartbeatSource.Stop();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API — Music (round-robin playlist)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Start the music playlist for the given event (MusicSpace or MusicGround).
    /// Tracks play in order and loop back to the first. If the same event is already
    /// playing, this is a no-op so scene reloads don't restart mid-track.
    /// </summary>
    public static void PlayMusic(SoundEvent evt)
    {
        if (Instance == null) return;

        // Bank may not be set yet if WorldSpawner hasn't run (e.g. starting in DemoScene).
        // Check GameAssets first (bundled in DemoScene), then scan loaded objects.
        if (Instance._bank == null && GameAssets.Instance != null)
            Instance._bank = GameAssets.Instance.soundEventBank;

        if (Instance._bank == null)
        {
            var banks = Resources.FindObjectsOfTypeAll<SoundEventBank>();
            if (banks.Length > 0) Instance._bank = banks[0];
        }

        if (Instance._bank == null)
        {
            Debug.LogWarning("[SoundManager] PlayMusic: no SoundEventBank found — " +
                             "assign it to GameAssets in DemoScene.");
            return;
        }

        if (Instance._currentMusicEvent == evt && Instance._musicSource.isPlaying) return;

        SoundClipGroup group = Instance._bank.GetGroup(evt);
        if (!HasClips(group)) return;

        Instance._currentMusicEvent = evt;
        Instance._musicTrackIndex   = 0;

        if (Instance._musicCoroutine != null)
            Instance.StopCoroutine(Instance._musicCoroutine);

        Instance._musicCoroutine = Instance.StartCoroutine(
            Instance.MusicPlaylistCoroutine(group));
    }

    /// <summary>Stop the current music track immediately.</summary>
    public static void StopMusic()
    {
        if (Instance == null) return;
        if (Instance._musicCoroutine != null)
        {
            Instance.StopCoroutine(Instance._musicCoroutine);
            Instance._musicCoroutine = null;
        }
        Instance._musicSource.Stop();
        Instance._currentMusicEvent = default;
    }

    private IEnumerator MusicPlaylistCoroutine(SoundClipGroup group)
    {
        while (true)
        {
            AudioClip clip = group.clips[_musicTrackIndex % group.clips.Length];
            _musicSource.clip   = clip;
            _musicSource.volume = group.volume * masterVolume * 0.55f;
            _musicSource.pitch  = 1f;
            _musicSource.Play();

            yield return new WaitForSeconds(clip.length + 0.1f);

            _musicTrackIndex++;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Per-event mix table
    // Multiplied on top of group.volume * masterVolume.
    // Ceiling is 1.0 — no event is ever louder than its current level.
    //
    // Rationale:
    //   0.25–0.45  Sounds that fire constantly (footsteps, hit ticks, hum loops).
    //              They should form a texture, not compete with event sounds.
    //   0.55–0.75  Frequent but not continuous (weapon fire, attacks, swings).
    //   0.80–0.90  Punctuation sounds (explosions, deaths, chest interactions).
    //   1.00       Critical one-per-event audio (player hurt, death, level up).
    // ─────────────────────────────────────────────────────────────────────────

    private static float GetMixScale(SoundEvent evt)
    {
        switch (evt)
        {
            // ── Player ───────────────────────────────────────────────────────
            case SoundEvent.PlayerFootstep:     return 0.38f;  // fires ~100×/min while moving
            case SoundEvent.PlayerHit:          return 1.00f;  // critical feedback
            case SoundEvent.PlayerDeath:        return 1.00f;  // rare & important
            case SoundEvent.PlayerHeartbeat:    return 0.60f;  // looping ambience

            // ── Weapons — fire ───────────────────────────────────────────────
            case SoundEvent.BlasterFire:        return 0.72f;  // most-fired weapon
            case SoundEvent.ScatterBlasterFire: return 0.70f;  // burst — 3 shots per trigger
            case SoundEvent.PlasmaCannonFire:   return 0.82f;  // slow rate, each shot matters
            case SoundEvent.MissileFire:        return 0.78f;
            case SoundEvent.IonBladeSwing:      return 0.52f;  // melee miss — low priority
            case SoundEvent.IonBladeHit:        return 0.80f;  // melee contact — satisfying
            case SoundEvent.BoomerangThrow:     return 0.68f;
            case SoundEvent.BoomerangReturn:    return 0.62f;

            // ── Weapons — impact ─────────────────────────────────────────────
            case SoundEvent.PlasmaExplode:      return 0.85f;  // big moment, let it land
            case SoundEvent.MissileExplode:     return 0.85f;
            case SoundEvent.ProjectileImpact:   return 0.42f;  // every bolt that hits — very dense

            // ── Enemies — generic ────────────────────────────────────────────
            case SoundEvent.EnemyHit:           return 0.42f;  // fires on every damage event
            case SoundEvent.EnemyDeath:         return 0.72f;
            case SoundEvent.EnemyAttack:        return 0.58f;  // melee tick, fires frequently

            // ── Enemies — flyer ──────────────────────────────────────────────
            case SoundEvent.FlyerHum:           return 0.22f;  // constant loop — far background
            case SoundEvent.FlyerAlert:         return 0.65f;
            case SoundEvent.FlyerHit:           return 0.40f;  // same density concern as EnemyHit
            case SoundEvent.FlyerDeath:         return 0.68f;
            case SoundEvent.FlyerShoot:         return 0.52f;  // fires each orbit volley

            // ── World ────────────────────────────────────────────────────────
            case SoundEvent.ChestOpen:          return 0.82f;
            case SoundEvent.ChestDeny:          return 0.62f;
            case SoundEvent.ItemPickup:         return 0.72f;
            case SoundEvent.LevelUp:            return 1.00f;  // rare & important

            // ── UI ───────────────────────────────────────────────────────────
            case SoundEvent.UIClick:            return 0.52f;
            case SoundEvent.UIHover:            return 0.32f;  // fires on every mouse-over
            case SoundEvent.UIConfirm:          return 0.72f;
            case SoundEvent.UIDeny:             return 0.58f;

            default: return 1.00f;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private helpers
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Pick a random clip from the group, avoiding the same index as last time.
    /// </summary>
    private AudioClip PickClip(SoundEvent evt, SoundClipGroup group)
    {
        if (group.clips.Length == 1) return group.clips[0];

        int last = _lastIndex.TryGetValue(evt, out int l) ? l : -1;
        int idx;
        int attempts = 0;
        do
        {
            idx = Random.Range(0, group.clips.Length);
            attempts++;
        }
        while (idx == last && group.clips.Length > 1 && attempts < 8);

        _lastIndex[evt] = idx;
        return group.clips[idx];
    }

    /// <summary>
    /// Return a free AudioSource from the pool.
    /// If all sources are busy, steal the one at the current head (oldest).
    /// </summary>
    private AudioSource GetFreeSource()
    {
        for (int i = 0; i < _sfxPool.Length; i++)
        {
            int idx = (_sfxPoolHead + i) % _sfxPool.Length;
            if (!_sfxPool[idx].isPlaying)
            {
                _sfxPoolHead = (idx + 1) % _sfxPool.Length;
                return _sfxPool[idx];
            }
        }

        // All busy — steal oldest
        AudioSource stolen = _sfxPool[_sfxPoolHead];
        stolen.Stop();
        _sfxPoolHead = (_sfxPoolHead + 1) % _sfxPool.Length;
        return stolen;
    }

    private static bool HasClips(SoundClipGroup group)
    {
        return group != null && group.clips != null && group.clips.Length > 0;
    }

    private IEnumerator DestroyAfterClip(GameObject go, float delay)
    {
        yield return new WaitForSeconds(delay + 0.05f);
        if (go != null) Destroy(go);
    }
}
