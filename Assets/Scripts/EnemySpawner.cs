using UnityEngine;

/// <summary>
/// Spawns waves of enemies on the planet surface.
///
/// - First wave fires after <see cref="initialDelay"/> seconds (default 10 s).
/// - Subsequent waves fire every <see cref="baseSpawnInterval"/> seconds, decreasing over time.
/// - Group size and spawn interval both scale with elapsed minutes to ramp difficulty.
/// - All spawns are placed at least <see cref="minDistFromPlayer"/> units from the player
///   and kept inside the terrain boundary.
///
/// Place this component on any GameObject in PlanetOneSurface.
/// Assign prefabs in the Inspector, or leave them null — enemies will be created
/// programmatically from their scripts if no prefab is assigned.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Inspector
    // -------------------------------------------------------------------------

    [Header("Enemy Prefabs (leave null to auto-create from scripts)")]
    public GameObject groundEnemy1Prefab;
    public GameObject groundEnemy2Prefab;
    public GameObject flyerEnemyPrefab;

    [Header("Ground Enemy Models (optional — used when prefabs are null)")]
    [Tooltip("Mixamo FBX for GroundEnemy1. Leave null to keep the red cylinder primitive.")]
    public GameObject groundEnemy1ModelPrefab;
    [Tooltip("Animator controller for GroundEnemy1 model. Reuse PlayerAnimationController.")]
    public RuntimeAnimatorController groundEnemy1AnimController;
    [Tooltip("Uniform scale applied to the GroundEnemy1 model. Match the player model scale (0.01 for Mixamo default).")]
    public float groundEnemy1ModelScale = 1.5f;

    [Tooltip("Mixamo FBX for GroundEnemy2. Leave null to keep the orange cylinder primitive.")]
    public GameObject groundEnemy2ModelPrefab;
    [Tooltip("Animator controller for GroundEnemy2 model. Reuse PlayerAnimationController.")]
    public RuntimeAnimatorController groundEnemy2AnimController;
    [Tooltip("Uniform scale applied to the GroundEnemy2 model. Match the player model scale (0.01 for Mixamo default).")]
    public float groundEnemy2ModelScale = 1.5f;

    [Header("Flyer Model (optional — used when flyerEnemyPrefab is null)")]
    [Tooltip("Space flyer prefab to use as the ground flyer visual. FlyWingFlap on the prefab will animate the wings automatically.")]
    public GameObject flyerModelPrefab;
    [Tooltip("Uniform scale applied to the flyer model.")]
    public float flyerModelScale = 1f;
    [Tooltip("Local position offset of the model child relative to the flyer's collider center. Adjust until the model sits centered on the hit sphere.")]
    public Vector3 flyerModelOffset = Vector3.zero;

    [Header("Spawn Weights (relative probability per wave roll)")]
    [Tooltip("Higher weight = more likely to be chosen for a given spawn slot.")]
    public float groundEnemy1Weight = 50f;
    public float groundEnemy2Weight = 30f;
    public float flyerWeight         = 20f;

    [Header("Timing")]
    [Tooltip("Seconds after the timer starts before the first wave.")]
    public float initialDelay = 5f;

    [Tooltip("Base seconds between waves.")]
    public float baseSpawnInterval = 10f;

    [Tooltip("Seconds subtracted from the interval per elapsed minute. " +
             "Slower reduction keeps the pressure curve alive longer — " +
             "pack size growth does the heavy lifting instead.")]
    public float intervalReductionPerMinute = 2f;

    [Tooltip("Minimum spawn interval no matter how much time has passed.")]
    public float minSpawnInterval = 3f;

    [Header("Group Size")]
    [Tooltip("Base number of enemies per wave.")]
    public int baseGroupSize = 5;

    [Tooltip("Additional enemies added to each wave per elapsed minute.")]
    public float groupSizeIncreasePerMinute = 1.0f;

    [Tooltip("Hard cap on enemies per wave.")]
    public int maxGroupSize = 20;

    [Header("Spawn Positioning")]
    [Tooltip("Minimum distance from the player at which enemies may spawn.")]
    public float minDistFromPlayer = 40f;

    [Tooltip("How many metres inside the terrain edge to stay. " +
             "Keeps spawns off the map boundary.")]
    public float terrainEdgeBuffer = 12f;

    [Tooltip("Max attempts to find a valid spawn point before skipping that slot.")]
    public int maxPlacementAttempts = 20;

    // -------------------------------------------------------------------------
    // Runtime
    // -------------------------------------------------------------------------

    private Transform _player;
    private float     _nextSpawnTime;
    private bool      _started;

    // Cached terrain bounds to avoid recomputing every wave.
    private float _minX, _maxX, _minZ, _maxZ;
    private Terrain _terrain;

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    // Terrain bounds and player are resolved lazily in Update().

    void Update()
    {
        // Wait for GameTimer to exist (it's started by WorldSpawner after player spawns).
        if (GameTimer.Instance == null) return;

        // Lazy-find player — spawned after this component's Start() may have run.
        if (_player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) _player = playerObj.transform;
            else return;
        }

        // Lazy-cache terrain bounds in case terrain wasn't ready at Start().
        if (_terrain == null)
        {
            _terrain = Terrain.activeTerrain;
            if (_terrain != null)
            {
                Vector3 tp   = _terrain.transform.position;
                Vector3 size = _terrain.terrainData.size;
                _minX = tp.x + terrainEdgeBuffer;
                _maxX = tp.x + size.x - terrainEdgeBuffer;
                _minZ = tp.z + terrainEdgeBuffer;
                _maxZ = tp.z + size.z - terrainEdgeBuffer;
            }
        }

        // Set the first wave time once, anchored to when the timer actually started.
        if (!_started)
        {
            _nextSpawnTime = Time.time + initialDelay;
            _started = true;
            Debug.Log($"[EnemySpawner] First wave in {initialDelay} s.");
        }

        if (Time.time >= _nextSpawnTime)
        {
            SpawnWave();
            _nextSpawnTime = Time.time + GetCurrentInterval();
        }
    }

    // -------------------------------------------------------------------------
    // Wave logic
    // -------------------------------------------------------------------------

    private void SpawnWave()
    {
        int groupSize = GetCurrentGroupSize();
        int spawned   = 0;

        float totalWeight = groundEnemy1Weight + groundEnemy2Weight + flyerWeight;

        for (int i = 0; i < groupSize; i++)
        {
            EnemyType type = RollEnemyType(totalWeight);

            if (TryGetSpawnPoint(type, out Vector3 pos))
            {
                SpawnEnemyAt(pos, type);
                spawned++;
            }
        }

        Debug.Log($"[EnemySpawner] Wave: {spawned}/{groupSize} enemies | " +
                  $"t={GameTimer.Instance.FormattedTime} | " +
                  $"next in {GetCurrentInterval():F1} s");
    }

    // -------------------------------------------------------------------------
    // Scaling
    // -------------------------------------------------------------------------

    private float GetCurrentInterval()
    {
        float elapsed = GameTimer.Instance?.ElapsedMinutes ?? 0f;
        return Mathf.Max(minSpawnInterval,
                         baseSpawnInterval - intervalReductionPerMinute * elapsed);
    }

    private int GetCurrentGroupSize()
    {
        float elapsed = GameTimer.Instance?.ElapsedMinutes ?? 0f;
        return Mathf.Min(maxGroupSize,
                         Mathf.RoundToInt(baseGroupSize + groupSizeIncreasePerMinute * elapsed));
    }

    // -------------------------------------------------------------------------
    // Enemy type selection
    // -------------------------------------------------------------------------

    private enum EnemyType { GroundEnemy1, GroundEnemy2, Flyer }

    private EnemyType RollEnemyType(float totalWeight)
    {
        float roll = Random.Range(0f, totalWeight);
        if (roll < groundEnemy1Weight)             return EnemyType.GroundEnemy1;
        if (roll < groundEnemy1Weight + groundEnemy2Weight) return EnemyType.GroundEnemy2;
        return EnemyType.Flyer;
    }

    // -------------------------------------------------------------------------
    // Spawn positioning
    // -------------------------------------------------------------------------

    /// <summary>
    /// Tries to find a valid spawn point: at least <see cref="minDistFromPlayer"/>
    /// from the player and inside the terrain boundary.
    /// </summary>
    private bool TryGetSpawnPoint(EnemyType type, out Vector3 result)
    {
        for (int attempt = 0; attempt < maxPlacementAttempts; attempt++)
        {
            // Random direction and distance from the player.
            float angle  = Random.Range(0f, Mathf.PI * 2f);
            float radius = Random.Range(minDistFromPlayer, minDistFromPlayer * 2f);
            float wx     = _player.position.x + Mathf.Cos(angle) * radius;
            float wz     = _player.position.z + Mathf.Sin(angle) * radius;

            // Terrain boundary check.
            if (_terrain != null && (wx < _minX || wx > _maxX || wz < _minZ || wz > _maxZ))
                continue;

            // Sample terrain height for ground units; flyers spawn above player height.
            float wy;
            if (type == EnemyType.Flyer)
            {
                wy = _player.position.y + 15f;   // mid-way between FlyerEnemy min/max height
            }
            else
            {
                wy = (_terrain != null)
                    ? _terrain.SampleHeight(new Vector3(wx, 0f, wz)) + _terrain.transform.position.y + 0.1f
                    : _player.position.y;
            }

            result = new Vector3(wx, wy, wz);
            return true;
        }

        result = Vector3.zero;
        return false;
    }

    // -------------------------------------------------------------------------
    // Enemy instantiation
    // -------------------------------------------------------------------------

    private void SpawnEnemyAt(Vector3 pos, EnemyType type)
    {
        switch (type)
        {
            case EnemyType.GroundEnemy1:
                if (groundEnemy1Prefab != null)
                    Instantiate(groundEnemy1Prefab, pos, Quaternion.identity);
                else
                    CreateEnemy<GroundEnemy1, CapsuleCollider>(pos,
                        groundEnemy1ModelPrefab, groundEnemy1AnimController, groundEnemy1ModelScale);
                break;

            case EnemyType.GroundEnemy2:
                if (groundEnemy2Prefab != null)
                    Instantiate(groundEnemy2Prefab, pos, Quaternion.identity);
                else
                    CreateEnemy<GroundEnemy2, CapsuleCollider>(pos,
                        groundEnemy2ModelPrefab, groundEnemy2AnimController, groundEnemy2ModelScale);
                break;

            case EnemyType.Flyer:
                if (flyerEnemyPrefab != null)
                    Instantiate(flyerEnemyPrefab, pos, Quaternion.identity);
                else
                    CreateEnemy<FlyerEnemy, SphereCollider>(pos, flyerModelPrefab, null, flyerModelScale, flyerModelOffset);
                break;
        }
    }

    /// <summary>
    /// Programmatically creates an enemy GameObject when no prefab is assigned.
    /// Adds the required collider first so RequireComponent is satisfied.
    /// If <paramref name="modelPrefab"/> is provided it is injected into EnemyBase
    /// before Start() runs so SetupVisual() can instantiate it.
    /// </summary>
    private static readonly Vector3 DefaultModelOffset = new Vector3(0f, -1f, 0f);

    private void CreateEnemy<TEnemy, TCollider>(Vector3 pos,
        GameObject modelPrefab = null,
        RuntimeAnimatorController animController = null,
        float modelScale = 1.5f,
        Vector3 modelOffset = default)
        where TEnemy    : EnemyBase
        where TCollider : Collider
    {
        GameObject go = new GameObject(typeof(TEnemy).Name);
        go.transform.position = pos;
        go.AddComponent<TCollider>();

        TEnemy enemy = go.AddComponent<TEnemy>();   // Start() deferred to next frame

        // Inject model references before Start() fires so SetupVisual() can use them.
        if (modelPrefab != null)
        {
            enemy.modelPrefab        = modelPrefab;
            enemy.animatorController = animController;
            enemy.modelScale         = modelScale;
            enemy.modelOffset        = modelOffset == default ? DefaultModelOffset : modelOffset;
        }
    }
}
