using UnityEngine;

/// <summary>
/// Procedural terrain generator for PlanetOneSurface.
/// Add this component to an empty GameObject in the scene.
/// SceneTransitionManager will call Generate() with a random seed on each run.
/// </summary>
public class TerrainGenerator : MonoBehaviour
{
    [Header("Terrain Dimensions")]
    [Tooltip("World-space width (X) of the terrain in metres.")]
    public float worldSizeX = 200f;
    [Tooltip("World-space length (Z) of the terrain in metres.")]
    public float worldSizeZ = 200f;
    [Tooltip("Maximum height of the terrain in metres.")]
    public float maxHeight = 50f;
    [Tooltip("Heightmap resolution — must be 2^n + 1 (e.g. 129, 257, 513).")]
    public int heightmapResolution = 257;

    [Header("Noise Layers")]
    [Tooltip("Large rolling hills.")]
    public float baseScale = 0.008f;
    [Tooltip("Mid-frequency bumps.")]
    public float detailScale = 0.04f;
    [Tooltip("Fine surface roughness.")]
    public float microScale = 0.12f;

    [Header("Layer Weights")]
    [Range(0f, 1f)] public float baseWeight   = 0.60f;
    [Range(0f, 1f)] public float detailWeight = 0.28f;
    [Range(0f, 1f)] public float microWeight  = 0.12f;

    [Header("Center Flattening")]
    [Tooltip("Radius (in heightmap pixels) of the flat combat arena at spawn.")]
    public float flattenRadius = 40f;
    [Tooltip("How aggressively the centre is flattened. 0 = no flatten, 1 = fully flat.")]
    [Range(0f, 1f)] public float flattenStrength = 0.85f;

    [Header("Terrain Shader")]
    [Tooltip("Create a Material using the 'Universal Render Pipeline/Terrain/Lit' shader and assign it here. " +
             "This sets the terrain renderer AND bundles the terrain shader into the build. " +
             "Without this the terrain is invisible in standalone builds.")]
    public Material terrainLitMaterial;

    [Header("Placeholder Texture")]
    [Tooltip("Assign Tile_CheckerBoard_BW here in the Inspector (drag the Material — texture is extracted automatically).")]
    public Material terrainMaterial;

    [Tooltip("How many metres wide/tall one texture tile is across the terrain surface.")]
    public Vector2 textureTileSize = new Vector2(10f, 10f);

    // The seed is set each run by SceneTransitionManager so every planet is unique.
    [HideInInspector] public int seed = 0;

    private Terrain _terrain;
    private TerrainData _terrainData;

    // -------------------------------------------------------------------------
    // Public API
    // -------------------------------------------------------------------------

    /// <summary>
    /// The Terrain component produced by the last Generate() call.
    /// Available immediately after Generate() returns.
    /// </summary>
    public Terrain GeneratedTerrain => _terrain;

    /// <summary>
    /// The boss arena exclusion radius in world-space metres.
    /// WorldSpawner uses this to keep spawns outside the flattened centre.
    /// Formula: (flattenRadius / (heightmapResolution - 1)) * worldSizeX
    /// </summary>
    public float ArenaCenterRadiusWorld =>
        (flattenRadius / (heightmapResolution - 1)) * worldSizeX;

    /// <summary>
    /// Fired after terrain is fully built. Passes the generated Terrain component.
    /// Subscribe before calling Generate() if you need the callback.
    /// </summary>
    public event System.Action<Terrain> OnTerrainGenerated;

    /// <summary>
    /// Called by SceneTransitionManager after PlanetOneSurface loads.
    /// Tears down any previous terrain and rebuilds from scratch.
    /// </summary>
    public void Generate()
    {
        DestroyExistingTerrain();
        BuildTerrain();
        OnTerrainGenerated?.Invoke(_terrain);
    }

    // -------------------------------------------------------------------------
    // Internal
    // -------------------------------------------------------------------------

    private void DestroyExistingTerrain()
    {
        // Remove any Terrain we created in a previous call.
        if (_terrain != null)
        {
            Destroy(_terrain.gameObject);
            _terrain = null;
        }

        // Destroy ALL Terrain components in the scene — this removes any edit-time
        // placeholder terrain that was placed specifically to force the terrain shader
        // into the build. The procedural terrain replaces it immediately after.
        foreach (Terrain t in FindObjectsOfType<Terrain>())
            Destroy(t.gameObject);

        // Also destroy any leftover placeholder Ground plane in the scene.
        GameObject ground = GameObject.Find("Ground");
        if (ground != null) Destroy(ground);
    }

