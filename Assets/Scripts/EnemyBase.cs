using UnityEngine;

/// <summary>
/// Shared base for all ground and air enemies.
/// Handles health, death rewards (XP + money), time-scaling, and visual helpers.
///
/// To add a new enemy type: extend this class, set baseHealth in Start() before
/// calling base.Start(), and implement your movement/attack logic in Update().
/// </summary>
public class EnemyBase : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Inspector — tune these per-enemy in the subclass or in the Inspector
    // -------------------------------------------------------------------------

    [Header("Base Stats (tune freely — scale with timer automatically)")]
    [Tooltip("Health before time scaling is applied.")]
    public float baseHealth = 10f;

    [Tooltip("XP awarded to the player on death before time scaling.")]
    public int baseXPReward = 10;

    [Tooltip("Money awarded to the player on death before time scaling.")]
    public int baseMoneyReward = 13;

    [Header("Time Scaling")]
    [Tooltip("Added to the scale multiplier per elapsed minute. " +
             "0.20 means health is 120% at 1 min, 200% at 5 min, 300% at 10 min.")]
    public float healthScalePerMinute = 0.20f;

    [Tooltip("Fraction of base reward added per elapsed minute. " +
             "0.20 means +20% per minute: 13 → ~26 at 5 min → ~39 at 10 min → ~52 at 15 min.")]
    public float rewardScalePerMinute = 0.20f;

    // -------------------------------------------------------------------------
    // Model override — injected by spawner before Start() runs
    // -------------------------------------------------------------------------

    /// <summary>
    /// Optional Mixamo FBX to use instead of the primitive visual.
    /// Set by EnemySpawner / BossSpawnerInteractable before Start() executes.
    /// When assigned, SetupVisual() instantiates it and attaches EnemyAnimator.
    /// </summary>
    [HideInInspector] public GameObject modelPrefab;

    /// <summary>Animator controller assigned to the model (reuse PlayerAnimationController).</summary>
    [HideInInspector] public RuntimeAnimatorController animatorController;

    /// <summary>Uniform scale applied to the instantiated model. Mixamo default = 0.01.</summary>
    [HideInInspector] public float modelScale = 0.01f;

    /// <summary>Local position offset applied to the instantiated model child.</summary>
    [HideInInspector] public Vector3 modelOffset = new Vector3(0f, -1f, 0f);

    // -------------------------------------------------------------------------
    // Run-wide statistics (reset by WorldSpawner at the start of each run)
    // -------------------------------------------------------------------------

    /// <summary>Total enemies killed this run across all enemy types.</summary>
    public static int   TotalKills       = 0;
    /// <summary>Total damage dealt to all enemies this run.</summary>
    public static float TotalDamageDealt = 0f;

    /// <summary>Called by WorldSpawner.SpawnAll() to clear stats from the previous run.</summary>
    public static void ResetRunStats()
    {
        TotalKills       = 0;
        TotalDamageDealt = 0f;
    }

    // -------------------------------------------------------------------------
    // Runtime state
    // -------------------------------------------------------------------------

    protected float currentHealth;
    protected Transform         player;
    protected GroundPlayerStats playerStats;

    /// <summary>Current HP — readable by the HUD.</summary>
    public float CurrentHealth => currentHealth;

    /// <summary>Max HP at spawn (after time scaling). Set once in Start().</summary>
    public float MaxHealth { get; protected set; }

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    protected virtual void Start()
    {
        currentHealth = baseHealth * GetHealthScale();
        MaxHealth     = currentHealth;

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player      = playerObj.transform;
            playerStats = playerObj.GetComponent<GroundPlayerStats>();
        }
        else
        {
            Debug.LogWarning($"[{name}] Could not find a GameObject tagged 'Player'.");
        }
    }

    // -------------------------------------------------------------------------
    // Public API
    // -------------------------------------------------------------------------

    public virtual void TakeDamage(float damage)
    {
        currentHealth -= damage;
        TotalDamageDealt += damage;
        DamagePopup.Create(transform.position + Vector3.up * 1.5f, Mathf.RoundToInt(damage), Color.yellow);

        // Flyer and ground enemies have different hit sounds.
        SoundEvent hitEvt = (this is FlyerEnemy) ? SoundEvent.FlyerHit : SoundEvent.EnemyHit;
        SoundManager.PlayAt(hitEvt, transform.position);

        if (currentHealth <= 0f) Die();
    }

    // -------------------------------------------------------------------------
    // Protected helpers
    // -------------------------------------------------------------------------

    protected virtual void Die()
    {
        TotalKills++;

        if (playerStats != null)
        {
            float scale = GetRewardScale();
            playerStats.GainExperience(Mathf.RoundToInt(baseXPReward  * scale));
            playerStats.GainMoney     (Mathf.RoundToInt(baseMoneyReward * scale));
        }

        SoundEvent deathEvt = (this is FlyerEnemy) ? SoundEvent.FlyerDeath : SoundEvent.EnemyDeath;
        SoundManager.PlayAt(deathEvt, transform.position);

        Destroy(gameObject);
    }

    /// <summary>Multiplier applied to health. Grows linearly with elapsed minutes.</summary>
    protected float GetHealthScale()
    {
        if (GameTimer.Instance == null) return 1f;
        return 1f + healthScalePerMinute * GameTimer.Instance.ElapsedMinutes;
    }

    /// <summary>Multiplier applied to XP/money rewards.</summary>
    protected float GetRewardScale()
    {
        if (GameTimer.Instance == null) return 1f;
        return 1f + rewardScalePerMinute * GameTimer.Instance.ElapsedMinutes;
    }

    /// <summary>Scales damage by elapsed minutes using the supplied per-minute rate.</summary>
    protected float ScaleDamage(float baseDamage, float scalePerMinute)
    {
        float elapsed = GameTimer.Instance?.ElapsedMinutes ?? 0f;
        return baseDamage * (1f + scalePerMinute * elapsed);
    }

    // -------------------------------------------------------------------------
    // Visual helpers — used by subclasses to self-configure primitive shapes
    // -------------------------------------------------------------------------

    /// <summary>
    /// Call this instead of CreatePrimitiveVisual in each subclass Start().
    /// If modelPrefab is assigned the Mixamo model is instantiated as a child,
    /// an Animator is configured, and EnemyAnimator is attached to drive it.
    /// Otherwise falls back to the primitive shape.
    /// </summary>
    /// <param name="fallbackType">Primitive shape used when no model is set.</param>
    /// <param name="fallbackColor">Colour of the primitive fallback.</param>
    /// <param name="runSpeed">Passed to EnemyAnimator.fullRunSpeed — match enemy move speed.</param>
    protected void SetupVisual(PrimitiveType fallbackType, Color fallbackColor, float runSpeed = 8f)
    {
        if (modelPrefab != null)
        {
            GameObject model        = Instantiate(modelPrefab, transform);
            model.name              = "Visual";
            model.transform.localPosition = modelOffset;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale    = Vector3.one * modelScale;

            // Remove any colliders baked into the FBX — parent has its own.
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true))
                Destroy(c);

            // Configure Animator on the model root.
            Animator anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            if (animatorController != null)
                anim.runtimeAnimatorController = animatorController;
            anim.applyRootMotion = false;

            // EnemyAnimator drives Speed parameter and idle-freeze logic.
            EnemyAnimator ea  = model.AddComponent<EnemyAnimator>();
            ea.fullRunSpeed   = runSpeed;
        }
        else
        {
            CreatePrimitiveVisual(fallbackType, fallbackColor);
        }
    }

    /// <summary>
    /// Creates a primitive child GameObject for the enemy's visual.
    /// The primitive's collider is removed to avoid doubling up with the
    /// parent's dedicated collider.
    /// </summary>
    protected void CreatePrimitiveVisual(PrimitiveType type, Color color)
    {
        GameObject visual = GameObject.CreatePrimitive(type);
        visual.name = "Visual";
        visual.transform.SetParent(transform);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale    = Vector3.one;

        // Remove collider from the visual — parent has its own dedicated collider.
        Collider c = visual.GetComponent<Collider>();
        if (c != null) Destroy(c);

        ApplyColor(visual.GetComponent<Renderer>(), color);
    }

    /// <summary>
    /// Spawns a projectile sphere at <paramref name="origin"/> moving toward
    /// <paramref name="direction"/>. Shared by all ranged enemy subclasses.
    /// </summary>
    protected void SpawnProjectile(Vector3 origin, Color color,
                                    Vector3 direction, float speed, float damage)
    {
        GameObject proj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        proj.name = "EnemyProjectile";
        proj.transform.position   = origin;
        proj.transform.localScale = Vector3.one * 0.25f;

        ApplyProjectileMaterial(proj.GetComponent<Renderer>(), color);
        AddProjectileLight(proj, color);
        AddProjectileTrail(proj, color);

        // Remove primitive collider — EnemyProjectile uses distance checking.
        Destroy(proj.GetComponent<Collider>());

        EnemyProjectile ep = proj.AddComponent<EnemyProjectile>();
        ep.Init(direction, speed * 2f, damage);
    }

    private static void ApplyProjectileMaterial(Renderer r, Color color)
    {
        if (r == null) return;
        Material mat = GameAssets.CreateProjectileMaterial(color);
        if (mat != null) r.material = mat;
    }

    private static void AddProjectileLight(GameObject proj, Color color)
    {
        GameObject lightGo = new GameObject("ProjLight");
        lightGo.transform.SetParent(proj.transform, false);
        Light lt      = lightGo.AddComponent<Light>();
        lt.type       = LightType.Point;
        lt.color      = color;
        lt.intensity  = 2f;
        lt.range      = 6f;
        lt.shadows    = LightShadows.None;
    }

    private static void AddProjectileTrail(GameObject proj, Color color)
    {
        TrailRenderer trail         = proj.AddComponent<TrailRenderer>();
        trail.time                  = 0.22f;
        trail.startWidth            = 0.16f;
        trail.endWidth              = 0f;
        trail.minVertexDistance     = 0.04f;
        trail.shadowCastingMode     = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows        = false;
        trail.generateLightingData  = false;

        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(color, 0f),
                new GradientColorKey(color, 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.85f, 0f),
                new GradientAlphaKey(0f,    1f)
            }
        );
        trail.colorGradient = grad;

        Material trailMat = GameAssets.CreateTrailMaterial(color);
        if (trailMat != null) trail.material = trailMat;
    }

    /// <summary>
    /// Returns <paramref name="pos"/> with Y snapped to the terrain surface directly
    /// beneath it. Returns the original Y unchanged if no active terrain exists.
    /// </summary>
    protected static float SampleTerrainY(Vector3 pos)
    {
        Terrain t = Terrain.activeTerrain;
        if (t == null) return pos.y;
        return t.SampleHeight(pos) + t.transform.position.y;
    }

    /// <summary>Sets material color in a way that works with URP and Built-in RP.</summary>
    private void ApplyColor(Renderer r, Color color)
    {
        if (r == null) return;
        Material mat = GameAssets.CreatePrimitiveMaterial(color);
        if (mat != null) r.material = mat;
    }
}
