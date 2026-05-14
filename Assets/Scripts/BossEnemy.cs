using System;
using UnityEngine;

/// <summary>
/// Boss enemy for planet surface runs.
///
/// Behaviour — three-state cycle:
///   ORBIT  : circle-strafes around the player firing spread volleys.
///   BURST  : fires 12 projectiles outward in a full circle (transition state).
///   CHARGE : sprints straight at the player dealing melee contact damage.
///
/// State cycle:  ORBIT → BURST → CHARGE → BURST → ORBIT → (repeat)
///
/// On death fires the static <see cref="OnBossDied"/> event so PlanetExitZone
/// can unlock and let the player leave the planet.
/// </summary>
[RequireComponent(typeof(CapsuleCollider))]
public class BossEnemy : EnemyBase
{
    // -------------------------------------------------------------------------
    // Event
    // -------------------------------------------------------------------------

    /// <summary>Fired when the boss finishes initialising. GroundTestHUD subscribes to avoid polling.</summary>
    public static event Action<BossEnemy> OnBossSpawned;

    /// <summary>Fired exactly once when the boss dies. PlanetExitZone subscribes.</summary>
    public static event Action OnBossDied;

    /// <summary>Fired when Phase 1 health reaches zero and Phase 2 begins.</summary>
    public static event Action<BossEnemy> OnBossPhase2Started;

    // -------------------------------------------------------------------------
    // Inspector
    // -------------------------------------------------------------------------

    [Header("Boss — Orbit")]
    [Tooltip("Distance from the player the boss maintains during orbit.")]
    public float orbitRadius = 30f;
    [Tooltip("Degrees per second the boss orbits around the player.")]
    public float orbitSpeed  = 35f;
    [Tooltip("Movement speed toward orbit position (u/s).")]
    public float orbitMoveSpeed = 20f;

    [Header("Boss — Ranged Attack (Orbit)")]
    [Tooltip("Base projectile damage before time scaling.")]
    public float baseShotDamage        = 24f;
    [Tooltip("Fraction of base shot damage added per elapsed minute.")]
    public float shotDamageScalePerMin = 0.15f;
    [Tooltip("Seconds between spread volleys during orbit.")]
    public float shotCooldown          = 1.2f;
    [Tooltip("Projectile travel speed (u/s).")]
    public float projectileSpeed       = 22f;
    [Tooltip("Number of projectiles per spread volley (fired symmetrically around aim direction).")]
    public int   spreadCount           = 3;
    [Tooltip("Half-angle of the spread cone in degrees (e.g. 8 = ±8°).")]
    public float spreadHalfAngle       = 8f;

    [Header("Boss — Circle Burst (transition attack)")]
    [Tooltip("Number of projectiles fired outward in a ring during burst.")]
    public int   burstProjectileCount  = 12;
    [Tooltip("Projectile speed for burst projectiles (slightly slower for readability).")]
    public float burstProjectileSpeed  = 16f;
    [Tooltip("Base damage per burst projectile.")]
    public float baseBurstDamage       = 16f;
    [Tooltip("Seconds the boss pauses while performing the burst.")]
    public float burstDuration         = 0.7f;

    [Header("Boss — Charge Attack")]
    [Tooltip("Movement speed during a charge (u/s).")]
    public float chargeSpeed            = 28f;
    [Tooltip("Base melee damage on contact during a charge.")]
    public float baseMeleeDamage        = 50f;
    [Tooltip("Fraction of base melee damage added per elapsed minute.")]
    public float meleeDamageScalePerMin = 0.20f;
    [Tooltip("Minimum seconds between contact damage ticks during a charge.")]
    public float meleeCooldown          = 1.0f;
    [Tooltip("Seconds between charge attempts (orbit → burst → charge transition).")]
    public float chargeInterval         = 10f;
    [Tooltip("Max seconds the boss charges before giving up and returning to orbit.")]
    public float chargeDuration         = 1.8f;
    [Tooltip("Distance within which a charge counts as a melee hit.")]
    public float meleeContactRange      = 4f;

    [Header("Boss — Phase 2: Ground Pound")]
    [Tooltip("How often (seconds) the boss attempts a ground pound in Phase 2.")]
    public float groundPoundInterval   = 12f;
    [Tooltip("Multiplier applied to chargeSpeed during a ground pound dash.")]
    public float groundPoundSpeedMult  = 2.8f;
    [Tooltip("Blast radius for ground pound AoE damage.")]
    public float groundPoundRadius     = 10f;
    [Tooltip("Base AoE damage dealt when the boss slams down.")]
    public float groundPoundDamage     = 60f;
    [Tooltip("Max seconds spent dashing before the slam triggers anyway.")]
    public float groundPoundDuration   = 2.2f;