    private void BuildTerrain()
    {
        // --- TerrainData (heightmap + size) ---
        _terrainData = new TerrainData();
        _terrainData.heightmapResolution = heightmapResolution;
        _terrainData.size = new Vector3(worldSizeX, maxHeight, worldSizeZ);
        _terrainData.SetHeights(0, 0, BuildHeightmap());

        // --- Terrain GameObject ---
        GameObject terrainGO = Terrain.CreateTerrainGameObject(_terrainData);
        terrainGO.name = "ProceduralTerrain";

        // Centre the terrain on the world origin so spawn/exit zones stay correct.
        terrainGO.transform.position = new Vector3(-worldSizeX * 0.5f, 0f, -worldSizeZ * 0.5f);

        _terrain = terrainGO.GetComponent<Terrain>();
        _terrain.drawInstanced = false;    // instanced path broken in D3D12 URP builds
        _terrain.drawHeightmap = true;
        _terrain.heightmapPixelError = 6;

        // Set our serialized TerrainLitMaterial (Assets/Resources/) so the shader
        // is guaranteed bundled. drawInstanced=false avoids the D3D12 instanced
        // path that caused the terrain to draw nothing previously.
        Material tl = terrainLitMaterial ?? Resources.Load<Material>("TerrainLitMaterial");
        if (tl != null) _terrain.materialTemplate = tl;

        ApplyTerrainLayer();

        // Ensure a TerrainCollider exists (CreateTerrainGameObject adds one automatically,
        // but we set the data explicitly to be safe).
        TerrainCollider col = terrainGO.GetComponent<TerrainCollider>();
        if (col != null) col.terrainData = _terrainData;
    }

    private void ApplyTerrainLayer()
    {
        // Extract the diffuse texture from the supplied material.
        // Terrain uses TerrainLayers (splatmap system), not materialTemplate.
        Texture2D diffuse = null;
        if (terrainMaterial != null)
        {
            // URP/Lit stores the albedo in "_BaseMap"; fall back to "_MainTex".
            if (terrainMaterial.HasProperty("_BaseMap"))
                diffuse = terrainMaterial.GetTexture("_BaseMap") as Texture2D;
            if (diffuse == null && terrainMaterial.HasProperty("_MainTex"))
                diffuse = terrainMaterial.GetTexture("_MainTex") as Texture2D;
        }

        // No material assigned — generate a solid-colour alien-surface texture.
        if (diffuse == null)
            diffuse = MakeAlienSurfaceTexture();

        TerrainLayer layer = new TerrainLayer();
        layer.diffuseTexture = diffuse;
        layer.tileSize       = textureTileSize;
        layer.tileOffset     = Vector2.zero;

        // Two-layer blend: base rust/ochre + darker rock highlights.
        TerrainLayer rockLayer = new TerrainLayer();
        rockLayer.diffuseTexture = MakeRockTexture();
        rockLayer.tileSize       = textureTileSize * 0.35f;   // finer tile for detail
        rockLayer.tileOffset     = Vector2.zero;

        _terrainData.terrainLayers = new TerrainLayer[] { layer, rockLayer };

        // Paint the rock layer at higher elevation using the alpha splatmap.
        PaintRockAtElevation();
    }

