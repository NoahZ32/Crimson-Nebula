using UnityEngine;

/// <summary>
/// A player-fired projectile.
///
/// Supports two spawn modes:
///   Homing   — locks onto an EnemyBase target; steers toward it each frame.
///   Ballistic — travels in a fixed direction with no steering (target = null).
///
/// Use the static Spawn overloads to create instances. Both share the same
/// internal Create() helper that builds the capsule visual and sets all fields.
/// </summary>
public class PlayerProjectile : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Config (set via Spawn)
    // -------------------------------------------------------------------------

    [Tooltip("Travel speed in units per second.")]
    public float speed = 180f;

    [Tooltip("Degrees per second the bolt steers toward its target (homing only).")]
    public float homingTurnRate = 360f;

    [Tooltip("Distance from the nearest collider point that counts as a hit.")]
    public float hitRadius = 1.0f;

    [Tooltip("Seconds before the bolt auto-destroys if it never connects.")]
    public float lifetime = 5f;

    [Tooltip("Additional enemies this bolt can chain to after the first hit. 0 = destroy on first hit.")]
    public int bounces = 0;

    // -------------------------------------------------------------------------
    // Runtime
    // -------------------------------------------------------------------------

    private Vector3   _direction;
    private float     _damage;
    private float     _elapsed;
    private EnemyBase _target;
    private bool      _hit;
    private float     _homingDelay;
    private float     _proximityFuseRadius;

    // -------------------------------------------------------------------------
    // Factory — homing (target-based)
    // -------------------------------------------------------------------------

    /// <summary>
    /// Spawns a homing bolt that locks onto <paramref name="target"/> and steers toward it.
    /// </summary>
    public static void Spawn(
        Vector3   origin,
        EnemyBase target,
        float     damage,
        int       bounces              = 0,
        float     sizeMultiplier       = 1f,
        float     speedMultiplier      = 1f,
        Color?    color                = null,
        float     homingTurnRate       = 360f,
        float     homingDelay          = 0f,
        float     proximityFuseRadius  = 0f)
    {
        // Aim at the collider's geometric centre so homing works correctly for both
        // ground enemies (pivot at feet) and airborne enemies (already elevated).
        Collider  targetCol  = target.GetComponent<Collider>();
        Vector3   targetCenter = targetCol != null ? targetCol.bounds.center : target.transform.position;

        Vector3 initialDir = homingDelay > 0f
            ? Vector3.up
            : (targetCenter - origin).normalized;

        PlayerProjectile proj = Create(origin, initialDir, damage, bounces, sizeMultiplier, speedMultiplier, color ?? new Color(0.2f, 0.65f, 1f));
        proj._target               = target;
        proj.homingTurnRate        = homingTurnRate;
        proj._homingDelay          = homingDelay;
        proj._proximityFuseRadius  = proximityFuseRadius;
        proj.transform.rotation    = Quaternion.FromToRotation(Vector3.up, initialDir);
    }

    // -------------------------------------------------------------------------
    // Factory — ballistic (direction-based, no homing)
    // -------------------------------------------------------------------------

    /// <summary>
    /// Spawns a non-homing bolt that travels in <paramref name="direction"/> with no steering.
    /// </summary>
    public static void Spawn(
        Vector3  origin,
        Vector3  direction,
        float    damage,
        int      bounces         = 0,
        float    sizeMultiplier  = 1f,
        float    speedMultiplier = 1f,
        Color?   color           = null)
    {
        Vector3 dir = direction.normalized;
        PlayerProjectile proj = Create(origin, dir, damage, bounces, sizeMultiplier, speedMultiplier, color ?? new Color(0.2f, 0.65f, 1f));
        proj._target = null;   // no homing
        proj.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
    }

    // -------------------------------------------------------------------------
    // Shared factory helper
    // -------------------------------------------------------------------------

    private static PlayerProjectile Create(
        Vector3 origin,
        Vector3 direction,
        float   damage,
        int     bounces,
        float   sizeMultiplier,
        float   speedMultiplier,
        Color   boltColor)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        obj.name = "BlasterBolt";
        obj.transform.position   = origin;
        obj.transform.localScale = new Vector3(0.04f, 0.9f, 0.04f) * sizeMultiplier;

        Renderer r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            Material mat = r.material;
            mat.color = boltColor;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", boltColor);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", boltColor * 2.5f);
            }
        }

        Collider col = obj.GetComponent<Collider>();
        if (col != null) Destroy(col);

        PlayerProjectile proj = obj.AddComponent<PlayerProjectile>();
        proj._direction = direction;
        proj._damage    = damage;
        proj.bounces    = bounces;
        proj.speed     *= speedMultiplier;
        return proj;
    }

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Update()
    {
        if (_hit) return;

        // --- Homing steering ---
        if (_target != null && _elapsed >= _homingDelay)
        {
            // Aim at collider bounds centre for accuracy on both ground and airborne enemies.
            Collider  col      = _target.GetComponent<Collider>();
            Vector3   aimPt    = col != null ? col.bounds.center : _target.transform.position;
            Vector3   toTarget = (aimPt - transform.position).normalized;
            _direction = Vector3.RotateTowards(
                _direction,
                toTarget,
                homingTurnRate * Mathf.Deg2Rad * Time.deltaTime,
                0f);
            transform.rotation = Quaternion.FromToRotation(Vector3.up, _direction);
        }

        // --- Movement ---
        transform.position += _direction * speed * Time.deltaTime;

        // --- Lifetime ---
        _elapsed += Time.deltaTime;
        if (_elapsed >= lifetime) { DestroyProjectile(); return; }

        // --- Enemy hit (homing) ---
        if (_target != null)
        {
            Collider col = _target.GetComponent<Collider>();

            // Proximity fuse: detonate when the missile enters the fuse radius around the
            // target centre — prevents overshooting and looping on fast/airborne targets.
            if (_proximityFuseRadius > 0f)
            {
                Vector3 centre = col != null ? col.bounds.center : _target.transform.position;
                if (Vector3.Distance(transform.position, centre) <= _proximityFuseRadius)
                {
                    _target.TakeDamage(_damage);
                    if (_proximityFuseRadius > 0f) SoundManager.PlayAt(SoundEvent.MissileExplode, transform.position);
                    OnHit();
                    return;
                }
            }

            // Fallback: closest-point contact hit
            Vector3 nearest = col != null
                ? col.ClosestPoint(transform.position)
                : _target.transform.position;

            if (Vector3.Distance(transform.position, nearest) <= hitRadius)
            {
                _target.TakeDamage(_damage);
                OnHit();
                return;
            }
        }

        // --- Terrain (ground) hit ---
        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null)
        {
            float groundY = terrain.SampleHeight(transform.position) + terrain.transform.position.y;
            if (transform.position.y <= groundY + 0.15f) { DestroyProjectile(); return; }
        }

        // --- World geometry hit ---
        Collider[] overlaps = Physics.OverlapSphere(transform.position, 0.2f);
        foreach (Collider c in overlaps)
        {
            if (c.GetComponent<EnemyBase>() != null) continue;
            if (c.GetComponentInParent<GroundPlayerStats>() != null) continue;
            DestroyProjectile();
            return;
        }
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private void OnHit()
    {
        if (bounces > 0)
        {
            bounces--;
            EnemyBase next = FindNextTarget();
            if (next != null) { _target = next; return; }
        }
        DestroyProjectile();
    }

    private void DestroyProjectile()
    {
        if (_hit) return;
        _hit = true;
        Destroy(gameObject);
    }

    private EnemyBase FindNextTarget()
    {
        EnemyBase[] enemies    = FindObjectsOfType<EnemyBase>();
        EnemyBase   closest    = null;
        float       closestSqD = float.MaxValue;

        foreach (EnemyBase e in enemies)
        {
            if (e == _target) continue;
            float sqD = (e.transform.position - transform.position).sqrMagnitude;
            if (sqD < closestSqD) { closestSqD = sqD; closest = e; }
        }
        return closest;
    }
}