    [Header("Boss — Phase 2: Sniper Barrage")]
    [Tooltip("How often (seconds) the boss fires a sniper barrage in Phase 2.")]
    public float barrageInterval       = 18f;
    [Tooltip("Number of rapid shots in each barrage.")]
    public int   barrageShots          = 6;
    [Tooltip("Seconds between individual shots in a barrage.")]
    public float barrageDelay          = 0.18f;
    [Tooltip("Speed of barrage projectiles — faster than normal shots.")]
    public float barrageProjectileSpeed= 45f;
    [Tooltip("Damage per barrage shot.")]
    public float barrageShotDamage     = 30f;

    // -------------------------------------------------------------------------
    // State
    // -------------------------------------------------------------------------

    private enum BossState { Orbit, Burst, Charge, GroundPound, SniperBarrage }
    private BossState _state = BossState.Orbit;

    private float   _orbitAngle;
    private float   _nextShotTime;
    private float   _nextChargeTime;    // when to leave Orbit → Burst → Charge
    private float   _stateEndTime;     // used for both burst and charge durations
    private float   _nextMeleeTime;
    private Vector3 _chargeDir;
    private bool    _burstFired;        // ensures circle fires exactly once per Burst entry
    private bool    _chargeFollowsBurst; // true when burst leads into charge, false when exiting charge

    // Phase 2 exclusive attack timers
    private float   _nextGroundPoundTime;
    private float   _nextBarrageTime;
    private Vector3 _groundPoundTarget;
    private int     _barragesFired;
    private float   _barrageNextShotTime;

    // Telegraph visuals
    private Renderer[]  _bossRenderers;
    private Color[]     _bossEmissionBase;
    private GameObject  _groundPoundRing;

    // Phase 2
    private bool  _isPhase2;
    private float _phase2Health;
    private float _phase2MaxHealth;

    public bool  IsPhase2            => _isPhase2;
    public float Phase2CurrentHealth => _phase2Health;
    public float Phase2MaxHealth     => _phase2MaxHealth;

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    protected override void Start()
    {
        // Set stats before base.Start() so GetHealthScale() uses the right base.
        baseHealth      = 500f;
        baseXPReward    = 500;
        baseMoneyReward = 250;

        // Boss scales much more aggressively than regular enemies (0.35/min).
        // At 5 min: ×2.75 HP  |  10 min: ×4.5 HP  |  15 min: ×6.25 HP
        healthScalePerMinute = 0.35f;
        rewardScalePerMinute = 0.35f;

        // Attacks also get deadlier the longer the player delays.
        shotDamageScalePerMin  = 0.25f;
        meleeDamageScalePerMin = 0.30f;

        base.Start();

        // Phase 2 gets the same HP pool as Phase 1.
        _phase2MaxHealth = MaxHealth;
        _phase2Health    = _phase2MaxHealth;

        // Visual: dark-crimson capsule (or Mixamo model if injected by spawner).
        SetupVisual(PrimitiveType.Capsule, new Color(0.55f, 0.05f, 0.05f), orbitMoveSpeed);
        if (modelPrefab == null) transform.localScale = Vector3.one * 3f; // only scale up the primitive

        // Cache renderers for telegraph emission effects.
        _bossRenderers    = GetComponentsInChildren<Renderer>();
        _bossEmissionBase = new Color[_bossRenderers.Length];
        for (int i = 0; i < _bossRenderers.Length; i++)
        {
            _bossRenderers[i].material.EnableKeyword("_EMISSION");
            _bossEmissionBase[i] = _bossRenderers[i].material.HasProperty("_EmissionColor")
                ? _bossRenderers[i].material.GetColor("_EmissionColor")
                : Color.black;
        }

        CapsuleCollider col = GetComponent<CapsuleCollider>();
        col.center = Vector3.zero;
        col.radius = 0.5f;
        col.height = 2f;

        // Stagger first shot so the boss doesn't fire the moment it spawns.
        _orbitAngle          = UnityEngine.Random.Range(0f, 360f);
        _nextShotTime        = Time.time + 1.5f;
        _nextChargeTime      = Time.time + chargeInterval;
        _chargeFollowsBurst  = true;
        _nextGroundPoundTime = float.MaxValue;  // armed when Phase 2 starts
        _nextBarrageTime     = float.MaxValue;

        Debug.Log($"[BossEnemy] Spawned. HP={currentHealth:F0}");
        OnBossSpawned?.Invoke(this);
    }