    /// <summary>
    /// Blends the rock layer (index 1) onto steep/high terrain across the
    /// entire alphamap. Builds a fresh array (never relies on GetAlphamaps
    /// returning pre-initialised data) to guarantee full-map coverage.
    /// </summary>
    private void PaintRockAtElevation()
    {
        int alphaRes = _terrainData.alphamapResolution;
        int hmRes    = _terrainData.heightmapResolution;

        // Sample the full heightmap once.
        float[,] heights = _terrainData.GetHeights(0, 0, hmRes, hmRes);

        // Build the splatmap from scratch — never GetAlphamaps first, which can
        // return zero-initialised data before Unity finishes setting up the layers.
        float[,,] maps = new float[alphaRes, alphaRes, 2];

        for (int z = 0; z < alphaRes; z++)
        for (int x = 0; x < alphaRes; x++)
        {
            // Map alphamap texel → heightmap sample (clamped for safety).
            int hx = Mathf.Clamp(Mathf.RoundToInt((float)x / (alphaRes - 1) * (hmRes - 1)), 0, hmRes - 1);
            int hz = Mathf.Clamp(Mathf.RoundToInt((float)z / (alphaRes - 1) * (hmRes - 1)), 0, hmRes - 1);
            float h = heights[hz, hx];

            // Rock strength grows quadratically above 40 % elevation.
            float rock = Mathf.Clamp01((h - 0.40f) / 0.35f);
            rock = rock * rock;

            maps[z, x, 0] = 1f - rock;   // alien dust
            maps[z, x, 1] = rock;         // dark basalt rock
        }

        _terrainData.SetAlphamaps(0, 0, maps);
    }

    /// <summary>Burnt-ochre alien dust — a 4×4 noise texture so it's not flat solid colour.</summary>
    private static Texture2D MakeAlienSurfaceTexture()
    {
        const int S = 4;
        var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float n = Mathf.PerlinNoise(x * 0.7f, y * 0.7f);
            t.SetPixel(x, y, new Color(
                0.50f + n * 0.12f,   // R: warm orange-red
                0.26f + n * 0.08f,   // G: muted
                0.10f + n * 0.04f,   // B: very little
                1f));
        }
        t.Apply();
        t.wrapMode = TextureWrapMode.Repeat;
        return t;
    }

    /// <summary>Dark basalt rock for higher elevations.</summary>
    private static Texture2D MakeRockTexture()
    {
        const int S = 4;
        var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float n = Mathf.PerlinNoise(x * 1.3f + 5f, y * 1.3f + 5f);
            t.SetPixel(x, y, new Color(
                0.18f + n * 0.08f,
                0.14f + n * 0.06f,
                0.12f + n * 0.05f,
                1f));
        }
        t.Apply();
        t.wrapMode = TextureWrapMode.Repeat;
        return t;
    }

    private float[,] BuildHeightmap()
    {
        int res = heightmapResolution;
        float[,] heights = new float[res, res];

        // Seeded random offset so each run looks different.
        Random.InitState(seed);
        Vector2 offset = new Vector2(Random.Range(0f, 9999f), Random.Range(0f, 9999f));

        Vector2 centre = new Vector2(res * 0.5f, res * 0.5f);

        for (int z = 0; z < res; z++)
        for (int x = 0; x < res; x++)
        {
            float nx = x + offset.x;
            float nz = z + offset.y;

            // --- Domain warp: bend sample coords to break grid regularity ---
            float warpX = Mathf.PerlinNoise(nx * 0.005f + 100f, nz * 0.005f) * 25f;
            float warpZ = Mathf.PerlinNoise(nx * 0.005f,        nz * 0.005f + 100f) * 25f;
            nx += warpX;
            nz += warpZ;

            // --- Three-octave noise blend ---
            float h = Mathf.PerlinNoise(nx * baseScale,   nz * baseScale)   * baseWeight
                    + Mathf.PerlinNoise(nx * detailScale, nz * detailScale) * detailWeight
                    + Mathf.PerlinNoise(nx * microScale,  nz * microScale)  * microWeight;

            // --- Flatten centre (spawn arena) with a smooth radial falloff ---
            float dist      = Vector2.Distance(new Vector2(x, z), centre);
            float flatFactor = Mathf.Clamp01(dist / flattenRadius);
            flatFactor = Mathf.SmoothStep(0f, 1f, flatFactor);  // ease in/out
            h = Mathf.Lerp(0.1f, h, Mathf.Lerp(1f - flattenStrength, 1f, flatFactor));

            heights[z, x] = Mathf.Clamp01(h);
        }

        return heights;
    }

    // -------------------------------------------------------------------------
    // Editor helper — right-click the component → Generate (Preview in Editor)
    // -------------------------------------------------------------------------
    [ContextMenu("Generate (Editor Preview)")]
    private void GenerateEditorPreview()
    {
        seed = Random.Range(0, 99999);
        Generate();
        Debug.Log($"[TerrainGenerator] Generated with seed {seed}");
    }
}
