using UnityEngine;

/// <summary>
/// Attached to the boss arena marker at map centre by WorldSpawner.
///
/// Behaviour:
///   - Invisible until the player looks at it within <see cref="INTERACT_RANGE"/>.
///   - Label shows a countdown while the boss is time-locked
///     (<see cref="minActivationMinutes"/>), then "Press [E] to Summon Boss".
///   - Highlights red (like chests go yellow) when targeted and ready.
///   - On E press: spawns BossEnemy, fires UINotification, hides itself.
///
/// WorldSpawner injects player refs after SpawnPlayer() via SetRefs().
/// If no <see cref="bossPrefab"/> is assigned, a programmatic BossEnemy is
/// created so the game loop always works without a prefab set up.
/// </summary>
public class BossSpawnerInteractable : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Config
    // -------------------------------------------------------------------------

    [Tooltip("Run time (minutes) before the boss can be summoned. " +
             "Prevents players from immediately skipping to the boss.")]
    public float minActivationMinutes = 5f;

    [Tooltip("Boss enemy prefab. If null, a BossEnemy component is created " +
             "programmatically on a new GameObject so the loop still works.")]
    public GameObject bossPrefab;

    [Tooltip("Mixamo FBX model for the boss. Used when bossPrefab is null. " +
             "Leave null to keep the dark-crimson capsule primitive.")]
    public GameObject bossModelPrefab;

    [Tooltip("Animator controller for the boss model. Reuse PlayerAnimationController.")]
    public RuntimeAnimatorController bossAnimController;

    [Tooltip("Uniform scale applied to the boss model. Match the player model scale (0.01 for Mixamo default).")]
    public float bossModelScale = 3.75f;

    private const float INTERACT_RANGE    = 18f;
    private const float AIM_DOT_THRESHOLD = 0.45f;
    private const float LABEL_HEIGHT      = 5f;
    private const float INDICATOR_HEIGHT  = 0.1f;

    // -------------------------------------------------------------------------
    // Runtime
    // -------------------------------------------------------------------------

    private Transform         _player;
    private GroundPlayerStats _playerStats;

    private bool _spawned;
    private bool _isTargeted;

    private Renderer[] _renderers;
    private Color[]    _originalColors;
    private GameObject _indicator;
    private GameObject _labelObj;
    private TextMesh   _labelText;

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Start()
    {
        CacheRenderers();
        CreateIndicator();
        CreateLabel();
        ResolveRefs();
    }

    void Update()
    {
        if (_spawned) return;

        if (_player == null) ResolveRefs();
        if (_player == null) return;

        // Keep indicator + label sitting above terrain regardless of pivot.
        Vector3 above = GetAboveGroundPoint();
        _indicator.transform.position = above + Vector3.up * INDICATOR_HEIGHT;
        _labelObj.transform.position  = above + Vector3.up * LABEL_HEIGHT;

        bool wasTargeted = _isTargeted;
        _isTargeted = CheckTargeted();

        if (_isTargeted != wasTargeted)
            SetHighlight(_isTargeted && IsReady());

        _indicator.SetActive(_isTargeted);
        _labelObj.SetActive(_isTargeted);

        if (_isTargeted)
        {
            bool ready = IsReady();
            _labelText.text  = ready
                ? "Press [E] to Summon Boss"
                : $"Boss locked  —  {TimeRemaining():F1} min remaining";
            _labelText.color = ready ? Color.red : Color.grey;

            // Billboard — face the player on the Y axis.
            Vector3 toPlayer = _player.position - _labelObj.transform.position;
            toPlayer.y = 0f;
            if (toPlayer != Vector3.zero)
                _labelObj.transform.rotation = Quaternion.LookRotation(-toPlayer);

            _indicator.transform.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);

            if (ready && Input.GetKeyDown(KeyCode.E))
                SpawnBoss();
        }
    }

    // -------------------------------------------------------------------------
    // Public API — called by WorldSpawner after SpawnPlayer()
    // -------------------------------------------------------------------------

    /// <summary>
    /// Injects player references so the spawner doesn't rely on tag searches.
    /// Optional overrides replace the serialized fields when provided.
    /// </summary>
    public void SetRefs(Transform player, GroundPlayerStats stats,
                        GameObject bossPrefabOverride          = null,
                        GameObject bossModelOverride           = null,
                        RuntimeAnimatorController animOverride = null,
                        float modelScaleOverride               = -1f)
    {
        _player      = player;
        _playerStats = stats;
        if (bossPrefabOverride != null) bossPrefab         = bossPrefabOverride;
        if (bossModelOverride  != null) bossModelPrefab    = bossModelOverride;
        if (animOverride       != null) bossAnimController = animOverride;
        if (modelScaleOverride > 0f)    bossModelScale     = modelScaleOverride;
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private bool IsReady()
    {
        if (GameTimer.Instance == null) return true;   // no timer in editor = always ready
        return GameTimer.Instance.ElapsedMinutes >= minActivationMinutes;
    }

    private float TimeRemaining()
    {
        if (GameTimer.Instance == null) return 0f;
        return Mathf.Max(0f, minActivationMinutes - GameTimer.Instance.ElapsedMinutes);
    }

    private void SpawnBoss()
    {
        _spawned = true;
        SetHighlight(false);
        _indicator.SetActive(false);
        _labelObj.SetActive(false);

        Vector3 spawnPos = GetAboveGroundPoint() + Vector3.up * 1.5f;

        if (bossPrefab != null)
        {
            Instantiate(bossPrefab, spawnPos, Quaternion.identity);
        }
        else
        {
            // Programmatic fallback — works without any prefab set up.
            GameObject bossObj = new GameObject("Boss");
            bossObj.transform.position = spawnPos;
            bossObj.AddComponent<CapsuleCollider>();

            BossEnemy boss = bossObj.AddComponent<BossEnemy>();  // Start() deferred to next frame

            // Inject model references before Start() fires so SetupVisual() can use them.
            if (bossModelPrefab != null)
            {
                boss.modelPrefab        = bossModelPrefab;
                boss.animatorController = bossAnimController;
                boss.modelScale         = bossModelScale;
            }
        }

        UINotification.Show("BOSS SUMMONED", "Defeat it to escape the planet!");
        Debug.Log("[BossSpawnerInteractable] Boss spawned.");
    }

    private bool CheckTargeted()
    {
        if (_player == null) return false;

        float xzDist = Vector2.Distance(
            new Vector2(_player.position.x, _player.position.z),
            new Vector2(transform.position.x, transform.position.z));
        if (xzDist > INTERACT_RANGE) return false;

        Vector3 playerFwd = new Vector3(_player.forward.x, 0f, _player.forward.z).normalized;
        Vector3 toMarker  = new Vector3(
            transform.position.x - _player.position.x, 0f,
            transform.position.z - _player.position.z).normalized;

        return Vector3.Dot(playerFwd, toMarker) >= AIM_DOT_THRESHOLD;
    }

    private Vector3 GetAboveGroundPoint()
    {
        Terrain t = Terrain.activeTerrain;
        if (t == null) return transform.position;
        float groundY = t.SampleHeight(transform.position) + t.transform.position.y;
        return new Vector3(transform.position.x, groundY, transform.position.z);
    }

    // -------------------------------------------------------------------------
    // Visuals
    // -------------------------------------------------------------------------

    private void SetHighlight(bool on)
    {
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] == null) continue;
            Color c   = on ? Color.red : _originalColors[i];
            Material mat = _renderers[i].material;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
        }
    }

    private void CacheRenderers()
    {
        _renderers      = GetComponentsInChildren<Renderer>();
        _originalColors = new Color[_renderers.Length];
        for (int i = 0; i < _renderers.Length; i++)
        {
            Material shared = _renderers[i].sharedMaterial;
            _originalColors[i] = (shared != null && shared.HasProperty("_BaseColor"))
                ? shared.GetColor("_BaseColor")
                : (shared != null && shared.HasProperty("_Color"))
                    ? shared.GetColor("_Color")
                    : Color.white;
        }
    }

    private void CreateIndicator()
    {
        _indicator = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        _indicator.name = "BossSpawnerIndicator";
        _indicator.transform.localScale = new Vector3(2f, 0.04f, 2f);
        Destroy(_indicator.GetComponent<Collider>());

        Renderer r = _indicator.GetComponent<Renderer>();
        if (r != null)
        {
            Material mat = r.material;
            Color red = new Color(0.9f, 0.1f, 0.1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", red);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", red);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", red * 2f);
            }
        }
        _indicator.SetActive(false);
    }

    private void CreateLabel()
    {
        _labelObj = new GameObject("BossSpawnerLabel");

        _labelText               = _labelObj.AddComponent<TextMesh>();
        _labelText.fontSize      = 96;
        _labelText.characterSize = 0.12f;
        _labelText.color         = Color.red;
        _labelText.fontStyle     = FontStyle.Bold;
        _labelText.alignment     = TextAlignment.Center;
        _labelText.anchor        = TextAnchor.MiddleCenter;

        _labelObj.SetActive(false);
    }

    private void ResolveRefs()
    {
        // Fallback path if SetRefs() was never called.
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null)
        {
            GroundPlayerController ctrl = FindObjectOfType<GroundPlayerController>();
            if (ctrl != null) playerObj = ctrl.gameObject;
        }
        if (playerObj == null) return;

        _player      = playerObj.transform;
        _playerStats = playerObj.GetComponent<GroundPlayerStats>();
    }
}
