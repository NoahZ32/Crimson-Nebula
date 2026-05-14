using UnityEngine;

/// <summary>
/// Enemy interceptor in the space scene.
/// Patrols until it detects the player ship, then chases → orbits → fires.
/// Avoids the planet entry zone so it never flies into the landing trigger.
/// Optionally uses an injected model prefab (set modelPrefab before Start).
/// Call TakeDamage() or tag projectiles "Projectile" to destroy it.
/// Spawned by SpaceEnemySpawner.
/// </summary>
public class SpaceInterceptor : MonoBehaviour
{
    [Header("Movement")]
    public float chaseSpeed  = 105f;
    public float orbitRadius = 50f;
    public float orbitSpeed  = 20f;

    [Header("Detection")]
    public float chaseRange  = 600f;

    [Header("Combat")]
    public float health           = 50f;
    public float shootInterval    = 2.8f;
    public float projectileSpeed  = 130f;
    public float projectileDamage = 20f;
    public Color projectileColor  = new Color(1.0f, 0.35f, 0.0f);

    // ── Model injection (set by SpaceEnemySpawner before Start) ──────────────
    [HideInInspector] public GameObject modelPrefab;
    [HideInInspector] public float      modelScale  = 3f;
    [HideInInspector] public Vector3    modelOffset = Vector3.zero;

    // ── Runtime ───────────────────────────────────────────────────────────────

    private Transform   _player;
    private PlayerStats _playerStats;

    private Transform _planetTransform;
    private float     _planetAvoidRadius;

    private float   _orbitAngle;
    private float   _nextShootTime;
    private Vector3 _patrolTarget;
    private float   _patrolTimer;

    private enum State { Patrol, Chase, Orbit }
    private State _state = State.Patrol;

    // ── Unity ─────────────────────────────────────────────────────────────────

    void Start()
    {
        _orbitAngle = Random.Range(0f, Mathf.PI * 2f);

        // Ship2 prefab is tagged Untagged, so find by component instead of tag.
        PlayerStats ps = FindObjectOfType<PlayerStats>();
        if (ps != null)
        {
            _player      = ps.transform;
            _playerStats = ps;
        }

        PlanetEntryTrigger pet = FindObjectOfType<PlanetEntryTrigger>();
        if (pet != null)
        {
            _planetTransform = pet.transform;
            // Read the trigger radius from the SphereCollider the trigger sets up.
            SphereCollider sc = pet.GetComponent<SphereCollider>();
            float triggerRadius = sc != null ? sc.radius : 50f;
            _planetAvoidRadius  = triggerRadius * 2.5f;
        }

        SetNewPatrolTarget();
        SetupModel();
    }