    void Update()
    {
        if (player == null) return;

        switch (_state)
        {
            case BossState.Orbit:        UpdateOrbit();        break;
            case BossState.Burst:        UpdateBurst();        break;
            case BossState.Charge:       UpdateCharge();       break;
            case BossState.GroundPound:  UpdateGroundPound();  break;
            case BossState.SniperBarrage:UpdateSniperBarrage();break;
        }
    }

    // -------------------------------------------------------------------------
    // State logic
    // -------------------------------------------------------------------------

    private void UpdateOrbit()
    {
        // Circle-strafe around the player on the XZ plane.
        _orbitAngle += orbitSpeed * Time.deltaTime;
        float rad    = _orbitAngle * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * orbitRadius;
        Vector3 orbitTarget = player.position + offset;
        orbitTarget.y = SampleTerrainY(orbitTarget) + 1.5f;

        transform.position = Vector3.MoveTowards(
            transform.position, orbitTarget, orbitMoveSpeed * Time.deltaTime);
        FacePlayer();

        // Spread volley attack.
        if (Time.time >= _nextShotTime)
        {
            ShootSpreadAtPlayer();
            _nextShotTime = Time.time + shotCooldown;
        }

        // Phase 2 exclusive attacks interrupt the normal cycle.
        if (_isPhase2)
        {
            if (Time.time >= _nextGroundPoundTime) { EnterGroundPound(); return; }
            if (Time.time >= _nextBarrageTime)     { EnterSniperBarrage(); return; }
        }

        // Transition: Orbit → Burst (then Burst → Charge).
        if (Time.time >= _nextChargeTime)
        {
            _chargeFollowsBurst = true;
            EnterBurst();
        }
    }

    private void UpdateBurst()
    {
        FacePlayer();

        // Fire the circle exactly once when entering this state.
        if (!_burstFired)
        {
            FireCircleBurst();
            _burstFired = true;
        }

        // Wait for burst duration to end, then transition.
        if (Time.time >= _stateEndTime)
        {
            if (_chargeFollowsBurst)
            {
                // After pre-charge burst → go into charge.
                _chargeDir    = (player.position - transform.position);
                _chargeDir.y  = 0f;
                _chargeDir.Normalize();
                _stateEndTime = Time.time + chargeDuration;
                _state        = BossState.Charge;
            }
            else
            {
                // After post-charge burst → return to orbit.
                _state         = BossState.Orbit;
                _nextChargeTime = Time.time + chargeInterval;
            }
        }
    }

    private void UpdateCharge()
    {
        // Rush in the locked direction.
        Vector3 move = _chargeDir * chargeSpeed * Time.deltaTime;
        transform.position += move;
        transform.position = new Vector3(
            transform.position.x,
            SampleTerrainY(transform.position) + 1.5f,
            transform.position.z);

        // Melee contact check.
        if (Time.time >= _nextMeleeTime &&
            Vector3.Distance(transform.position, player.position) <= meleeContactRange)
        {
            float dmg = ScaleDamage(baseMeleeDamage, meleeDamageScalePerMin);
            playerStats?.TakeDamage(dmg);
            SoundManager.PlayAt(SoundEvent.EnemyAttack, transform.position);
            _nextMeleeTime = Time.time + meleeCooldown;
        }

        // End charge → Burst → back to Orbit.
        if (Time.time >= _stateEndTime)
        {
            _chargeFollowsBurst = false;
            EnterBurst();
        }
    }

    // -------------------------------------------------------------------------
    // Transition helpers
    // -------------------------------------------------------------------------

    private void EnterBurst()
    {
        _burstFired   = false;
        _stateEndTime = Time.time + burstDuration;
        _state        = BossState.Burst;
    }

    private void EnterGroundPound()
    {
        _groundPoundTarget   = player.position;
        _stateEndTime        = Time.time + groundPoundDuration;
        _state               = BossState.GroundPound;
        SoundManager.PlayAt(SoundEvent.EnemyAttack, transform.position);
        StartCoroutine(GroundPoundWarning());
    }

