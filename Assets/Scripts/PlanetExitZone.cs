using UnityEngine;

/// <summary>
/// Exit point on the planet surface — lets the player return to space.
///
/// When <see cref="requiresBossKill"/> is true (default) the zone is locked
/// until BossEnemy fires its static <see cref="BossEnemy.OnBossDied"/> event.
///
/// A world-space "Press [E] to Return to Ship" label appears above the zone
/// whenever the player is inside and the boss has been defeated. The label
/// billboards toward the player using the same LookRotation(-toPlayer) method
/// as the chest price labels and boss spawner prompt.
///
/// WorldSpawner creates this at runtime near the landed ship and injects the
/// player reference via <see cref="SetRefs"/>.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class PlanetExitZone : MonoBehaviour
{
    [Header("Exit Settings")]
    [SerializeField] private KeyCode exitKey = KeyCode.E;
    [SerializeField] private bool requireKeyPress = true;

    [Header("Victory Settings")]
    [SerializeField] private bool isVictoryExit = true;
    [SerializeField] private int victoryExpBonus = 500;

    [Header("Boss Gate")]
    [Tooltip("When true the zone stays locked until the boss is defeated.")]
    [SerializeField] private bool requiresBossKill = true;

    // -------------------------------------------------------------------------
    // Runtime
    // -------------------------------------------------------------------------

    private bool _playerInZone;
    private bool _isExiting;
    private bool _bossDefeated;
    private GroundPlayerStats _playerStats;

    private Transform  _player;
    private GameObject _labelObj;
    private TextMesh   _labelText;

    private const float LABEL_HEIGHT = 4f;

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Start()
    {
        BoxCollider trigger = GetComponent<BoxCollider>();
        trigger.isTrigger = true;

        CreateLabel();
        BossEnemy.OnBossDied += HandleBossDied;

        ResolveRefs();
    }

    void OnDestroy()
    {
        BossEnemy.OnBossDied -= HandleBossDied;
        if (_labelObj != null) Destroy(_labelObj);
    }

    void Update()
    {
        // Billboard the label toward the player while it's visible.
        if (_labelObj.activeSelf && _player != null)
        {
            _labelObj.transform.position = transform.position + Vector3.up * LABEL_HEIGHT;

            Vector3 toPlayer = _player.position - _labelObj.transform.position;
            toPlayer.y = 0f;
            if (toPlayer != Vector3.zero)
                _labelObj.transform.rotation = Quaternion.LookRotation(-toPlayer);
        }

        if (!_playerInZone || _isExiting) return;
        if (requiresBossKill && !_bossDefeated) return;

        if (requireKeyPress && Input.GetKeyDown(exitKey))
            ExitPlanet();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        _playerInZone = true;
        _playerStats  = other.GetComponent<GroundPlayerStats>();

        if (_player == null)
            _player = other.transform;

        if (requiresBossKill && !_bossDefeated)
        {
            UINotification.Show("Exit Blocked", "Defeat the boss first!");
            return;
        }

        ShowLabel(true);

        if (!requireKeyPress)
            ExitPlanet();
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInZone = false;
        ShowLabel(false);
    }

    // -------------------------------------------------------------------------
    // Public API
    // -------------------------------------------------------------------------

    /// <summary>Injected by WorldSpawner after the player is spawned.</summary>
    public void SetRefs(Transform player)
    {
        _player = player;
    }

    // -------------------------------------------------------------------------
    // Boss kill handler
    // -------------------------------------------------------------------------

    private void HandleBossDied()
    {
        _bossDefeated = true;

        // If the player is already standing in the zone, show the prompt now.
        if (_playerInZone)
            ShowLabel(true);
    }

    // -------------------------------------------------------------------------
    // Exit
    // -------------------------------------------------------------------------

    private void ExitPlanet()
    {
        if (_isExiting) return;
        _isExiting = true;

        ShowLabel(false);

        if (isVictoryExit && _playerStats != null)
        {
            _playerStats.GainExperience(victoryExpBonus);
            Debug.Log($"[PlanetExitZone] Victory bonus: +{victoryExpBonus} XP.");
        }

        // Show victory screen — it owns the transition buttons.
        WeaponManager weapons = _playerStats != null
            ? _playerStats.GetComponent<WeaponManager>()
            : FindObjectOfType<WeaponManager>();

        VictoryScreenHUD hud = new GameObject("VictoryScreenHUD").AddComponent<VictoryScreenHUD>();
        hud.Show(_playerStats, weapons);
    }

    // -------------------------------------------------------------------------
    // Label
    // -------------------------------------------------------------------------

    private void CreateLabel()
    {
        _labelObj = new GameObject("ExitZoneLabel");
        _labelObj.transform.position = transform.position + Vector3.up * LABEL_HEIGHT;

        _labelText               = _labelObj.AddComponent<TextMesh>();
        _labelText.text          = "Press [E] to Return to Ship";
        _labelText.fontSize      = 96;
        _labelText.characterSize = 0.12f;
        _labelText.color         = Color.cyan;
        _labelText.fontStyle     = FontStyle.Bold;
        _labelText.alignment     = TextAlignment.Center;
        _labelText.anchor        = TextAnchor.MiddleCenter;

        _labelObj.SetActive(false);
    }

    private void ShowLabel(bool show)
    {
        if (_labelObj != null)
            _labelObj.SetActive(show);
    }

    private void ResolveRefs()
    {
        if (_player != null) return;
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null)
        {
            GroundPlayerController ctrl = FindObjectOfType<GroundPlayerController>();
            if (ctrl != null) playerObj = ctrl.gameObject;
        }
        if (playerObj != null) _player = playerObj.transform;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = isVictoryExit ? Color.green : Color.blue;
        BoxCollider col = GetComponent<BoxCollider>();
        if (col != null)
            Gizmos.DrawWireCube(transform.position, col.size);
    }
}
