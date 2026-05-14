using UnityEngine;

/// <summary>
/// Generic enemy projectile. Moves in a straight line and damages the player on contact.
///
/// Usage: call Init() immediately after Instantiate() (or AddComponent()).
/// EnemyBase.SpawnProjectile() handles this automatically.
///
/// Player detection uses a distance check each frame rather than a trigger collider
/// because CharacterController does not reliably generate OnTriggerEnter callbacks
/// without a Rigidbody on one of the objects.
/// </summary>
public class EnemyProjectile : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Seconds before the projectile self-destructs if it hasn't hit anything.")]
    public float lifetime = 8f;

    [Tooltip("Distance from the player centre that counts as a hit.")]
    public float hitRadius = 0.6f;

    // -------------------------------------------------------------------------
    // Runtime — set by Init()
    // -------------------------------------------------------------------------

    private Vector3             _direction;
    private float               _speed;
    private float               _damage;

    private Transform           _player;
    private GroundPlayerStats   _playerStats;

    private bool  _initialised;
    private float _ignoreCollisionUntil;  // brief grace period so spawn-point geometry doesn't immediately destroy the projectile

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Start()
    {
        // Destroy after lifetime regardless of hits.
        Destroy(gameObject, lifetime);

        // Find the player. Uses FindWithTag — fast enough for a one-time Start() call.
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            _player      = playerObj.transform;
            _playerStats = playerObj.GetComponent<GroundPlayerStats>();
        }
    }

    void Update()
    {
        if (!_initialised) return;

        // World geometry collision — raycast slightly ahead of this frame's movement.
        // Skipped during the grace period so projectiles don't destroy themselves at spawn.
        if (Time.time >= _ignoreCollisionUntil)
        {
            float stepDist = _speed * Time.deltaTime + 0.05f;
            if (Physics.Raycast(transform.position, _direction, out RaycastHit hit, stepDist) &&
                !hit.collider.CompareTag("Player") &&
                hit.collider.GetComponent<EnemyBase>()       == null &&
                hit.collider.GetComponent<EnemyProjectile>() == null)
            {
                Destroy(gameObject);
                return;
            }
        }

        // Straight-line movement.
        transform.position += _direction * _speed * Time.deltaTime;

        // Player hit detection (distance-based — CharacterController skips trigger callbacks).
        if (_player != null &&
            Vector3.Distance(transform.position, _player.position) <= hitRadius)
        {
            _playerStats?.TakeDamage(_damage);
            Destroy(gameObject);
        }
    }

    // -------------------------------------------------------------------------
    // Public API
    // -------------------------------------------------------------------------

    /// <summary>
    /// Configure the projectile. Call immediately after Instantiate() or AddComponent().
    /// </summary>
    public void Init(Vector3 direction, float speed, float damage)
    {
        _direction            = direction.normalized;
        _speed                = speed;
        _damage               = damage;
        _ignoreCollisionUntil = Time.time + 0.12f;
        _initialised          = true;
    }
}
