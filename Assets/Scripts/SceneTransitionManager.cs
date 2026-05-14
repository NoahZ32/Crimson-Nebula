using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Manages scene transitions with optional fade effects and loading screens.
/// Singleton pattern ensures only one manager exists across scenes.
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("Transition Settings")]
    [SerializeField] private float transitionDelay = 0.5f;
    [SerializeField] private bool showLoadingScreen = false;

    [Header("Player Data Persistence")]
    [SerializeField] private bool persistPlayerStats = true;

    [Header("Terrain Generation")]
    [Tooltip("Assign a fixed seed (0 = random each run).")]
    [SerializeField] private int terrainSeedOverride = 0;

    // Stored player data for persistence between scenes
    private static PlayerStatsData savedPlayerData;

    // Which planet the player landed on — forwarded to WorldSpawner on surface load.
    private static int savedPlanetId = 1;

    // Guard: prevents sceneLoaded from triggering multiple terrain generations
    // if the event fires more than once for the same planet visit.
    private bool _terrainGeneratedThisVisit = false;

    // Guard: prevents LoadScene/ReturnToHub from starting multiple concurrent
    // async loads (e.g. when a ship with several child colliders fires
    // OnTriggerEnter once per child, spamming LoadScene calls).
    private bool _isLoading = false;

    void Awake()
    {
        // Singleton pattern - only one manager persists across scenes
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Listen for scene loads so we can trigger terrain generation
            // when PlanetSurface finishes loading.
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    /// <summary>
    /// Fired by Unity whenever any scene finishes loading.
    /// If it's PlanetOneSurface, kick off procedural terrain generation.
    /// </summary>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Always clear the menu-open flag on any scene transition so stale state
        // from the previous scene can't block input in the new one.
        GroundPauseHUD.IsAnyMenuOpen = false;

        if (scene.name == "PlanetOneSurface" && !_terrainGeneratedThisVisit)
        {
            _terrainGeneratedThisVisit = true;
            StartCoroutine(GenerateTerrainNextFrame());
        }
        else if (scene.name == "DemoScene")
        {
            StartCoroutine(CreateSpaceMenusNextFrame());
        }
    }

    /// <summary>
    /// Waits one frame for all Awake/Start calls to settle, then ensures the space
    /// main menu and pause HUD exist in the DemoScene.
    /// </summary>
    private IEnumerator CreateSpaceMenusNextFrame()
    {
        yield return null;

        // Reset commander dialogue so it plays again on the next "Enter Ship" press.
        CommanderDialogueHUD.ResetSession();

        if (FindObjectOfType<SpaceMainMenuHUD>() == null)
        {
            var go = new GameObject("SpaceMenuManager");
            go.AddComponent<SpaceMainMenuHUD>();
            go.AddComponent<SpacePauseHUD>();
        }

        // Spawn asteroids, interceptors, and waypoint HUD if not already present.
        SpaceEnemySpawner ses = FindObjectOfType<SpaceEnemySpawner>();
        if (ses == null)
        {
            var go = new GameObject("SpaceEnemySpawner");
            go.AddComponent<SpaceEnemySpawner>();
        }
    }

    /// <summary>
    /// Waits one frame so all Awake/Start calls in the new scene finish,
    /// then generates terrain and hands off to WorldSpawner.
    /// </summary>
    private IEnumerator GenerateTerrainNextFrame()
    {
        yield return null; // let the scene fully initialise

        TerrainGenerator gen = FindObjectOfType<TerrainGenerator>();
        if (gen == null)
        {
            Debug.LogWarning("[SceneTransitionManager] PlanetOneSurface loaded but no TerrainGenerator found. " +
                             "Add the TerrainGenerator component to a GameObject in that scene.");
            yield break;
        }

        // Use a fixed seed for testing (Inspector override), otherwise randomise each run.
        gen.seed = (terrainSeedOverride != 0) ? terrainSeedOverride : Random.Range(1, int.MaxValue);

        Debug.Log($"[SceneTransitionManager] Generating terrain with seed {gen.seed}");
        gen.Generate();

        // Hand off to WorldSpawner — spawns ship, boss marker, chests, then player.
        WorldSpawner spawner = FindObjectOfType<WorldSpawner>();
        if (spawner != null)
        {
            spawner.SpawnAll(gen.GeneratedTerrain, gen.seed, savedPlanetId);
        }
        else
        {
            Debug.LogWarning("[SceneTransitionManager] No WorldSpawner found in scene. " +
                             "Add a WorldSpawner component to a GameObject in PlanetOneSurface.");
        }
    }

    /// <summary>
    /// Load a new scene with optional player data persistence.
    /// planetId is stored and forwarded to WorldSpawner when the surface scene loads.
    /// </summary>
    public void LoadScene(string sceneName, PlayerStats playerStats = null, int planetId = 1)
    {
        if (_isLoading) return;
        _isLoading = true;

        savedPlanetId = planetId;
        _terrainGeneratedThisVisit = false;

        if (persistPlayerStats && playerStats != null)
        {
            SavePlayerData(playerStats);
        }

        StartCoroutine(LoadSceneAsync(sceneName));
    }

    /// <summary>
    /// Restart the current planet surface run from scratch (clears all saved run data).
    /// </summary>
    public void RestartSurface()
    {
        if (_isLoading) return;
        _isLoading = true;

        savedPlayerData = null;
        _terrainGeneratedThisVisit = false;

        StartCoroutine(LoadSceneAsync("PlanetOneSurface"));
    }

    /// <summary>
    /// Load scene back to space hub, optionally clearing saved data
    /// </summary>
    public void ReturnToHub(bool clearPlayerData = false)
    {
        if (_isLoading) return;
        _isLoading = true;

        _terrainGeneratedThisVisit = false;

        if (clearPlayerData)
        {
            savedPlayerData = null;
        }
        else
        {
            // Save ground player stats (level, XP, money) so they persist back to space.
            GroundPlayerStats groundStats = FindObjectOfType<GroundPlayerStats>();
            if (groundStats != null)
                SaveGroundPlayerData(groundStats);
        }

        StartCoroutine(LoadSceneAsync("DemoScene"));
    }

    private void SaveGroundPlayerData(GroundPlayerStats stats)
    {
        if (savedPlayerData == null) savedPlayerData = new PlayerStatsData();
        savedPlayerData.level          = stats.level;
        savedPlayerData.experience     = stats.experience;
        savedPlayerData.currentHealth  = stats.currentHealth;
        savedPlayerData.maxHealthValue = stats.maxHealth.currentValue;
        savedPlayerData.money          = stats.money;
    }

    private IEnumerator LoadSceneAsync(string sceneName)
    {
        // Optional delay for transition effect
        yield return new WaitForSeconds(transitionDelay);

        // Begin async scene load
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);

        // LoadSceneAsync returns null if the scene isn't in Build Settings.
        // Without this check the null dereference below kills the coroutine silently.
        if (asyncLoad == null)
        {
            Debug.LogError($"[SceneTransitionManager] Scene '{sceneName}' not found. " +
                           "Make sure it's added in File > Build Settings.");
            _isLoading = false;
            yield break;
        }

        asyncLoad.allowSceneActivation = false;

        // Wait until scene is 90% loaded
        while (asyncLoad.progress < 0.9f)
        {
            yield return null;
        }

        // Activate the scene, then clear the loading guard so the next
        // transition (e.g. returning to hub) can proceed normally.
        asyncLoad.allowSceneActivation = true;
        yield return null; // one frame for scene activation to settle
        _isLoading = false;
    }

    private void SavePlayerData(PlayerStats stats)
    {
        savedPlayerData = new PlayerStatsData
        {
            level = stats.level,
            experience = stats.experience,
            currentHealth = stats.currentHealth,
            maxHealthValue = stats.maxHealth.currentValue
        };
    }

    /// <summary>
    /// Get saved player data (called when spawning player in new scene)
    /// </summary>
    public PlayerStatsData GetSavedPlayerData()
    {
        return savedPlayerData;
    }

    /// <summary>
    /// Check if player data exists from previous scene
    /// </summary>
    public bool HasSavedPlayerData()
    {
        return savedPlayerData != null;
    }
}

/// <summary>
/// Simple data class to store player stats between scenes
/// </summary>
[System.Serializable]
public class PlayerStatsData
{
    public int level;
    public int experience;
    public float currentHealth;
    public float maxHealthValue;
    public int money;
}
