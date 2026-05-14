using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Populates the DemoScene (space) with drifting asteroids, enemy interceptors,
/// and a WaypointHUD arrow pointing toward the planet.
///
/// Auto-creates via RuntimeInitializeOnLoadMethod when DemoScene is the first
/// scene. SceneTransitionManager.CreateSpaceMenusNextFrame() handles returns
/// from planet by calling Spawn() on the existing instance, or creating one.
/// </summary>
public class SpaceEnemySpawner : MonoBehaviour
{
    [Header("Asteroids")]
    [Tooltip("Number of asteroids scattered through the scene.")]
    public int   asteroidCount       = 30;
    [Tooltip("Spawn radius around the origin.")]
    public float asteroidSpawnRadius = 350f;
    [Tooltip("Minimum asteroid scale.")]
    public float asteroidMinScale    = 3f;
    [Tooltip("Maximum asteroid scale.")]
    public float asteroidMaxScale    = 14f;

    [Header("Interceptors")]
    [Tooltip("Number of interceptor ships spawned.")]
    public int   interceptorCount       = 5;
    [Tooltip("Interceptors spawn this far from origin, in a ring.")]
    public float interceptorSpawnRadius = 380f;

    [Header("Interceptor Model")]
    [Tooltip("Drag the space-flyer prefab here to replace the capsule with the insect model.")]
    public GameObject interceptorModelPrefab;
    [Tooltip("Uniform scale applied to the injected model.")]
    public float      interceptorModelScale  = 3f;
    [Tooltip("Local position offset applied to the model child.")]
    public Vector3    interceptorModelOffset = Vector3.zero;

    // ── Auto-create ───────────────────────────────────────────────────────────

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (SceneManager.GetActiveScene().name != "DemoScene") return;
        if (FindObjectOfType<SpaceEnemySpawner>() != null) return;

        var go = new GameObject("SpaceEnemySpawner");
        go.AddComponent<SpaceEnemySpawner>();
    }

    // ── Unity ─────────────────────────────────────────────────────────────────

    void Start()
    {
        Spawn();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Spawns all space content. Called once on Start.
    /// SceneTransitionManager may call this on a fresh instance when returning
    /// to DemoScene so content is always present.
    /// </summary>
    public void Spawn()
    {
        SpawnAsteroids();
        SpawnInterceptors();
        EnsureWaypointHUD();
        SoundManager.PlayMusic(SoundEvent.MusicSpace);
    }

    // ── Spawning ──────────────────────────────────────────────────────────────

    private void SpawnAsteroids()
    {
        for (int i = 0; i < asteroidCount; i++)
        {
            Vector3 pos = Random.insideUnitSphere * asteroidSpawnRadius;
            pos.y = Mathf.Clamp(pos.y, -80f, 120f);

            // Avoid spawning right on top of the origin (player start area).
            if (pos.magnitude < 40f)
                pos = pos.normalized * 40f;

            float scale = Random.Range(asteroidMinScale, asteroidMaxScale);

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Asteroid";
            go.transform.localScale = Vector3.one * scale;
            go.transform.position   = pos;
            go.transform.rotation   = Random.rotation;

            ApplyRockMaterial(go.GetComponent<Renderer>());

            SpaceAsteroid sa = go.AddComponent<SpaceAsteroid>();
            sa.driftSpeed       = Random.Range(0.5f, 2.5f);
            sa.tumbleSpeed      = Random.Range(8f,  55f);
            sa.collisionDamage  = Mathf.Lerp(10f, 30f, (scale - asteroidMinScale) /
                                              Mathf.Max(asteroidMaxScale - asteroidMinScale, 0.01f));
        }
    }

    private void SpawnInterceptors()
    {
        for (int i = 0; i < interceptorCount; i++)
        {
            float angle = (360f / interceptorCount) * i + Random.Range(-20f, 20f);
            Vector3 pos = Quaternion.Euler(0f, angle, 0f) * Vector3.forward
                          * interceptorSpawnRadius;
            pos.y = Random.Range(-30f, 30f);

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "SpaceInterceptor";
            go.transform.position   = pos;
            go.transform.localScale = Vector3.one;   // keep uniform so child model isn't stretched
            go.transform.rotation   = Quaternion.LookRotation(-pos.normalized);

            // Resize the collider directly so it covers a ship-sized area without a non-uniform parent scale.
            CapsuleCollider cap = go.GetComponent<CapsuleCollider>();
            if (cap != null) { cap.radius = 3.5f; cap.height = 14f; }

            SpaceInterceptor si = go.AddComponent<SpaceInterceptor>();

            // Prefer the serialized field on this component; fall back to GameAssets
            // so auto-created instances (RuntimeInitializeOnLoadMethod) still get the model.
            GameObject modelPrefab = interceptorModelPrefab
                                  ?? GameAssets.Instance?.interceptorModelPrefab;
            if (modelPrefab != null)
            {
                si.modelPrefab = modelPrefab;
                si.modelScale  = interceptorModelPrefab != null
                    ? interceptorModelScale
                    : GameAssets.Instance?.interceptorModelScale ?? interceptorModelScale;
                si.modelOffset = interceptorModelPrefab != null
                    ? interceptorModelOffset
                    : GameAssets.Instance?.interceptorModelOffset ?? interceptorModelOffset;
            }
            else
            {
                // No model assigned — apply the red capsule material as fallback.
                Renderer capR = go.GetComponent<Renderer>();
                if (capR != null)
                {
                    Material mat = GameAssets.CreatePrimitiveMaterial(
                        new Color(0.65f, 0.08f, 0.08f),
                        GameAssets.Instance?.primitiveMaterial);
                    if (mat != null) capR.material = mat;
                }
            }
        }
    }

    private static void EnsureWaypointHUD()
    {
        if (FindObjectOfType<WaypointHUD>() != null) return;
        var go = new GameObject("WaypointHUD");
        go.AddComponent<WaypointHUD>();
    }

    // ── Material helpers ──────────────────────────────────────────────────────

    private static void ApplyRockMaterial(Renderer r)
    {
        if (r == null) return;
        Color c = new Color(
            Random.Range(0.22f, 0.38f),
            Random.Range(0.16f, 0.28f),
            Random.Range(0.10f, 0.20f));
        Material src = GameAssets.Instance?.asteroidMaterial;
        Material mat = src != null ? new Material(src) : r.material;
        mat.color = c;
        if (mat.HasProperty("_BaseColor"))   mat.SetColor("_BaseColor",  c);
        if (mat.HasProperty("_Metallic"))    mat.SetFloat("_Metallic",   0.05f);
        if (mat.HasProperty("_Smoothness"))  mat.SetFloat("_Smoothness", 0.15f);
        r.material = mat;
    }
}