    private void EnterSniperBarrage()
    {
        _barragesFired       = 0;
        _barrageNextShotTime = Time.time + 0.5f;  // brief delay for charge-up glow
        _state               = BossState.SniperBarrage;
        StartCoroutine(SniperBarrageChargeup());
    }

    // -------------------------------------------------------------------------
    // Telegraph coroutines
    // -------------------------------------------------------------------------

    private System.Collections.IEnumerator GroundPoundWarning()
    {
        // Grow a flat ring on the ground to show the blast radius.
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "GroundPoundRing";
        ring.transform.position = _groundPoundTarget + Vector3.up * 0.05f;
        ring.transform.localScale = Vector3.zero;
        Destroy(ring.GetComponent<Collider>());
        _groundPoundRing = ring;

        Renderer rr = ring.GetComponent<Renderer>();
        Color ringColor = new Color(1f, 0.25f, 0f);
        if (rr.material.HasProperty("_BaseColor")) rr.material.SetColor("_BaseColor", ringColor);
        rr.material.color = ringColor;
        rr.material.EnableKeyword("_EMISSION");

        float elapsed = 0f;
        while (ring != null && _state == BossState.GroundPound)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / groundPoundDuration);

            // Ring expands to full blast diameter.
            float diameter = Mathf.Lerp(0f, groundPoundRadius * 2f, t);
            ring.transform.localScale = new Vector3(diameter, 0.04f, diameter);

            // Emission pulses faster as the slam approaches.
            float pulse = Mathf.Abs(Mathf.Sin(elapsed * (5f + t * 10f)));
            Color emiss = ringColor * (0.8f + pulse * 2.5f);
            if (rr.material.HasProperty("_EmissionColor")) rr.material.SetColor("_EmissionColor", emiss);

            // Boss glows red-orange while dashing.
            SetBossEmission(new Color(1f, 0.3f, 0f) * (0.5f + pulse));

