using UnityEngine;

/// <summary>
/// Handles chest interaction on the planet surface.
///
/// Terrain-aware: the indicator and price label are always placed above the terrain
/// surface regardless of where the chest pivot landed (including underground).
/// Targeting uses XZ-plane distance and aims at the above-ground point, so chests
/// that clipped into terrain still work.
///
/// Extension hooks:
///   - Opening animation: trigger it in Open(), move FinishOpen() to animation event.
///   - Item drops: add loot-table logic inside FinishOpen().
/// </summary>
public class ChestInteractable : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Static
    // -------------------------------------------------------------------------

    public static int ChestsOpened = 0;
    public static void ResetChestCount() => ChestsOpened = 0;

    // -------------------------------------------------------------------------
    // Config
    // -------------------------------------------------------------------------

    private const float BASE_PRICE          = 25f;
    private const float INTERACT_RANGE      = 10f;
    // Dot-product threshold for the horizontal aim cone.
    // 0.5 ≈ within 60° — generous enough that you don't need pixel-perfect aim.
    private const float AIM_DOT_THRESHOLD = 0.5f;

    // How high above the terrain surface to place the indicator and label.
    private const float INDICATOR_HEIGHT = 1.3f;
    private const float LABEL_HEIGHT     = 2.3f;

    // -------------------------------------------------------------------------
    // Runtime
    // -------------------------------------------------------------------------

    private Transform         _player;
    private GroundPlayerStats _playerStats;
    private Camera            _cam;

    private bool _isTargeted;
    private bool _opened;
    private bool _luckyRollDone;   // roll happens once on first E press, not every press
    private bool _luckyRollResult;

    private Renderer[]  _renderers;
    private Color[]     _originalColors;
    private GameObject  _indicator;
    private GameObject  _labelObj;
    private TextMesh    _labelText;

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Start()
    {
        CacheRenderers();
        CreateIndicator();
        CreatePriceLabel();
        ResolveRefs();   // try immediately; retried in Update if player spawns late
    }

    void Update()
    {
        if (_opened) return;

        if (_player == null)
            ResolveRefs();

        if (_player == null) return;

        // Camera is optional — used only for billboard rotation of the price label.
        if (_cam == null) ResolveRefs();

        // Keep indicator and label sitting on the terrain surface even if the
        // chest pivot is underground.
        Vector3 aboveGround = GetAboveGroundPoint();
        _indicator.transform.position = aboveGround + Vector3.up * INDICATOR_HEIGHT;
        _labelObj.transform.position  = aboveGround + Vector3.up * LABEL_HEIGHT;

        bool wasTargeted = _isTargeted;
        _isTargeted = CheckTargeted(aboveGround);

        if (_isTargeted != wasTargeted)
            SetHighlight(_isTargeted);

        _indicator.SetActive(_isTargeted);
        _labelObj.SetActive(_isTargeted);

        if (_isTargeted)
        {
            _labelText.text = "$" + CalculatePrice().ToString("N0");

            // Y-axis billboard — face the player, no tilt.
            Vector3 toPlayer = _player.position - _labelObj.transform.position;
            toPlayer.y = 0f;
            if (toPlayer != Vector3.zero)
                _labelObj.transform.rotation = Quaternion.LookRotation(-toPlayer);
            _indicator.transform.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);

            if (Input.GetKeyDown(KeyCode.E))
                TryOpen();
        }
    }

    // -------------------------------------------------------------------------
    // Targeting
    // -------------------------------------------------------------------------

    /// <summary>
    /// XZ distance gate, then a horizontal dot-product check against the player's
    /// forward direction (which matches camera yaw — see GroundPlayerController).
    /// Ignores Y entirely so ground-clipped or elevated chests work the same.
    /// </summary>
    private bool CheckTargeted(Vector3 aboveGround)
    {
        // XZ distance — ignore Y so underground/elevated chests aren't penalised.
        float xzDist = Vector2.Distance(
            new Vector2(_player.position.x, _player.position.z),
            new Vector2(transform.position.x, transform.position.z));
        if (xzDist > INTERACT_RANGE) return false;

        // Flatten both vectors onto the horizontal plane and compare directions.
        // _player.forward == camera yaw direction (set every frame by GroundPlayerController).
        Vector3 playerFwd = new Vector3(_player.forward.x, 0f, _player.forward.z).normalized;
        Vector3 toChest   = new Vector3(
            transform.position.x - _player.position.x,
            0f,
            transform.position.z - _player.position.z).normalized;

        return Vector3.Dot(playerFwd, toChest) >= AIM_DOT_THRESHOLD;
    }

    /// <summary>
    /// Returns the terrain surface point directly above/below the chest's XZ position.
    /// Falls back to the chest's own position if no active terrain exists.
    /// </summary>
    private Vector3 GetAboveGroundPoint()
    {
        Terrain t = Terrain.activeTerrain;
        if (t == null) return transform.position;

        float groundY = t.SampleHeight(transform.position) + t.transform.position.y;
        return new Vector3(transform.position.x, groundY, transform.position.z);
    }

    // -------------------------------------------------------------------------
    // Interaction
    // -------------------------------------------------------------------------

    private int CalculatePrice()
    {
        float elapsed = GameTimer.Instance?.ElapsedMinutes ?? 0f;
        // Exponential up to chest 5 (~800), then linear +200 per chest so it stays affordable.
        float expo   = BASE_PRICE * Mathf.Pow(2f, Mathf.Min(ChestsOpened, 5));
        float linear = Mathf.Max(0, ChestsOpened - 5) * 200f;
        return Mathf.RoundToInt(expo + linear + elapsed * 2f);
    }

    private void TryOpen()
    {
        if (_playerStats == null) return;
        int price = CalculatePrice();

        // Lucky Token: roll exactly once per chest on the first open attempt.
        // Spamming E doesn't re-roll — the result is locked in after the first press.
        if (!_luckyRollDone)
        {
            _luckyRollDone   = true;
            _luckyRollResult = _playerStats.nextChestFreeChance > 0f &&
                               UnityEngine.Random.value < _playerStats.nextChestFreeChance;
        }
        bool isFree = _luckyRollResult;

        if (!isFree && !_playerStats.SpendMoney(price))
        {
            Debug.Log($"[Chest] Not enough money — need ${price:N0}, have ${_playerStats.money:N0}");
            SoundManager.Play(SoundEvent.ChestDeny);
            return;
        }

        if (isFree)
            DamagePopup.CreateText(
                transform.position + Vector3.up * 2.5f, "FREE",
                new Color(0.2f, 1f, 0.35f));

        ChestsOpened++;
        Open();
    }

    private void Open()
    {
        _opened = true;
        SetHighlight(false);
        if (_indicator != null) Destroy(_indicator);
        if (_labelObj   != null) Destroy(_labelObj);

        // TODO: trigger opening animation here; move FinishOpen() to animation event.
        FinishOpen();
    }

    private void FinishOpen()
    {
        SoundManager.Play(SoundEvent.ChestOpen);
        ItemData item = ItemDatabase.RollChestItem();
        if (_playerStats != null)
        {
            _playerStats.AddItem(item);
            SoundManager.Play(SoundEvent.ItemPickup);
            UINotification.Show(item.displayName, item.BonusLabel);
            Debug.Log($"[Chest] Dropped: {item.displayName} ({item.BonusLabel})");
        }
        Destroy(gameObject);
    }

    // -------------------------------------------------------------------------
    // Visuals
    // -------------------------------------------------------------------------

    private void SetHighlight(bool on)
    {
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] == null) continue;
            Color c  = on ? Color.yellow : _originalColors[i];
            Material mat = _renderers[i].material;
            mat.color = c;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", c);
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
                : (shared != null ? shared.color : Color.white);
        }
    }

    private void CreateIndicator()
    {
        _indicator = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        _indicator.name = "ChestIndicator";
        // Positioned in world space each frame — no parent needed.
        _indicator.transform.localScale = new Vector3(1.2f, 0.04f, 1.2f);

        Destroy(_indicator.GetComponent<Collider>());

        Renderer r = _indicator.GetComponent<Renderer>();
        if (r != null)
        {
            Material mat = r.material;
            Color yellow = new Color(1f, 0.88f, 0f);
            mat.color = yellow;
            if (mat.HasProperty("_BaseColor"))    mat.SetColor("_BaseColor", yellow);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", yellow * 1.5f);
            }
        }

        _indicator.SetActive(false);
    }

    private void CreatePriceLabel()
    {
        _labelObj = new GameObject("ChestPriceLabel");
        // Positioned in world space each frame — no parent needed.

        _labelText               = _labelObj.AddComponent<TextMesh>();
        _labelText.fontSize      = 128;
        _labelText.characterSize = 0.12f;
        _labelText.color         = Color.yellow;
        _labelText.fontStyle     = FontStyle.Bold;
        _labelText.alignment     = TextAlignment.Center;
        _labelText.anchor        = TextAnchor.MiddleCenter;

        _labelObj.SetActive(false);
    }

    // -------------------------------------------------------------------------
    // References
    // -------------------------------------------------------------------------

    /// <summary>
    /// Called by WorldSpawner immediately after the player is instantiated.
    /// Guarantees refs are set without any tag or Camera.main dependency.
    /// </summary>
    public void SetRefs(Transform player, GroundPlayerStats stats, Camera cam)
    {
        _player      = player;
        _playerStats = stats;
        _cam         = cam;
    }

    private void ResolveRefs()
    {
        // Fallback path — used only if SetRefs() was never called (e.g. chest placed
        // manually in the scene rather than via WorldSpawner).
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null)
        {
            GroundPlayerController ctrl = FindObjectOfType<GroundPlayerController>();
            if (ctrl != null) playerObj = ctrl.gameObject;
        }
        if (playerObj == null) return;

        _player      = playerObj.transform;
        _playerStats = playerObj.GetComponent<GroundPlayerStats>();

        _cam = Camera.main;
        if (_cam == null) _cam = playerObj.GetComponentInChildren<Camera>();
        if (_cam == null) _cam = FindObjectOfType<Camera>();

        if (_cam == null)
            Debug.LogWarning($"[ChestInteractable] {name}: could not resolve Camera reference.");
    }
}
