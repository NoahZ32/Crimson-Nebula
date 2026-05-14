using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One rarity tier for a chest. Assign a prefab per tier in the inspector.
/// Leave prefab null until the asset is ready — that tier will be skipped silently.
/// </summary>
[System.Serializable]
public struct ChestTier
{
    [Tooltip("Display name for this rarity (e.g. Common, Rare, Legendary).")]
    public string rarityName;
    [Tooltip("Prefab to instantiate for this tier. Leave unassigned until asset is ready.")]
    public GameObject prefab;
    [Tooltip("Relative weight for this tier's rarity roll. " +
             "e.g. Common=50, Uncommon=25, Rare=15, Epic=8, Legendary=2 sums to 100 (percentages). " +
             "Weights are normalised at runtime so the exact total does not matter.")]
    public float spawnWeight;
}

/// <summary>
/// Spawns all world objects and the player after terrain finishes generating.
/// Attach to a GameObject in PlanetOneSurface.
/// SceneTransitionManager calls SpawnAll() once TerrainGenerator.Generate() returns.
///
/// Spawn order:
///   1. Landed ship  — fixed north, mid-map radius
///   2. Boss marker  — centre of the flattened arena
///   3. Chests       — count-based, rarity rolled per chest
///   4. Rocks        — scattered across map
///   5. Trees        — scattered across map
///   6. Player       — last, adjacent to the ship
///
/// All prefab slots are null-safe: unassigned entries are silently skipped so
/// you can wire things up incrementally as assets are acquired.
/// </summary>
public class WorldSpawner : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Inspector
    // -------------------------------------------------------------------------

    [Header("Prefabs")]
    [Tooltip("GroundPlayer prefab to instantiate. Must have the 'Player' tag set.")]
    public GameObject groundPlayerPrefab;

    [Tooltip("Boss spawner / arena marker prefab. Leave null to use a generated primitive.")]
    public GameObject bossSpawnerPrefab;

    [Tooltip("Boss enemy prefab. Leave null — BossSpawnerInteractable will create the boss " +
             "programmatically if this is unassigned.")]
    public GameObject bossPrefab;

    [Tooltip("Mixamo FBX model for the boss. Used when bossPrefab is null. " +
             "Leave null to keep the dark-crimson capsule primitive.")]
    public GameObject bossModelPrefab;

    [Tooltip("Animator controller for the boss model. Reuse PlayerAnimationController.")]
    public RuntimeAnimatorController bossAnimController;

    [Tooltip("Uniform scale applied to the boss model. Match the player model scale (0.01 for Mixamo default).")]
    public float bossModelScale = 3.75f;

    [Tooltip("Landed ship prefab (player's ship on the ground). Leave null until asset is ready.")]
    public GameObject landedShipPrefab;

    [Tooltip("Explosion particle prefab reused by PlasmaOrb on detonation. " +
             "Assign the same prefab used by ShipExplosionHandler in the space scene.")]
    public GameObject plasmaExplosionPrefab;

    [Tooltip("Sound event bank ScriptableObject. Create one via Assets → Create → Crimson Nebula → Sound Event Bank, " +
             "then assign your clips in its Inspector and drag it here.")]
    public SoundEventBank soundEventBank;

    [Header("Ship Placement")]
    [Tooltip("Distance from map centre at which the ship is anchored (due north). " +
             "Keep between the arena edge (~32 m) and _maxSpawnRadius (~90 m).")]
    public float shipSpawnRadius = 60f;

    [Header("Chests")]
    [Tooltip("How many chests to place on the map. Rarity is rolled independently for each one.")]
    public int chestCount = 8;

    [Tooltip("Minimum distance from map centre for all chest spawns.")]
    public float minChestSpawnRadius = 35f;

    [Tooltip("Rarity tiers ordered lowest to highest. " +
             "spawnWeight controls the probability curve — higher weight = more common.")]
    public ChestTier[] chestTiers = new ChestTier[]
    {
        new ChestTier { rarityName = "Common",    spawnWeight = 50f },
        new ChestTier { rarityName = "Uncommon",  spawnWeight = 25f },
        new ChestTier { rarityName = "Rare",      spawnWeight = 15f },
        new ChestTier { rarityName = "Epic",      spawnWeight =  8f },
        new ChestTier { rarityName = "Legendary", spawnWeight =  2f },
    };

    [Header("Spawn Radii (world-space metres from map centre)")]
    [Tooltip("Minimum distance from map centre for rock/tree scatter spawns. " +
             "Should be just outside the boss arena (~20 m).")]
    public float minPropScatterRadius = 20f;

    [Tooltip("How far from the landed ship the player spawns (metres).")]
    public float playerShipBuffer = 5f;

    [Tooltip("How many metres to keep away from the terrain edge for all spawns. " +
             "Max radius = (terrainHalfSize - mapEdgeBuffer), computed at runtime.")]
    public float mapEdgeBuffer = 10f;

    [Header("Rocks")]
    [Tooltip("Pool of rock prefabs — one is chosen at random for each spawn. Leave empty to skip.")]
    public GameObject[] rockPrefabs;
    [Tooltip("How many rocks to scatter across the map.")]
    public int rockCount = 25;

    [Header("Trees")]
    [Tooltip("Pool of tree prefabs — one is chosen at random for each spawn. Leave empty to skip.")]
    public GameObject[] treePrefabs;
    [Tooltip("How many trees to scatter across the map.")]
    public int treeCount = 20;

    [Header("Skybox")]
    [Tooltip("Skybox material applied to RenderSettings when this planet loads. " +
             "Leave null to keep the project default.")]
    public Material skyboxMaterial;

    [Header("Height Offsets")]
    [Tooltip("Extra height above terrain surface for the landed ship specifically. " +
             "Increase if the ship clips into terrain.")]
    public float shipHeightOffset = 1f;
    [Tooltip("Extra height above terrain surface for world props (boss marker, rocks, trees).")]
    public float propHeightOffset = 0.05f;
    [Tooltip("Extra height above terrain surface for chests. " +
             "Set high enough that the chest mesh sits fully above ground regardless of pivot.")]
    public float chestHeightOffset = 1.0f;
    [Tooltip("Extra height above terrain surface for player spawn. " +
             "A small value lets the CharacterController settle naturally.")]
    public float playerHeightOffset = 0.5f;

    [Header("Overlap Prevention")]
    [Tooltip("Minimum distance between any two spawned objects (chests, rocks, ship). " +
             "Increase if small props are clipping into each other.")]
    public float minObjectSeparation = 8f;
    [Tooltip("Minimum distance between any two trees. Trees are scaled 20x so need a larger buffer.")]
    public float minTreeSeparation = 18f;
    [Tooltip("How many times to retry finding a clear position before giving up on that spawn.")]
    public int maxPlacementAttempts = 15;

    // -------------------------------------------------------------------------
    // State
    // -------------------------------------------------------------------------

    private Terrain _terrain;
    private int _planetId;
    private float _maxSpawnRadius;
    private Vector3 _shipSpawnPos;

    // Tracks all placed positions so new spawns can check for overlap.
    private readonly List<(Vector3 pos, float radius)> _placedObjects = new List<(Vector3, float)>();

    // Chest components waiting for player refs to be injected (cleared in SpawnPlayer).
    private readonly List<ChestInteractable> _pendingChests = new List<ChestInteractable>();

    // Boss spawner waiting for player refs — injected in SpawnPlayer().
    private BossSpawnerInteractable _pendingBossSpawner;

    // -------------------------------------------------------------------------
    // Public API
    // -------------------------------------------------------------------------

    /// <summary>
    /// Called by SceneTransitionManager immediately after TerrainGenerator.Generate() returns.
    /// </summary>
    public void SpawnAll(Terrain terrain, int terrainSeed, int planetId = 1)
    {
        _terrain  = terrain;
        _planetId = planetId;

        if (_terrain == null)
        {
            Debug.LogError("[WorldSpawner] SpawnAll() called with a null Terrain reference.");
            return;
        }

        float halfSize = Mathf.Min(_terrain.terrainData.size.x, _terrain.terrainData.size.z) * 0.5f;
        _maxSpawnRadius = halfSize - mapEdgeBuffer;

        _placedObjects.Clear();
        _pendingChests.Clear();

        // Reset all per-run statistics so the victory screen reflects this run only.
        ChestInteractable.ResetChestCount();
        EnemyBase.ResetRunStats();

        if (skyboxMaterial != null)
            RenderSettings.skybox = skyboxMaterial;

        Random.InitState(terrainSeed + 1);

        SpawnLandedShip();
        SpawnBossMarker();
        SpawnChests();
        SpawnRocks();
        SpawnTrees();
        SpawnPlayer();

        // Start the run timer now that the player is in the world.
        GameTimer timer = FindObjectOfType<GameTimer>();
        if (timer != null) timer.StartTimer();
        else Debug.LogWarning("[WorldSpawner] No GameTimer found in scene — add a GameTimer component to a GameObject in PlanetOneSurface.");

        Debug.Log($"[WorldSpawner] World population complete (planetId={planetId}, terrainSeed={terrainSeed}).");
    }

    // -------------------------------------------------------------------------
    // Spawn methods
    // -------------------------------------------------------------------------

    private void SpawnLandedShip()
    {
        if (landedShipPrefab == null) return;

        // Fixed due-north anchor at a mid-map radius so the player has room to move.
        float radius = Mathf.Clamp(shipSpawnRadius, 0f, _maxSpawnRadius);
        _shipSpawnPos = SampleTerrainPoint(0f, radius, shipHeightOffset);
        _placedObjects.Add((_shipSpawnPos, minObjectSeparation));
        Instantiate(landedShipPrefab, _shipSpawnPos, Quaternion.identity);

        Debug.Log($"[WorldSpawner] Landed ship placed at {_shipSpawnPos}");
    }

    private void SpawnBossMarker()
    {
        Vector3 pos = SampleTerrainPoint(0f, 0f, propHeightOffset);
        _placedObjects.Add((pos, minObjectSeparation));

        GameObject marker;
        if (bossSpawnerPrefab != null)
        {
            marker = Instantiate(bossSpawnerPrefab, pos, Quaternion.identity);
            marker.transform.localScale *= 2.5f;
        }
        else
        {
            // Primitive fallback — dark-red disc so the arena centre is visible
            // even without a prefab assigned.
            marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "BossSpawner";
            marker.transform.position   = pos;
            marker.transform.localScale = new Vector3(6f, 0.2f, 6f);

            Renderer r = marker.GetComponent<Renderer>();
            if (r != null)
            {
                Color c = new Color(0.45f, 0.04f, 0.04f);
                Material mat = GameAssets.CreatePrimitiveMaterial(
                    c, GameAssets.Instance?.bossMarkerMaterial);
                if (mat != null) r.material = mat;
            }
        }

        EnsureCollider(marker);
        _pendingBossSpawner = marker.AddComponent<BossSpawnerInteractable>();
        _pendingBossSpawner.bossPrefab         = bossPrefab;
        _pendingBossSpawner.bossModelPrefab    = bossModelPrefab;
        _pendingBossSpawner.bossAnimController = bossAnimController;
        _pendingBossSpawner.bossModelScale     = bossModelScale;

        Debug.Log($"[WorldSpawner] Boss spawner placed at {pos}");
    }

    private void SpawnChests()
    {
        float totalWeight = 0f;
        foreach (ChestTier tier in chestTiers)
            totalWeight += tier.spawnWeight;

        if (totalWeight <= 0f)
        {
            Debug.LogWarning("[WorldSpawner] All chest tier weights are zero — no chests will spawn.");
            return;
        }

        int spawned = 0;
        for (int i = 0; i < chestCount; i++)
        {
            if (!TryGetClearPoint(minChestSpawnRadius, _maxSpawnRadius, 0f,
                    minObjectSeparation, out Vector3 approxPos))
            {
                Debug.LogWarning($"[WorldSpawner] Could not find clear position for chest {i} after {maxPlacementAttempts} attempts.");
                continue;
            }

            ChestTier tier = RollChestRarity(totalWeight);
            if (tier.prefab == null) continue;

            // Use terrain API directly — no Physics.Raycast, no floating-object interference.
            float worldX = approxPos.x;
            float worldZ = approxPos.z;

            float surfaceY = _terrain.SampleHeight(new Vector3(worldX, 0f, worldZ))
                             + _terrain.transform.position.y;

            // Terrain normal for slope alignment — convert world XZ to normalised UV.
            TerrainData td = _terrain.terrainData;
            float normX = Mathf.Clamp01((worldX - _terrain.transform.position.x) / td.size.x);
            float normZ = Mathf.Clamp01((worldZ - _terrain.transform.position.z) / td.size.z);
            Vector3 surfaceNormal = td.GetInterpolatedNormal(normX, normZ);

            // 0.05 u above surface along the normal — flush to terrain, never floating.
            Vector3    spawnPos  = new Vector3(worldX, surfaceY, worldZ) + surfaceNormal * 0.05f;
            Quaternion slopeAlign = Quaternion.FromToRotation(Vector3.up, surfaceNormal);
            Quaternion spawnRot  = slopeAlign * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            GameObject chest = Instantiate(tier.prefab, spawnPos, spawnRot);

            // Remove any stale ChestInteractable baked into the prefab AND its orphaned
            // child objects (ChestIndicator, ChestPriceLabel). DestroyImmediate on a
            // component does NOT destroy child GameObjects, so they must be cleaned up
            // separately — otherwise they inflate the bounds calculation below.
            ChestInteractable stale = chest.GetComponent<ChestInteractable>();
            if (stale != null) DestroyImmediate(stale);
            for (int c = chest.transform.childCount - 1; c >= 0; c--)
            {
                Transform child = chest.transform.GetChild(c);
                if (child.name == "ChestIndicator" || child.name == "ChestPriceLabel")
                    DestroyImmediate(child.gameObject);
            }

            // Shift the chest up so its lowest vertex sits just above the terrain surface.
            // Bounds are now clean (no orphaned children inflating the box).
            Renderer[] chestRenderers = chest.GetComponentsInChildren<Renderer>();
            if (chestRenderers.Length > 0)
            {
                Bounds bounds = chestRenderers[0].bounds;
                for (int r = 1; r < chestRenderers.Length; r++)
                    bounds.Encapsulate(chestRenderers[r].bounds);

                float lift = (surfaceY + 0.05f) - bounds.min.y;
                chest.transform.position += Vector3.up * lift;
            }

            EnsureCollider(chest);
            _pendingChests.Add(chest.AddComponent<ChestInteractable>());

            spawned++;
            Debug.Log($"[WorldSpawner] Spawned {tier.rarityName} chest at {spawnPos}");
        }

        Debug.Log($"[WorldSpawner] Spawned {spawned}/{chestCount} chest(s).");
    }

    private ChestTier RollChestRarity(float totalWeight)
    {
        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;
        foreach (ChestTier tier in chestTiers)
        {
            cumulative += tier.spawnWeight;
            if (roll < cumulative)
                return tier;
        }
        return chestTiers[chestTiers.Length - 1];
    }

    private void SpawnRocks()
    {
        if (rockPrefabs == null || rockPrefabs.Length == 0) return;

        for (int i = 0; i < rockCount; i++)
        {
            GameObject prefab = rockPrefabs[Random.Range(0, rockPrefabs.Length)];
            if (prefab == null) continue;

            if (!TryGetClearPoint(minPropScatterRadius, _maxSpawnRadius, propHeightOffset,
                    minObjectSeparation, out Vector3 pos))
                continue;

            Quaternion rot = Quaternion.Euler(
                Random.Range(-10f, 10f),
                Random.Range(0f, 360f),
                Random.Range(-10f, 10f));
            GameObject rock = Instantiate(prefab, pos, rot);
            rock.transform.localScale *= 3f;
            EnsureCollider(rock);
        }

        Debug.Log($"[WorldSpawner] Scattered {rockCount} rock(s).");
    }

    private void SpawnTrees()
    {
        if (treePrefabs == null || treePrefabs.Length == 0) return;

        for (int i = 0; i < treeCount; i++)
        {
            GameObject prefab = treePrefabs[Random.Range(0, treePrefabs.Length)];
            if (prefab == null) continue;

            if (!TryGetClearPoint(minPropScatterRadius, _maxSpawnRadius, propHeightOffset,
                    minTreeSeparation, out Vector3 pos))
                continue;

            Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            GameObject tree = Instantiate(prefab, pos, rot);
            tree.transform.localScale *= 20f;
        }

        Debug.Log($"[WorldSpawner] Scattered {treeCount} tree(s).");
    }

    private void SpawnPlayer()
    {
        if (groundPlayerPrefab == null)
        {
            Debug.LogWarning("[WorldSpawner] groundPlayerPrefab is not assigned — player will not spawn.");
            return;
        }

        float angle = Random.Range(0f, Mathf.PI * 2f);
        float offsetX = _shipSpawnPos.x + Mathf.Cos(angle) * playerShipBuffer;
        float offsetZ = _shipSpawnPos.z + Mathf.Sin(angle) * playerShipBuffer;
        Vector3 pos = SampleTerrainPoint(offsetX, offsetZ, playerHeightOffset);
        GameObject player = Instantiate(groundPlayerPrefab, pos, Quaternion.identity);

        GroundCameraController camCtrl = player.GetComponentInChildren<GroundCameraController>();
        if (camCtrl != null)
            player.GetComponent<GroundPlayerController>()?.SetCamera(camCtrl);
        else
            Debug.LogWarning("[WorldSpawner] No GroundCameraController found inside GroundPlayer prefab.");

        // Ensure GroundPlayerStats is present (safe to call even if prefab already has it).
        if (player.GetComponent<GroundPlayerStats>() == null)
            player.AddComponent<GroundPlayerStats>();

        GroundPlayerStats stats = player.GetComponent<GroundPlayerStats>();

        // Ensure BlasterPistol is present — default weapon in slot 0.
        if (player.GetComponent<BlasterPistol>() == null)
            player.AddComponent<BlasterPistol>();

        BlasterPistol blaster = player.GetComponent<BlasterPistol>();

        // Ensure WeaponManager is present and initialised with slot 0 (BlasterPistol).
        WeaponManager wm = player.GetComponent<WeaponManager>();
        if (wm == null) wm = player.AddComponent<WeaponManager>();
        wm.Init(stats, blaster);

        // Publish shared prefab refs used by runtime-spawned weapon components.
        // These are set here because AddComponent<T>() at runtime doesn't carry
        // serialized Inspector values from any prefab.
        PlasmaOrb.ExplosionPrefab = plasmaExplosionPrefab;

        // Create or find the SoundManager singleton and hand it the clip bank.
        if (SoundManager.Instance == null)
            new GameObject("SoundManager").AddComponent<SoundManager>();
        SoundManager.Instance.SetBank(soundEventBank);
        SoundManager.PlayMusic(SoundEvent.MusicGround);

        // Ensure the pause menu exists (handles Escape key; game-over HUD auto-creates on death).
        if (FindObjectOfType<GroundPauseHUD>() == null)
            new GameObject("GroundPauseHUD").AddComponent<GroundPauseHUD>();

        // Ensure the level-up choice UI exists (subscribes to GroundPlayerStats.OnLevelUp).
        if (FindObjectOfType<LevelUpChoiceUI>() == null)
            new GameObject("LevelUpChoiceUI").AddComponent<LevelUpChoiceUI>();

        // Ensure the item inventory UI exists (Tab to toggle).
        if (FindObjectOfType<ItemInventoryUI>() == null)
            new GameObject("ItemInventoryUI").AddComponent<ItemInventoryUI>();

        // Inject player + camera references into every chest that was spawned this run.
        // This bypasses any tag/Camera.main issues — WorldSpawner already has the objects.
        Camera playerCam = player.GetComponentInChildren<Camera>();
        int chestRefCount = _pendingChests.Count;
        foreach (ChestInteractable ci in _pendingChests)
        {
            if (ci != null)
                ci.SetRefs(player.transform, stats, playerCam);
        }
        _pendingChests.Clear();

        if (playerCam == null)
            Debug.LogWarning("[WorldSpawner] No Camera found inside GroundPlayer prefab — chest targeting will fall back to tag search.");

        // Inject player refs (and optional boss model) into boss spawner.
        if (_pendingBossSpawner != null)
            _pendingBossSpawner.SetRefs(player.transform, stats,
                bossModelOverride:  bossModelPrefab,
                animOverride:       bossAnimController,
                modelScaleOverride: bossModelScale);

        // Create the exit zone adjacent to the landed ship and hand it the player ref.
        SpawnExitZone(player.transform);

        Debug.Log($"[WorldSpawner] Player spawned at {pos}. Injected refs into {chestRefCount} chest(s).");
    }

    private void SpawnExitZone(Transform playerTransform)
    {
        // Place the exit zone at the landed ship position so returning to the
        // ship is the natural gesture for leaving the planet.
        GameObject exitObj = new GameObject("PlanetExitZone");
        exitObj.transform.position = _shipSpawnPos + Vector3.up;

        // [RequireComponent(typeof(BoxCollider))] on PlanetExitZone means Unity
        // automatically adds the BoxCollider before adding PlanetExitZone.
        PlanetExitZone zone = exitObj.AddComponent<PlanetExitZone>();
        zone.SetRefs(playerTransform);

        BoxCollider col = exitObj.GetComponent<BoxCollider>();
        col.size      = new Vector3(14f, 5f, 14f);
        col.isTrigger = true;

        Debug.Log($"[WorldSpawner] PlanetExitZone spawned at {_shipSpawnPos}.");
    }

    // -------------------------------------------------------------------------
    // Placement helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Tries up to <see cref="maxPlacementAttempts"/> times to find a random terrain
    /// point that is at least <paramref name="separation"/> metres from every already-
    /// placed object. Returns true and writes the position on success.
    /// </summary>
    private bool TryGetClearPoint(float minRadius, float maxRadius, float heightOffset,
                                   float separation, out Vector3 result)
    {
        for (int attempt = 0; attempt < maxPlacementAttempts; attempt++)
        {
            Vector3 candidate = RandomTerrainPoint(minRadius, maxRadius, heightOffset);
            if (IsClear(candidate, separation))
            {
                _placedObjects.Add((candidate, separation));
                result = candidate;
                return true;
            }
        }
        result = Vector3.zero;
        return false;
    }

    /// <summary>
    /// Returns true if <paramref name="pos"/> is further than <paramref name="minDist"/>
    /// from every registered placed object (uses the larger of the two radii).
    /// </summary>
    private bool IsClear(Vector3 pos, float minDist)
    {
        foreach ((Vector3 existing, float existingRadius) in _placedObjects)
        {
            float required = Mathf.Max(minDist, existingRadius);
            if (Vector3.Distance(pos, existing) < required)
                return false;
        }
        return true;
    }

    private Vector3 RandomTerrainPoint(float minRadius, float maxRadius, float heightOffset)
    {
        float angle  = Random.Range(0f, Mathf.PI * 2f);
        float radius = Random.Range(minRadius, maxRadius);
        float worldX = Mathf.Cos(angle) * radius;
        float worldZ = Mathf.Sin(angle) * radius;
        return SampleTerrainPoint(worldX, worldZ, heightOffset);
    }

    private Vector3 SampleTerrainPoint(float worldX, float worldZ, float heightOffset)
    {
        float y = _terrain.SampleHeight(new Vector3(worldX, 0f, worldZ));
        return new Vector3(worldX, y + heightOffset, worldZ);
    }

    // -------------------------------------------------------------------------
    // Collider helper
    // -------------------------------------------------------------------------

    /// <summary>
    /// Ensures <paramref name="go"/> (and its children) have at least one physics collider.
    /// If colliders already exist on the prefab they are left untouched.
    /// Otherwise a convex MeshCollider is added to every child MeshFilter, or a
    /// BoxCollider is added to the root as a fallback.
    /// </summary>
    private static void EnsureCollider(GameObject go)
    {
        if (go.GetComponentInChildren<Collider>() != null) return;

        MeshFilter[] filters = go.GetComponentsInChildren<MeshFilter>();
        if (filters.Length > 0)
        {
            foreach (MeshFilter mf in filters)
            {
                MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.convex = true;
            }
        }
        else
        {
            go.AddComponent<BoxCollider>();
        }
    }
}
