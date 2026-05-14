using UnityEngine;

/// <summary>
/// Ground Enemy 2 — Orange cylinder.
/// Orbits the player at ~15 units and fires yellow projectiles.
///
/// Base health       : 10
/// Move speed        : 10 u/s
/// Orbit radius      : 15 u
/// Projectile speed  : 50 u/s
/// Shoot interval    : 2 s
/// </summary>
[RequireComponent(typeof(CapsuleCollider))]
public class GroundEnemy2 : EnemyBase
{
    [Header("Movement")]
    [Tooltip("How fast this enemy moves (u/s).")]
    public float moveSpeed = 10f;

    [Tooltip("Target distance from the player to maintain while orbiting.")]
    public float orbitRadius = 15f;

    [Header("Shooting")]
    [Tooltip("Base projectile damage before time scaling.")]
    public float baseProjectileDamage = 10f;

    [Tooltip("Fraction of base damage added per elapsed minute.")]
    public float damageScalePerMinute = 0.10f;

    [Tooltip("Seconds between shots.")]
    public float shootInterval = 2f;

    [Tooltip("Speed of fired projectiles (u/s).")]
    public float projectileSpeed = 50f;

    // -------------------------------------------------------------------------
    // Runtime
    // -------------------------------------------------------------------------

    private float _nextShootTime;
    private float _orbitAngle;          // radians, advances each frame

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    protected override void Start()
    {
        baseHealth = 30f;
        base.Start();

        // Visual: orange cylinder (or Mixamo model if injected by spawner)
        SetupVisual(PrimitiveType.Cylinder, new Color(1f, 0.5f, 0f), moveSpeed);

        CapsuleCollider col = GetComponent<CapsuleCollider>();
        col.center = Vector3.zero;
        col.radius = 0.5f;
        col.height = 2f;

        // Start at a random angle so multiple GroundEnemy2 instances spread out.
        _orbitAngle = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        if (player == null) return;

        Orbit();

        if (Time.time >= _nextShootTime)
        {
            ShootAtPlayer();
            _nextShootTime = Time.time + shootInterval;
        }
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private void Orbit()
    {
        // Advance orbit angle based on arc speed (v = ω·r → ω = v/r).
        _orbitAngle += (moveSpeed / orbitRadius) * Time.deltaTime;

        // Target position on the orbit circle around the player (XZ plane only).
        Vector3 orbitTarget = player.position + new Vector3(
            Mathf.Cos(_orbitAngle) * orbitRadius,
            0f,
            Mathf.Sin(_orbitAngle) * orbitRadius);

        // Move toward the target; MoveTowards handles both closing and backing away.
        Vector3 newPos = Vector3.MoveTowards(
            transform.position, orbitTarget, moveSpeed * Time.deltaTime);

        // Snap Y to terrain surface beneath this position.
        newPos.y = SampleTerrainY(newPos) + 1f;
        transform.position = newPos;

        // Face the player.
        Vector3 lookDir = player.position - transform.position;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(lookDir);
    }

    private void ShootAtPlayer()
    {
        Vector3 dir      = (player.position - transform.position).normalized;
        Vector3 origin   = transform.position + dir * 0.8f;
        float   damage   = ScaleDamage(baseProjectileDamage, damageScalePerMinute);

        SpawnProjectile(origin, Color.yellow, dir, projectileSpeed, damage);
        SoundManager.PlayAt(SoundEvent.EnemyAttack, transform.position);
    }
}
