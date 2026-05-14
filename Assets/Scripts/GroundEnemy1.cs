using UnityEngine;

/// <summary>
/// Ground Enemy 1 — Red cylinder.
/// Rushes straight at the player and damages on contact.
///
/// Base health : 15
/// Move speed  : 10 u/s
/// Base damage : 10 (melee, 1 s cooldown)
/// </summary>
[RequireComponent(typeof(CapsuleCollider))]
public class GroundEnemy1 : EnemyBase
{
    [Header("Movement")]
    [Tooltip("How fast this enemy moves toward the player (u/s).")]
    public float moveSpeed = 10f;

    [Header("Melee")]
    [Tooltip("Base contact damage before time scaling.")]
    public float baseDamage = 10f;

    [Tooltip("Fraction of base damage added per elapsed minute.")]
    public float damageScalePerMinute = 0.15f;

    [Tooltip("Distance from the player centre at which contact damage triggers.")]
    public float contactRange = 1.5f;

    [Tooltip("Minimum seconds between damage ticks when standing on the player.")]
    public float damageCooldown = 1f;

    // -------------------------------------------------------------------------
    // Runtime
    // -------------------------------------------------------------------------

    private float _nextDamageTime;

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    protected override void Start()
    {
        baseHealth = 30f;       // set before base.Start() so health is correct
        base.Start();

        // Visual: red cylinder (or Mixamo model if injected by spawner)
        SetupVisual(PrimitiveType.Cylinder, Color.red, moveSpeed);

        // Configure parent collider (CapsuleCollider matches the cylinder shape)
        CapsuleCollider col = GetComponent<CapsuleCollider>();
        col.center = Vector3.zero;
        col.radius = 0.5f;
        col.height = 2f;
    }

    void Update()
    {
        if (player == null) return;

        MoveTowardPlayer();
        CheckContactDamage();
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private void MoveTowardPlayer()
    {
        Vector3 dir = player.position - transform.position;
        dir.y = 0f;                         // stay on the ground plane
        float dist = dir.magnitude;

        if (dist > 0.05f)
        {
            Vector3 newPos = transform.position + dir.normalized * moveSpeed * Time.deltaTime;
            newPos.y = SampleTerrainY(newPos) + 1f;
            transform.position = newPos;
            transform.rotation = Quaternion.LookRotation(dir.normalized);
        }
    }

    private void CheckContactDamage()
    {
        if (Time.time < _nextDamageTime) return;

        if (Vector3.Distance(transform.position, player.position) <= contactRange)
        {
            float dmg = ScaleDamage(baseDamage, damageScalePerMinute);
            playerStats?.TakeDamage(dmg);
            SoundManager.PlayAt(SoundEvent.EnemyAttack, transform.position);
            _nextDamageTime = Time.time + damageCooldown;
        }
    }
}
