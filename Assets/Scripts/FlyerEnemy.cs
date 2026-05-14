using UnityEngine;

/// <summary>
/// Flyer Enemy — Sphere.
/// Orbits the player in 3D at ~10 units distance, always 10–20 units above the player.
/// Fires purple projectiles.
///
/// Base health       : 8
/// Move speed        : 15 u/s
/// Orbit radius      : 10 u  (3D sphere distance)
/// Height above player: 10–20 u (oscillates slowly)
/// Projectile speed  : 10 u/s
/// Shoot interval    : 2.5 s
/// </summary>
[RequireComponent(typeof(SphereCollider))]
public class FlyerEnemy : EnemyBase
{
    [Header("Movement")]
    [Tooltip("How fast this enemy moves (u/s).")]
    public float moveSpeed = 15f;

    [Tooltip("Horizontal orbit radius around the player (u).")]
    public float orbitRadius = 42f;

    [Tooltip("Minimum height above the player's Y position.")]
    public float minHeightAbovePlayer = 6f;

    [Tooltip("Maximum height above the player's Y position.")]
    public float maxHeightAbovePlayer = 12f;

    [Tooltip("How fast the height oscillates between min and max (cycles per second).")]
    public float heightOscillateSpeed = 0.25f;

    [Header("Shooting")]
    [Tooltip("Base projectile damage before time scaling.")]
    public float baseProjectileDamage = 10f;

    [Tooltip("Fraction of base damage added per elapsed minute.")]
    public float damageScalePerMinute = 0.10f;

    [Tooltip("Seconds between shots.")]
    public float shootInterval = 2.5f;

    [Tooltip("Speed of fired projectiles (u/s).")]
    public float projectileSpeed = 28f;

    // -------------------------------------------------------------------------
    // Runtime
    // -------------------------------------------------------------------------

    private float       _nextShootTime;
    private float       _orbitAngle;          // horizontal orbit angle in radians
    private AudioSource _humSource;           // looping engine hum attached to this GO
    private bool        _alertPlayed;

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    protected override void Start()
    {
        baseHealth = 30f;
        base.Start();

        // Visual: use injected space-flyer model (with FlyWingFlap intact) or fall back to sphere.
        if (modelPrefab != null)
            SetupFlyerModel();
        else
            CreatePrimitiveVisual(PrimitiveType.Sphere, new Color(0.75f, 0.75f, 0.85f));

        SphereCollider col = GetComponent<SphereCollider>();
        col.center = Vector3.zero;
        col.radius = 0.5f;

        // Start at a random orbit angle.
        _orbitAngle = Random.Range(0f, Mathf.PI * 2f);

        // Attach a 3-D looping hum to this GameObject so it fades with distance.
        _humSource = SoundManager.PlayLoopOn(SoundEvent.FlyerHum, gameObject);
    }

    void Update()
    {
        if (player == null) return;

        Orbit();

        // Play alert sound the first time this flyer has line of sight on the player.
        if (!_alertPlayed)
        {
            _alertPlayed = true;
            SoundManager.PlayAt(SoundEvent.FlyerAlert, transform.position);
        }

        if (Time.time >= _nextShootTime)
        {
            ShootAtPlayer();
            _nextShootTime = Time.time + shootInterval;
        }
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private void SetupFlyerModel()
    {
        GameObject model = Instantiate(modelPrefab, transform);
        model.name = "Visual";
        model.transform.localPosition = modelOffset;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale    = Vector3.one * modelScale;

        // Strip colliders and Rigidbodies baked into the prefab.
        // Colliders: parent SphereCollider handles hits.
        // Rigidbodies: would detach the model from the parent via physics.
        foreach (Collider c in model.GetComponentsInChildren<Collider>(true))
            Destroy(c);
        foreach (Rigidbody rb in model.GetComponentsInChildren<Rigidbody>(true))
            Destroy(rb);

        // FlyWingFlap (already on the prefab with wing Transforms wired up) keeps running.
    }

    private void Orbit()
    {
        // Advance horizontal orbit angle.
        _orbitAngle += (moveSpeed / orbitRadius) * Time.deltaTime;

        // Oscillate height between min and max above the player.
        float t             = (Mathf.Sin(Time.time * heightOscillateSpeed * Mathf.PI * 2f) + 1f) * 0.5f;
        float targetHeight  = Mathf.Lerp(minHeightAbovePlayer, maxHeightAbovePlayer, t);

        // Compute target world position on the orbit circle at the desired height.
        Vector3 targetPos = player.position + new Vector3(
            Mathf.Cos(_orbitAngle) * orbitRadius,
            targetHeight,
            Mathf.Sin(_orbitAngle) * orbitRadius);

        transform.position = Vector3.MoveTowards(
            transform.position, targetPos, moveSpeed * Time.deltaTime);

        // Always look at the player.
        transform.LookAt(player.position);
    }

    private void ShootAtPlayer()
    {
        Vector3 dir    = (player.position - transform.position).normalized;
        Vector3 origin = transform.position + dir * 0.8f;
        float   damage = ScaleDamage(baseProjectileDamage, damageScalePerMinute);

        // Purple projectile
        SpawnProjectile(origin, new Color(0.6f, 0f, 1f), dir, projectileSpeed, damage);
        SoundManager.PlayAt(SoundEvent.FlyerShoot, transform.position);
    }
}
