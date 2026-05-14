using UnityEngine;

/// <summary>
/// Slow-moving plasma projectile fired by PlasmaCannon.
/// Travels in a straight line and detonates on contact with any enemy or geometry,
/// dealing damage to all enemies within <see cref="splashRadius"/>.
///
/// Visual: large bright-blue sphere with strong emission and a slow pulse — styled
/// after the plasma bolts from the Battle of Naboo.
///
/// Explosion: reuses the particle prefab assigned to <see cref="ExplosionPrefab"/>.
/// Set this once from PlasmaCannon.OnWeaponStart by assigning the same prefab
/// used by ShipExplosionHandler in the space scene.
/// </summary>
public class PlasmaOrb : MonoBehaviour
{
    /// <summary>
    /// Assign the explosion particle prefab here (same asset as ShipExplosionHandler.explosionPrefab).
    /// PlasmaCannon sets this automatically from its Inspector field on weapon start.
    /// </summary>
    public static GameObject ExplosionPrefab;

    public float splashRadius = 5f;
    public float lifetime     = 8f;

    private static readonly Color OrbColor = new Color(0.15f, 0.5f, 1f);   // Naboo electric blue

    // Gravity applied to the orb each second (u/s²). Gives a satisfying arc drop.
    private const float OrbGravity = 1.8f;

    private Vector3 _velocity;   // full 3-D velocity, gravity accumulated each frame
    private float   _damage;
    private float   _elapsed;
    private bool    _exploded;
    private float   _baseSize;

    // -------------------------------------------------------------------------
    // Factory
    // -------------------------------------------------------------------------

    public static void Spawn(Vector3 origin, Vector3 direction, float damage, float splashRadius, float sizeMultiplier, float speedMultiplier)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = "PlasmaOrb";
        obj.transform.position   = origin;
        obj.transform.localScale = Vector3.one * 1.4f * sizeMultiplier;

        Destroy(obj.GetComponent<Collider>());

        Renderer r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            Material mat = GameAssets.CreatePrimitiveMaterial(OrbColor);
            if (mat != null)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", OrbColor * 4.5f);
                r.material = mat;
            }
        }

        PlasmaOrb orb    = obj.AddComponent<PlasmaOrb>();
        orb._velocity    = direction.normalized * (15f * speedMultiplier);
        orb._damage      = damage;
        orb.splashRadius = splashRadius;
        orb._baseSize    = 1.4f * sizeMultiplier;
    }

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Update()
    {
        if (_exploded) return;

        // Apply gravity and move
        _velocity          += Vector3.down * OrbGravity * Time.deltaTime;
        transform.position += _velocity * Time.deltaTime;

        // Slow roll + gentle size pulse for a living plasma feel
        transform.Rotate(Vector3.up, 55f * Time.deltaTime, Space.World);
        float pulse = _baseSize * (1f + 0.1f * Mathf.Sin(_elapsed * 9f));
        transform.localScale = Vector3.one * pulse;

        _elapsed += Time.deltaTime;
        if (_elapsed >= lifetime) { Destroy(gameObject); return; }

        // Enemy proximity hit
        Collider[] hits = Physics.OverlapSphere(transform.position, 0.55f);
        foreach (Collider c in hits)
        {
            if (c.GetComponent<EnemyBase>() != null) { Explode(); return; }
            if (c.GetComponentInParent<GroundPlayerStats>() != null) continue;
            Explode();
            return;
        }

        // Terrain hit
        Terrain t = Terrain.activeTerrain;
        if (t != null)
        {
            float groundY = t.SampleHeight(transform.position) + t.transform.position.y;
            if (transform.position.y <= groundY + 0.3f) { Explode(); return; }
        }
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private void Explode()
    {
        if (_exploded) return;
        _exploded = true;

        // Damage all enemies in splash radius
        EnemyBase[] enemies = FindObjectsOfType<EnemyBase>();
        foreach (EnemyBase e in enemies)
        {
            if (Vector3.Distance(transform.position, e.transform.position) <= splashRadius)
            {
                e.TakeDamage(_damage);
                DamagePopup.Create(e.transform.position + Vector3.up, Mathf.RoundToInt(_damage));
            }
        }

        SoundManager.PlayAt(SoundEvent.PlasmaExplode, transform.position);

        // Spawn the shared explosion particle effect (same prefab as ship death)
        if (ExplosionPrefab != null)
        {
            GameObject explosion = Instantiate(ExplosionPrefab, transform.position, Quaternion.identity);
            ParticleSystem ps = explosion.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                ps.Play();
                Destroy(explosion, ps.main.duration + ps.main.startLifetime.constantMax);
            }
            else
            {
                Destroy(explosion, 3f);
            }
        }

        Destroy(gameObject);
    }
}