    void Update()
    {
        if (_player == null) return;

        float dist = Vector3.Distance(transform.position, _player.position);

        // ── State machine ────────────────────────────────────────────────────
        switch (_state)
        {
            case State.Patrol:
                if (dist < chaseRange) _state = State.Chase;
                break;
            case State.Chase:
                if (dist <= orbitRadius * 1.3f) _state = State.Orbit;
                else if (dist > chaseRange * 1.6f) _state = State.Patrol;
                break;
            case State.Orbit:
                if (dist > orbitRadius * 2.5f) _state = State.Chase;
                break;
        }

        // ── Behaviour ────────────────────────────────────────────────────────
        switch (_state)
        {
            case State.Patrol: DoPatrol(); break;
            case State.Chase:  DoChase();  break;
            case State.Orbit:
                DoOrbit();
                if (Time.time >= _nextShootTime)
                {
                    Shoot();
                    _nextShootTime = Time.time + shootInterval;
                }
                break;
        }

        // Clamp position away from planet after every move.
        transform.position = ClampFromPlanet(transform.position);

        if (_state != State.Patrol)
            transform.LookAt(_player.position);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void TakeDamage(float damage)
    {
        health -= damage;
        if (health <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.tag == "Projectile")
        {
            TakeDamage(25f);
            Destroy(other.gameObject);
        }
    }

    void OnCollisionEnter(Collision col)
    {
        float impact = col.relativeVelocity.magnitude;
        if (impact > 15f)
            TakeDamage(impact * 1.5f);
    }

    // ── Model ─────────────────────────────────────────────────────────────────

    private void SetupModel()
    {
        if (modelPrefab == null) return;

        // Hide the capsule primitive — model replaces it visually.
        Renderer capsuleRenderer = GetComponent<Renderer>();
        if (capsuleRenderer != null) capsuleRenderer.enabled = false;

        GameObject model = Instantiate(modelPrefab, transform);
        model.name = "Visual";
        model.transform.localPosition = modelOffset;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale    = Vector3.one;   // use prefab's own scale; parent must be uniform

        // Strip physics components baked into the prefab so they don't
        // fight with the interceptor's own movement.
        foreach (Collider c in model.GetComponentsInChildren<Collider>(true))
            Destroy(c);
        foreach (Rigidbody rb in model.GetComponentsInChildren<Rigidbody>(true))
            Destroy(rb);

        // FlyWingFlap (if present on the prefab) keeps animating automatically.
    }

    // ── Movement ─────────────────────────────────────────────────────────────

    private void DoPatrol()
    {
        _patrolTimer -= Time.deltaTime;
        transform.position = Vector3.MoveTowards(
            transform.position, _patrolTarget, chaseSpeed * 0.25f * Time.deltaTime);

        if (_patrolTimer <= 0f ||
            Vector3.Distance(transform.position, _patrolTarget) < 8f)
            SetNewPatrolTarget();
    }

    private void DoChase()
    {
        transform.position = Vector3.MoveTowards(
            transform.position, _player.position, chaseSpeed * Time.deltaTime);
    }

    private void DoOrbit()
    {
        _orbitAngle += (orbitSpeed / orbitRadius) * Time.deltaTime;

        Vector3 target = _player.position + new Vector3(
            Mathf.Cos(_orbitAngle) * orbitRadius,
            Mathf.Sin(_orbitAngle * 0.5f) * 20f,
            Mathf.Sin(_orbitAngle) * orbitRadius);

        transform.position = Vector3.MoveTowards(
            transform.position, target, chaseSpeed * Time.deltaTime);
    }

    // ── Planet avoidance ─────────────────────────────────────────────────────

    /// <summary>
    /// If pos is inside the planet's exclusion sphere, push it back to the surface.
    /// </summary>
    private Vector3 ClampFromPlanet(Vector3 pos)
    {
        if (_planetTransform == null) return pos;
        Vector3 toPlanet = pos - _planetTransform.position;
        if (toPlanet.magnitude < _planetAvoidRadius)
            return _planetTransform.position + toPlanet.normalized * _planetAvoidRadius;
        return pos;
    }

    /// <summary>
    /// Generates a patrol target that is outside the planet exclusion zone.
    /// Retries up to 10 times, then picks the last candidate anyway.
    /// </summary>
    private void SetNewPatrolTarget()
    {
        Vector3 candidate = Vector3.zero;
        for (int i = 0; i < 10; i++)
        {
            candidate = transform.position + Random.insideUnitSphere * 250f;
            candidate.y = Mathf.Clamp(candidate.y, -100f, 150f);

            bool tooClose = _planetTransform != null &&
                            Vector3.Distance(candidate, _planetTransform.position) < _planetAvoidRadius;
            if (!tooClose) break;
        }
        _patrolTarget = candidate;
        _patrolTimer  = Random.Range(4f, 10f);
    }

    // ── Combat ────────────────────────────────────────────────────────────────

    private void AddProjectileEffects(GameObject proj)
    {
        // Emission on mesh renderer
        Renderer r = proj.GetComponentInChildren<Renderer>();
        if (r != null)
        {
            Material mat = GameAssets.CreateProjectileMaterial(projectileColor);
            if (mat != null) r.material = mat;
        }

        // Trail
        TrailRenderer trail        = proj.AddComponent<TrailRenderer>();
        trail.time                 = 0.30f;
        trail.startWidth           = 0.40f;
        trail.endWidth             = 0f;
        trail.minVertexDistance    = 0.05f;
        trail.shadowCastingMode    = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows       = false;
        trail.generateLightingData = false;

        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(projectileColor, 0f),
                new GradientColorKey(projectileColor, 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.9f, 0f),
                new GradientAlphaKey(0f,   1f)
            }
        );
        trail.colorGradient = grad;

        Material trailMat = GameAssets.CreateTrailMaterial(projectileColor);
        if (trailMat != null) trail.material = trailMat;
    }

    private void Shoot()
    {
        Vector3 dir    = (_player.position - transform.position).normalized;
        Vector3 origin = transform.position + dir * 10f;  // spawn well outside capsule

        GameObject prefab = GameAssets.Instance?.interceptorProjectilePrefab;

        if (prefab != null)
        {
            // Prefab path: all materials/components are pre-configured in the editor.
            // The prefab is serialized so the build always bundles it — no shader issues.
            GameObject proj = Instantiate(prefab, origin, Quaternion.LookRotation(dir));

            Rigidbody rb = proj.GetComponent<Rigidbody>();
            if (rb == null) rb = proj.AddComponent<Rigidbody>();
            rb.useGravity     = false;
            rb.linearVelocity = dir * projectileSpeed;

            SpaceProjectileDamage spd = proj.GetComponent<SpaceProjectileDamage>();
            if (spd == null) spd = proj.AddComponent<SpaceProjectileDamage>();
            spd.damage = projectileDamage;

            Destroy(proj, 6f);
        }
        else
        {
            // Fallback: runtime primitive (editor / quick test only).
            GameObject proj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            proj.name = "SpaceInterceptorProjectile";
            proj.transform.position   = origin;
            proj.transform.localScale = Vector3.one * 0.8f;

            SphereCollider sc = proj.GetComponent<SphereCollider>();
            if (sc == null) sc = proj.AddComponent<SphereCollider>();
            sc.isTrigger = true;

            Rigidbody rb = proj.AddComponent<Rigidbody>();
            rb.useGravity     = false;
            rb.linearVelocity = dir * projectileSpeed;

            Renderer r = proj.GetComponent<Renderer>();
            if (r != null)
            {
                Material mat = GameAssets.CreateProjectileMaterial(projectileColor);
                if (mat != null) r.material = mat;
            }

            SpaceProjectileDamage spd = proj.AddComponent<SpaceProjectileDamage>();
            spd.damage = projectileDamage;

            AddProjectileEffects(proj);
            Destroy(proj, 6f);
        }
    }
}
