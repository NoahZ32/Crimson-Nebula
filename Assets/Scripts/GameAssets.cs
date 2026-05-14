using UnityEngine;

/// <summary>
/// Persistent singleton that holds every asset reference needed at runtime so the
/// Unity build system bundles them automatically.
///
/// Setup (do once):
///   1. Add a GameObject named "GameAssets" to DemoScene.
///   2. Attach this component.
///   3. Assign each Material slot in the Inspector — create the materials via
///      Assets > Create > Material and set their shader in the Inspector:
///        - projectileMaterial  : Universal Render Pipeline/Lit  (enable Emission)
///        - trailMaterial       : Universal Render Pipeline/Particles/Unlit (Fade surface)
///        - asteroidMaterial    : Universal Render Pipeline/Lit
///        - primitiveMaterial   : Universal Render Pipeline/Lit
///   4. Assign interceptorModelPrefab, groundEnemy1ModelPrefab, etc. from Project.
///
/// DontDestroyOnLoad keeps it alive when transitioning to PlanetOneSurface.
/// All other scripts access it via GameAssets.Instance — never via Find().
/// </summary>
public class GameAssets : MonoBehaviour
{
    public static GameAssets Instance { get; private set; }

    // ── Materials ─────────────────────────────────────────────────────────────

    [Header("Shared Materials (assign in Inspector)")]
    [Tooltip("Base URP Lit material for all enemy/boss projectiles. Enable Emission in the material.")]
    public Material projectileMaterial;

    [Tooltip("URP Particles/Unlit (Fade) material for all projectile trail renderers.")]
    public Material trailMaterial;

    [Tooltip("URP Lit material used for procedural asteroid spheres.")]
    public Material asteroidMaterial;

    [Tooltip("URP Lit material used for enemy primitive fallback visuals (cylinder, capsule, sphere).")]
    public Material primitiveMaterial;

    [Tooltip("URP Lit material used for the boss-spawner disc primitive.")]
    public Material bossMarkerMaterial;

    [Tooltip("Material using the Universal Render Pipeline/Terrain/Lit shader. " +
             "Assign this so the terrain shader is bundled and terrain renders in builds.")]
    public Material terrainLitMaterial;

    // ── Audio ─────────────────────────────────────────────────────────────────

    [Header("Audio")]
    [Tooltip("The SoundEventBank ScriptableObject. Assign here so it is bundled in DemoScene " +
             "and available to SoundManager before WorldSpawner runs.")]
    public SoundEventBank soundEventBank;

    // ── Space interceptor ─────────────────────────────────────────────────────

    [Header("Space Enemy Models")]
    [Tooltip("Mixamo model prefab for space interceptors. " +
             "Matches the SpaceEnemySpawner field — set here so auto-created spawners get it too.")]
    public GameObject interceptorModelPrefab;
    public float      interceptorModelScale  = 3f;
    public Vector3    interceptorModelOffset = Vector3.zero;

    [Header("Space Projectile Prefab")]
    [Tooltip("Prefab fired by space interceptors. Create a sphere with SphereCollider (trigger), " +
             "Rigidbody (no gravity), SpaceProjectileDamage, and your ProjectileMaterial assigned. " +
             "Using a prefab guarantees the material and mesh are bundled in the build.")]
    public GameObject interceptorProjectilePrefab;

    // ── Unity ─────────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns a new Material instance tinted to <paramref name="color"/> with emission enabled.
    /// Uses <see cref="projectileMaterial"/> as the base; falls back to a plain URP Lit shader
    /// if the field is not assigned (Editor play mode will still work but won't be bundled).
    /// </summary>
    public static Material CreateProjectileMaterial(Color color)
    {
        Material src = Instance?.projectileMaterial
                    ?? Resources.Load<Material>("ProjectileMaterial");
        if (src == null) return null;

        Material mat = new Material(src);
        mat.color = color;
        if (mat.HasProperty("_BaseColor"))     mat.SetColor("_BaseColor",   color);
        if (mat.HasProperty("_Metallic"))      mat.SetFloat("_Metallic",    0.45f);
        if (mat.HasProperty("_Smoothness"))    mat.SetFloat("_Smoothness",  0.90f);
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * 1.8f);
        return mat;
    }

    public static Material CreateTrailMaterial(Color color)
    {
        Material src = Instance?.trailMaterial
                    ?? Resources.Load<Material>("TrailMaterial");
        if (src == null) return null;

        Material mat = new Material(src);
        mat.color = color;
        return mat;
    }

    public static Material CreatePrimitiveMaterial(Color color, Material baseMat = null)
    {
        Material src = baseMat
                    ?? Instance?.primitiveMaterial
                    ?? Resources.Load<Material>("PrimitiveMaterial");
        if (src == null) return null;

        Material mat = new Material(src);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        return mat;
    }
}