            yield return null;
        }

        if (ring != null) { Destroy(ring); _groundPoundRing = null; }
        ResetBossEmission();
    }

    private System.Collections.IEnumerator SniperBarrageChargeup()
    {
        // Flash the boss gold three times to signal the barrage is about to fire.
        for (int i = 0; i < 3; i++)
        {
            SetBossEmission(new Color(1.2f, 1.0f, 0f));
            yield return new WaitForSeconds(0.08f);
            SetBossEmission(Color.black);
            yield return new WaitForSeconds(0.08f);
        }

        // Sustained bright-gold glow while firing the barrage.
        SetBossEmission(new Color(1f, 0.85f, 0f) * 0.8f);
        while (_state == BossState.SniperBarrage)
            yield return null;

        ResetBossEmission();
    }

    private void SetBossEmission(Color color)
    {
        if (_bossRenderers == null) return;
        foreach (Renderer r in _bossRenderers)
            if (r != null && r.material.HasProperty("_EmissionColor"))
                r.material.SetColor("_EmissionColor", color);
    }

    private void ResetBossEmission()
    {
        if (_bossRenderers == null) return;
        for (int i = 0; i < _bossRenderers.Length; i++)
            if (_bossRenderers[i] != null && _bossRenderers[i].material.HasProperty("_EmissionColor"))
                _bossRenderers[i].material.SetColor("_EmissionColor", _bossEmissionBase[i]);
    }

    private void UpdateGroundPound()
    {
        // Dash fast toward the locked target position.
        float speed = chargeSpeed * groundPoundSpeedMult;
        transform.position = Vector3.MoveTowards(
            transform.position, _groundPoundTarget, speed * Time.deltaTime);
        transform.position = new Vector3(
            transform.position.x,
            SampleTerrainY(transform.position) + 1.5f,
            transform.position.z);
        FacePlayer();

        bool reachedTarget = Vector3.Distance(transform.position, _groundPoundTarget) < 3f;
        bool timedOut      = Time.time >= _stateEndTime;

        if (reachedTarget || timedOut)
        {
            // Clean up the warning ring.
            if (_groundPoundRing != null) { Destroy(_groundPoundRing); _groundPoundRing = null; }
            ResetBossEmission();

            // Slam — damage player if inside blast radius.
            float dist = Vector3.Distance(transform.position, player.position);
            if (dist <= groundPoundRadius)
            {
                float dmg = ScaleDamage(groundPoundDamage, meleeDamageScalePerMin);
                playerStats?.TakeDamage(dmg);
                SoundManager.PlayAt(SoundEvent.EnemyAttack, transform.position);
            }

            _nextGroundPoundTime = Time.time + groundPoundInterval;
            _state               = BossState.Orbit;
        }
    }

    private void UpdateSniperBarrage()
    {
        FacePlayer();

        if (_barragesFired >= barrageShots)
        {
            _nextBarrageTime = Time.time + barrageInterval;
            _state           = BossState.Orbit;
            return;
        }

        if (Time.time >= _barrageNextShotTime)
        {
            Vector3 dir = (player.position - transform.position).normalized;
            float   dmg = ScaleDamage(barrageShotDamage, shotDamageScalePerMin);
            SpawnProjectile(
                transform.position + dir * 2f,
                new Color(1f, 0.8f, 0f),  // bright gold — visually distinct
                dir,
                barrageProjectileSpeed,
                dmg);
            SoundManager.PlayAt(SoundEvent.EnemyAttack, transform.position);
            _barragesFired++;
            _barrageNextShotTime = Time.time + barrageDelay;
        }
    }

    // -------------------------------------------------------------------------
    // Attacks
    // -------------------------------------------------------------------------

    /// <summary>
    /// Fires <see cref="spreadCount"/> projectiles in a fan centered on the player,
    /// evenly spaced ±<see cref="spreadHalfAngle"/> degrees.
    /// </summary>
    private void ShootSpreadAtPlayer()
    {
        Vector3 baseDir = (player.position - transform.position).normalized;
        float   dmg     = ScaleDamage(baseShotDamage, shotDamageScalePerMin);

        // Build evenly-spaced angles across [-halfAngle, +halfAngle].
        // For spreadCount=1 the offset is 0 (single accurate shot).
        for (int i = 0; i < spreadCount; i++)
        {
            float t        = spreadCount > 1 ? (float)i / (spreadCount - 1) : 0.5f;
            float angleDeg = Mathf.Lerp(-spreadHalfAngle, spreadHalfAngle, t);
            Vector3 dir    = Quaternion.AngleAxis(angleDeg, Vector3.up) * baseDir;

            SpawnProjectile(
                transform.position + dir * 2f,
                new Color(1f, 0.2f, 0.2f),
                dir,
                projectileSpeed,
                dmg);
        }

        SoundManager.PlayAt(SoundEvent.EnemyAttack, transform.position);
    }

    /// <summary>
    /// Fires <see cref="burstProjectileCount"/> projectiles evenly distributed
    /// around the full 360° circle on the XZ plane.
    /// </summary>
    private void FireCircleBurst()
    {
        float dmg       = ScaleDamage(baseBurstDamage, shotDamageScalePerMin);
        float angleStep = 360f / burstProjectileCount;

        for (int i = 0; i < burstProjectileCount; i++)
        {
            float   rad = i * angleStep * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));

            SpawnProjectile(
                transform.position + dir * 2f,
                new Color(1f, 0.55f, 0.05f),   // orange
                dir,
                burstProjectileSpeed,
                dmg);
        }

        SoundManager.PlayAt(SoundEvent.EnemyAttack, transform.position);
        Debug.Log("[BossEnemy] Circle burst fired.");
    }

    private void FacePlayer()
    {
        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(dir);
    }

    // -------------------------------------------------------------------------
    // Phase 2 damage routing + death
    // -------------------------------------------------------------------------

    public override void TakeDamage(float damage)
    {
        if (!_isPhase2)
        {
            base.TakeDamage(damage); // drains currentHealth; calls Die() when <= 0
            return;
        }

        // Phase 2: drain the second pool.
        _phase2Health -= damage;
        TotalDamageDealt += damage;
        DamagePopup.Create(transform.position + Vector3.up * 1.5f, Mathf.RoundToInt(damage), Color.yellow);
        SoundManager.PlayAt(SoundEvent.EnemyHit, transform.position);

        if (_phase2Health <= 0f) Die();
    }

    protected override void Die()
    {
        if (!_isPhase2)
        {
            // Phase 1 just ended — transition to Phase 2 instead of dying.
            currentHealth        = 0f;
            _isPhase2            = true;
            _nextGroundPoundTime = Time.time + groundPoundInterval * 0.5f; // first one sooner
            _nextBarrageTime     = Time.time + barrageInterval    * 0.5f;
            Debug.Log("[BossEnemy] Phase 2 started.");
            OnBossPhase2Started?.Invoke(this);
            return;
        }

        Debug.Log("[BossEnemy] Boss defeated — firing OnBossDied.");
        OnBossDied?.Invoke();
        base.Die();
    }
}
