using UnityEngine;

/// <summary>
/// Slowly tumbling asteroid that drifts through the space scene.
/// Damages the player ship on collision.
/// Spawned by SpaceEnemySpawner at DemoScene load.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class SpaceAsteroid : MonoBehaviour
{
    [Tooltip("Units per second the asteroid drifts.")]
    public float driftSpeed    = 2f;

    [Tooltip("Degrees per second of tumble rotation.")]
    public float tumbleSpeed   = 30f;

    [Tooltip("Damage dealt to the player ship on contact.")]
    public float collisionDamage = 20f;

    // How far from origin before we wrap it back to the opposite side.
    private const float WrapRadius = 500f;

    private Rigidbody _rb;
    private Vector3   _driftDir;
    private Vector3   _tumbleAxis;

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.useGravity    = false;
        _rb.linearDamping          = 0f;
        _rb.angularDamping   = 0f;
        _rb.isKinematic   = true;          // position-driven; avoids physics overhead

        _driftDir   = Random.insideUnitSphere.normalized;
        _tumbleAxis = Random.insideUnitSphere.normalized;
    }

    void Update()
    {
        // Drift
        transform.position += _driftDir * driftSpeed * Time.deltaTime;

        // Tumble
        transform.Rotate(_tumbleAxis, tumbleSpeed * Time.deltaTime, Space.World);

        // Wrap so asteroids don't leave the play area permanently
        if (transform.position.sqrMagnitude > WrapRadius * WrapRadius)
            transform.position = -transform.position.normalized * (WrapRadius * 0.8f);
    }

    void OnCollisionEnter(Collision col)
    {
        PlayerStats stats = col.gameObject.GetComponent<PlayerStats>();
        if (stats == null)
            stats = col.gameObject.GetComponentInParent<PlayerStats>();

        if (stats != null)
            stats.TakeDamage(collisionDamage);
    }
}
