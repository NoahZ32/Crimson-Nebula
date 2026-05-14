using UnityEngine;

/// <summary>
/// Demo HUD showing:
///   - Horizontal speed (u/s) in the upper third of the screen
///   - Timer in the top-right
///   - Health bar in the bottom-right
///   - WASD + Ctrl + Space key display — keys go red when held
///
/// Attach to the Main Camera or any always-active GameObject.
/// Assign Player in the Inspector, or tag the player "Player" for auto-find.
/// </summary>
public class GroundTestHUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GroundPlayerController player;
    private GroundPlayerStats _playerStats;

    [Header("Speed Display")]
    [SerializeField] private int   speedFontSize = 30;
    [SerializeField] private Color speedTextColor = new Color(0.42f, 0.82f, 1f);  // light blue
    [SerializeField] private Color speedBgColor   = new Color(0f, 0f, 0f, 0.52f);

    [Header("Health Bar")]
    [SerializeField] private float healthBarWidth  = 440f;
    [SerializeField] private float healthBarHeight = 56f;
    [SerializeField] private Color healthHighColor = new Color(0.18f, 0.80f, 0.28f);   // green
    [SerializeField] private Color healthLowColor  = new Color(0.85f, 0.15f, 0.15f);   // red
    [SerializeField] private int   healthFontSize  = 26;

    [Header("Money Display")]
    [SerializeField] private int   moneyFontSize = 28;
    [SerializeField] private Color moneyTextColor = new Color(1f, 0.88f, 0.1f);   // yellow

    [Header("XP / Level Display")]
    [SerializeField] private float xpBarWidth  = 200f;
    [SerializeField] private float xpBarHeight = 24f;
    [SerializeField] private int   levelFontSize = 22;
    [SerializeField] private Color xpBarColor  = new Color(0.6f, 0.92f, 1f);   // lighter blue than speed text

    [Header("Key Display")]
    [SerializeField] private int   keyFontSize    = 16;
    [SerializeField] private Color keyInactiveColor = new Color(0.11f, 0.11f, 0.11f, 0.85f);
    [SerializeField] private Color keyActiveColor   = new Color(0.88f, 0.12f, 0.12f, 0.92f);
    [SerializeField] private Color keyTextColor     = new Color(0.92f, 0.92f, 0.92f, 1f);

    // Textures (1×1 solid colour, scaled by GUI.DrawTexture)
    private Texture2D texInactive;
    private Texture2D texActive;
    private Texture2D texSpeedBg;
    private Texture2D texHealthHigh;
    private Texture2D texHealthLow;
    private Texture2D texXPFill;
    private Texture2D texSlotEmpty;
    private Texture2D texSlotFilled;

    // Weapon manager reference (found lazily)
    private WeaponManager _weaponManager;

    // Cached per-slot border textures (avoids per-frame GC alloc)
    private Texture2D[] _slotBorderTexes;
    private Color[]     _slotBorderColors;

    // Boss health bar
    private BossEnemy  _bossEnemy;
    private bool       _bossDefeated;
    private Texture2D  texBossBg;
    private Texture2D  texBossFill;
    private Texture2D  texBossLow;
    private Texture2D  texPhase2Bg;
    private Texture2D  texPhase2Fill;

    // ── Cached layout Rects (rebuilt only when screen size changes) ────────────
    // Avoids recomputing fixed positions and constructing new Rects every OnGUI call.
    private int   _cachedScreenW = -1;
    private int   _cachedScreenH = -1;

    // Key display (W / A / S / D / CTRL / SPACE)
    private readonly Rect[] _keyRects = new Rect[6];

    // Weapon slots
    private float _slotRowY;
    private float _slotStartX;

    // Health bar background
    private Rect  _healthBgRect;

    // Boss bar (x only depends on screen width; y is constant)
    private float _bossBarX;
    private GUIStyle   styleBossLabel;
    private GUIStyle   styleBossHP;

    // Styles — created lazily inside OnGUI (GUI.skin only valid there)
    private GUIStyle styleSpeed;
    private GUIStyle styleKey;
    private GUIStyle styleHealth;
    private GUIStyle styleMoney;
    private GUIStyle styleLevel;
    private GUIStyle styleSlotAbbr;
    private GUIStyle styleSlotName;
    private GUIStyle styleWeaponName;   // larger readable weapon name in filled slots
    private GUIStyle styleSlotNum;      // small slot-number label
    private GUIStyle styleItemHeader;   // "ITEMS" section header
    private GUIStyle styleItemRow;      // individual item name row
    private bool     stylesReady;

    // Layout constants (pixels — feel free to tweak)
    private const float KS  = 52f;   // square key side
    private const float KG  = 6f;    // gap between keys
    private const float CW  = 76f;   // Ctrl key width
    private const float CH  = 38f;   // Ctrl / Space key height
    private const float SW  = 168f;  // Space bar width
    private const float PAD = 10f;   // inner text padding for speed box

    // -------------------------------------------------------------------------
    // Unity Messages
    // -------------------------------------------------------------------------

    void Awake()
    {
        texInactive    = MakeTex(keyInactiveColor);
        texActive      = MakeTex(keyActiveColor);
        texSpeedBg     = MakeTex(speedBgColor);
        texHealthHigh  = MakeTex(healthHighColor);
        texHealthLow   = MakeTex(healthLowColor);
        texXPFill      = MakeTex(xpBarColor);
        texSlotEmpty   = MakeTex(new Color(0.08f, 0.08f, 0.10f, 0.80f));
        texSlotFilled  = MakeTex(new Color(0.12f, 0.12f, 0.18f, 0.92f));

        texBossBg    = MakeTex(new Color(0.08f, 0.02f, 0.02f, 0.88f));
        texBossFill  = MakeTex(new Color(0.80f, 0.10f, 0.10f, 1f));
        texBossLow   = MakeTex(new Color(1.00f, 0.35f, 0.05f, 1f));
        texPhase2Bg  = MakeTex(new Color(0.05f, 0.02f, 0.10f, 0.88f));
        texPhase2Fill = MakeTex(new Color(0.55f, 0.10f, 0.90f, 1f));

        _slotBorderTexes  = new Texture2D[WeaponManager.SlotCount];
        _slotBorderColors = new Color[WeaponManager.SlotCount];
        for (int i = 0; i < WeaponManager.SlotCount; i++)
            _slotBorderColors[i] = Color.clear;

        BossEnemy.OnBossSpawned += HandleBossSpawned;
        BossEnemy.OnBossDied    += HandleBossDied;

        if (player == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go != null)
            {
                player       = go.GetComponent<GroundPlayerController>();
                _playerStats = go.GetComponent<GroundPlayerStats>();
            }
        }
        else
        {
            _playerStats = player.GetComponent<GroundPlayerStats>();
        }
    }

    void Update()
    {
        // Re-acquire stats reference if player spawned after this HUD's Awake.
        if (_playerStats == null && player != null)
            _playerStats = player.GetComponent<GroundPlayerStats>();

        if (_playerStats == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go != null)
            {
                if (player == null) player = go.GetComponent<GroundPlayerController>();
                _playerStats = go.GetComponent<GroundPlayerStats>();
            }
        }

        if (_weaponManager == null && _playerStats != null)
            _weaponManager = _playerStats.GetComponent<WeaponManager>();

        // Rebuild cached layout Rects whenever the screen resolution changes.
        if (Screen.width != _cachedScreenW || Screen.height != _cachedScreenH)
            RebuildLayout();
    }

    /// <summary>
    /// Pre-computes every Rect whose position depends only on screen size.
    /// Called once on first Update and again only if the screen is resized,
    /// so OnGUI never constructs a Rect for fixed-position elements.
    /// </summary>
    private void RebuildLayout()
    {
        _cachedScreenW = Screen.width;
        _cachedScreenH = Screen.height;

        // ── Key display ────────────────────────────────────────────────────────
        float cx          = Screen.width  * 0.5f;
        float bottom      = Screen.height - 20f;
        float ctrlSpaceY  = bottom - CH;
        float asdY        = ctrlSpaceY - KG - KS;
        float wY          = asdY - KG - KS;
        float sX          = cx - KS * 0.5f;
        float rowX        = cx - (CW + KG + SW) * 0.5f;

        _keyRects[0] = new Rect(sX,            wY,          KS, KS);  // W
        _keyRects[1] = new Rect(sX - KS - KG,  asdY,        KS, KS);  // A
        _keyRects[2] = new Rect(sX,            asdY,        KS, KS);  // S
        _keyRects[3] = new Rect(sX + KS + KG,  asdY,        KS, KS);  // D
        _keyRects[4] = new Rect(rowX,          ctrlSpaceY,  CW, CH);  // CTRL
        _keyRects[5] = new Rect(rowX + CW + KG, ctrlSpaceY, SW, CH);  // SPACE

        // ── Weapon slots ───────────────────────────────────────────────────────
        const float SlotW   = 96f;
        const float SlotH   = 52f;
        const float SlotGap = 5f;
        float totalW   = WeaponManager.SlotCount * SlotW + (WeaponManager.SlotCount - 1) * SlotGap;
        _slotStartX    = (Screen.width - totalW) * 0.5f;
        _slotRowY      = Screen.height - 174f - 8f - SlotH;

        // ── Health bar ─────────────────────────────────────────────────────────
        _healthBgRect = new Rect(20f, Screen.height - healthBarHeight - 20f,
                                 healthBarWidth, healthBarHeight);

        // ── Boss bar (x only; y is a constant offset from top) ─────────────────
        _bossBarX = (Screen.width - 500f) * 0.5f;
    }

    private void HandleBossSpawned(BossEnemy boss) => _bossEnemy = boss;

    private void HandleBossDied()
    {
        _bossDefeated = true;
        _bossEnemy    = null;
    }

    void OnGUI()
    {
        if (!stylesReady) InitStyles();

        DrawSpeedometer();
        DrawTimer();
        DrawBossHealthBar();
        DrawItemsList();
        DrawHealthBar();
        DrawMoneyCounter();
        DrawXPBar();
        DrawWeaponSlots();
        DrawKeypad();
    }

    void OnDestroy()
    {
        Destroy(texInactive);
        Destroy(texActive);
        Destroy(texSpeedBg);
        Destroy(texHealthHigh);
        Destroy(texHealthLow);
        Destroy(texXPFill);
        Destroy(texSlotEmpty);
        Destroy(texSlotFilled);
        Destroy(texBossBg);
        Destroy(texBossFill);
        Destroy(texBossLow);
        Destroy(texPhase2Bg);
        Destroy(texPhase2Fill);

        for (int i = 0; i < _slotBorderTexes.Length; i++)
            if (_slotBorderTexes[i] != null) Destroy(_slotBorderTexes[i]);

        BossEnemy.OnBossSpawned -= HandleBossSpawned;
        BossEnemy.OnBossDied    -= HandleBossDied;
    }

    // -------------------------------------------------------------------------
    // Style Initialisation  (must happen inside OnGUI so GUI.skin is valid)
    // -------------------------------------------------------------------------

    void InitStyles()
    {
        styleSpeed = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = speedFontSize,
            fontStyle = FontStyle.Bold
        };
        styleSpeed.normal.textColor = speedTextColor;

        styleKey = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = keyFontSize,
            fontStyle = FontStyle.Bold
        };
        styleKey.normal.textColor = keyTextColor;

        styleHealth = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = healthFontSize,
            fontStyle = FontStyle.Bold
        };
        styleHealth.normal.textColor = new Color(0.95f, 0.95f, 0.95f, 1f);

        styleMoney = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = moneyFontSize,
            fontStyle = FontStyle.Bold
        };
        styleMoney.normal.textColor = moneyTextColor;

        styleLevel = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = levelFontSize,
            fontStyle = FontStyle.Bold
        };
        styleLevel.normal.textColor = xpBarColor;

        styleSlotAbbr = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 22,
            fontStyle = FontStyle.Bold
        };
        styleSlotAbbr.normal.textColor = Color.white;

        styleSlotName = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 10,
            fontStyle = FontStyle.Normal,
            wordWrap  = true
        };
        styleSlotName.normal.textColor = new Color(0.7f, 0.7f, 0.7f, 1f);

        styleBossLabel = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 13,
            fontStyle = FontStyle.Bold,
        };
        styleBossLabel.normal.textColor = new Color(1f, 0.55f, 0.55f, 1f);

        styleBossHP = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 18,
            fontStyle = FontStyle.Bold,
        };
        styleBossHP.normal.textColor = new Color(0.97f, 0.97f, 0.97f, 1f);

        styleWeaponName = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize  = 13,
            fontStyle = FontStyle.Bold,
            wordWrap  = true,
        };
        styleWeaponName.normal.textColor = Color.white;

        styleSlotNum = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 11,
            fontStyle = FontStyle.Normal,
        };
        styleSlotNum.normal.textColor = new Color(0.45f, 0.45f, 0.50f, 1f);

        styleItemHeader = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize  = 12,
            fontStyle = FontStyle.Bold,
        };
        styleItemHeader.normal.textColor = new Color(0.70f, 0.90f, 1.00f, 1f);

        styleItemRow = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize  = 11,
            fontStyle = FontStyle.Normal,
        };
        styleItemRow.normal.textColor = new Color(0.82f, 0.82f, 0.85f, 1f);

        stylesReady = true;
    }

    // -------------------------------------------------------------------------
    // Speed Display  — upper third, centred
    // -------------------------------------------------------------------------

    void DrawSpeedometer()
    {
        float speed = player != null ? player.HorizontalSpeed : 0f;
        string text = $"{speed:F1}  u/s";

        // Measure the text so the background box fits tightly
        Vector2 textSize = styleSpeed.CalcSize(new GUIContent(text));
        float   bw       = textSize.x + PAD * 4f;
        float   bh       = textSize.y + PAD * 2f;
        float   bx       = (Screen.width  - bw) * 0.5f;
        float   by       = 8f;   // pinned to top border

        GUI.DrawTexture(new Rect(bx, by, bw, bh), texSpeedBg);
        GUI.Label(new Rect(bx, by, bw, bh), text, styleSpeed);
    }

    // -------------------------------------------------------------------------
    // Timer Display  — top-right, same style as speedometer
    // -------------------------------------------------------------------------

    void DrawTimer()
    {
        string text = GameTimer.Instance != null
            ? GameTimer.Instance.FormattedTime
            : "00:00";

        Vector2 textSize = styleSpeed.CalcSize(new GUIContent(text));
        float   bw       = textSize.x + PAD * 4f;
        float   bh       = textSize.y + PAD * 2f;
        float   bx       = Screen.width - bw - 10f;   // 10 px from right edge
        float   by       = 8f;                         // same vertical band as speedometer

        GUI.DrawTexture(new Rect(bx, by, bw, bh), texSpeedBg);
        GUI.Label(new Rect(bx, by, bw, bh), text, styleSpeed);
    }

    // -------------------------------------------------------------------------
    // Boss Health Bar  — top-centre, below speedometer
    // Only visible while a BossEnemy exists in the scene.
    // -------------------------------------------------------------------------

    void DrawBossHealthBar()
    {
        if (_bossEnemy == null) return;

        const float BAR_W   = 500f;
        const float BAR_H   = 34f;
        const float LABEL_H = 20f;
        const float BY      = 58f;
        const float BAR_Y   = BY + LABEL_H + 4f;
        const float BAR_GAP = 5f;

        // ── Phase 1 bar ───────────────────────────────────────────────────────
        float current = _bossEnemy.CurrentHealth;
        float max     = _bossEnemy.MaxHealth;
        float pct     = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        // _bossBarX cached in RebuildLayout — only recomputed on screen resize.
        GUI.Label(new Rect(_bossBarX, BY, BAR_W, LABEL_H), "— BOSS —", styleBossLabel);
        GUI.DrawTexture(new Rect(_bossBarX, BAR_Y, BAR_W, BAR_H), texBossBg);

        if (pct > 0f)
        {
            Texture2D fill = pct > 0.25f ? texBossFill : texBossLow;
            GUI.DrawTexture(new Rect(_bossBarX, BAR_Y, BAR_W * pct, BAR_H), fill);
        }

        string hpText = $"{Mathf.CeilToInt(current):N0}  /  {Mathf.RoundToInt(max):N0}";
        GUI.Label(new Rect(_bossBarX, BAR_Y, BAR_W, BAR_H), hpText, styleBossHP);

        // ── Phase 2 bar (only once Phase 2 is active) ────────────────────────
        if (!_bossEnemy.IsPhase2) return;

        float p2Y       = BAR_Y + BAR_H + BAR_GAP;
        float p2Current = _bossEnemy.Phase2CurrentHealth;
        float p2Max     = _bossEnemy.Phase2MaxHealth;
        float p2Pct     = p2Max > 0f ? Mathf.Clamp01(p2Current / p2Max) : 0f;

        GUI.DrawTexture(new Rect(_bossBarX, p2Y, BAR_W, BAR_H), texPhase2Bg);

        if (p2Pct > 0f)
            GUI.DrawTexture(new Rect(_bossBarX, p2Y, BAR_W * p2Pct, BAR_H), texPhase2Fill);

        string p2Text = $"{Mathf.CeilToInt(p2Current):N0}  /  {Mathf.RoundToInt(p2Max):N0}";
        GUI.Label(new Rect(_bossBarX, p2Y, BAR_W, BAR_H), p2Text, styleBossHP);
    }

    // -------------------------------------------------------------------------
    // Health Bar  — bottom-left
    // -------------------------------------------------------------------------

    void DrawHealthBar()
    {
        float current = _playerStats != null ? _playerStats.currentHealth : 0f;
        float max     = _playerStats != null ? _playerStats.maxHealth.currentValue : 100f;
        float pct     = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        // _healthBgRect cached in RebuildLayout.
        GUI.DrawTexture(_healthBgRect, texSpeedBg);

        if (pct > 0f)
        {
            Texture2D fillTex = pct > 0.4f ? texHealthHigh : texHealthLow;
            GUI.DrawTexture(new Rect(_healthBgRect.x, _healthBgRect.y,
                                     healthBarWidth * pct, healthBarHeight), fillTex);
        }

        string label = $"HP  {Mathf.CeilToInt(current)} / {Mathf.RoundToInt(max)}";
        GUI.Label(_healthBgRect, label, styleHealth);
    }

    // -------------------------------------------------------------------------
    // Money Counter  — bottom-right
    // -------------------------------------------------------------------------

    void DrawMoneyCounter()
    {
        int money = _playerStats != null ? _playerStats.money : 0;

        // "N0" inserts locale-appropriate thousands separators and no decimal places.
        // e.g.  0 → "$0"   1300 → "$1,300"   1234567 → "$1,234,567"
        string text = "$" + money.ToString("N0");

        Vector2 textSize = styleMoney.CalcSize(new GUIContent(text));
        float   bw = textSize.x + PAD * 4f;
        float   bh = textSize.y + PAD * 2f;
        float   bx = Screen.width  - bw - 20f;
        float   by = Screen.height - bh - 20f;

        GUI.DrawTexture(new Rect(bx, by, bw, bh), texSpeedBg);
        GUI.Label(new Rect(bx, by, bw, bh), text, styleMoney);
    }

    // -------------------------------------------------------------------------
    // XP Bar + Level  — bottom-right, stacked above money counter
    // Layout:  [========XP BAR========] [LVL 5]
    // -------------------------------------------------------------------------

    void DrawXPBar()
    {
        int   lvl = _playerStats != null ? _playerStats.level          : 1;
        int   xp  = _playerStats != null ? _playerStats.experience     : 0;
        int   cap = _playerStats != null ? _playerStats.expToNextLevel : 80;
        float pct = cap > 0 ? Mathf.Clamp01((float)xp / cap) : 0f;

        string lvlLabel = $"LVL {lvl}";
        Vector2 lvlSize = styleLevel.CalcSize(new GUIContent(lvlLabel));
        float   lvlW    = lvlSize.x + PAD * 2f;
        float   rowH    = xpBarHeight;

        // Anchor: same right edge as money counter, just above it.
        // Approximate money row height from font size + padding.
        float moneyRowH = moneyFontSize + PAD * 2f;
        float by        = Screen.height - 20f - moneyRowH - 6f - rowH;
        float rightEdge = Screen.width  - 20f;

        // Level label (right side)
        float lvlX = rightEdge - lvlW;
        GUI.DrawTexture(new Rect(lvlX, by, lvlW, rowH), texSpeedBg);
        GUI.Label(new Rect(lvlX, by, lvlW, rowH), lvlLabel, styleLevel);

        // XP bar (fills left-to-right, immediately left of level label)
        float barX = lvlX - 6f - xpBarWidth;
        GUI.DrawTexture(new Rect(barX, by, xpBarWidth, rowH), texSpeedBg);
        if (pct > 0f)
            GUI.DrawTexture(new Rect(barX, by, xpBarWidth * pct, rowH), texXPFill);
    }

    // -------------------------------------------------------------------------
    // Key Display  — bottom-centre
    //
    //        [ W ]
    //   [ A ][ S ][ D ]
    //   [ CTRL ][ SPACE          ]
    // -------------------------------------------------------------------------

    void DrawKeypad()
    {
        // Key positions are pre-computed in RebuildLayout — no allocations here.
        DrawKey(_keyRects[0], "W",     Input.GetKey(KeyCode.W));
        DrawKey(_keyRects[1], "A",     Input.GetKey(KeyCode.A));
        DrawKey(_keyRects[2], "S",     Input.GetKey(KeyCode.S));
        DrawKey(_keyRects[3], "D",     Input.GetKey(KeyCode.D));
        DrawKey(_keyRects[4], "CTRL",  Input.GetKey(KeyCode.LeftControl));
        DrawKey(_keyRects[5], "SPACE", Input.GetKey(KeyCode.Space));
    }

    // -------------------------------------------------------------------------
    // Weapon Slots  — bottom-centre, above the key display
    //
    //   [ 1 | BLASTER PISTOL ] [ 2 | PLASMA CANNON ] ...
    // -------------------------------------------------------------------------

    void DrawWeaponSlots()
    {
        if (_weaponManager == null) return;

        const float SlotW   = 96f;
        const float SlotH   = 52f;
        const float SlotGap = 5f;

        WeaponManager.WeaponSlotInfo[] slots = _weaponManager.GetSlotInfo();

        for (int i = 0; i < WeaponManager.SlotCount; i++)
        {
            // _slotStartX and _slotRowY cached in RebuildLayout.
            float x = _slotStartX + i * (SlotW + SlotGap);
            Rect  r = new Rect(x, _slotRowY, SlotW, SlotH);

            WeaponManager.WeaponSlotInfo info = slots[i];
            GUI.DrawTexture(r, info.filled ? texSlotFilled : texSlotEmpty);

            if (info.filled)
            {
                // Cached colored left border — only regenerated when weapon color changes
                if (_slotBorderTexes[i] == null || _slotBorderColors[i] != info.color)
                {
                    if (_slotBorderTexes[i] != null) Destroy(_slotBorderTexes[i]);
                    _slotBorderTexes[i]  = MakeTex(info.color);
                    _slotBorderColors[i] = info.color;
                }
                GUI.DrawTexture(new Rect(x, _slotRowY, 3f, SlotH), _slotBorderTexes[i]);

                // Slot number — small, top-left corner
                styleSlotNum.normal.textColor = new Color(0.50f, 0.50f, 0.55f, 1f);
                GUI.Label(new Rect(x + 5f, _slotRowY + 3f, 16f, 15f), (i + 1).ToString(), styleSlotNum);

                // Weapon name — colored, bold, wrapping
                styleWeaponName.normal.textColor = info.color;
                GUI.Label(new Rect(x + 7f, _slotRowY + 14f, SlotW - 10f, SlotH - 18f), info.weaponName, styleWeaponName);
            }
            else
            {
                // Empty slot — dim centered slot number
                styleSlotNum.normal.textColor = new Color(0.28f, 0.28f, 0.32f, 1f);
                GUI.Label(r, (i + 1).ToString(), styleSlotNum);
            }
        }
    }

    // -------------------------------------------------------------------------
    // Items List  — bottom-left, stacked above the health bar
    // -------------------------------------------------------------------------

    void DrawItemsList()
    {
        if (_playerStats == null) return;
        var items = _playerStats.collectedItems;
        if (items == null || items.Count == 0) return;

        const float LIST_W  = 162f;
        const float ROW_H   = 17f;
        const float IPAD_X  = 8f;
        const float IPAD_Y  = 5f;
        const float HDR_H   = 16f;

        float listH = IPAD_Y + HDR_H + 3f + items.Count * ROW_H + IPAD_Y;
        float bx    = 20f;
        float by    = Screen.height - healthBarHeight - 20f - 6f - listH;

        // Background panel
        GUI.DrawTexture(new Rect(bx, by, LIST_W, listH), texSpeedBg);

        // "ITEMS" header
        GUI.Label(new Rect(bx + IPAD_X, by + IPAD_Y, LIST_W - IPAD_X * 2f, HDR_H),
                  "ITEMS", styleItemHeader);

        float rowY = by + IPAD_Y + HDR_H + 3f;
        foreach (var item in items)
        {
            string name = item != null ? item.displayName : "???";
            GUI.Label(new Rect(bx + IPAD_X, rowY, LIST_W - IPAD_X * 2f, ROW_H),
                      "• " + name, styleItemRow);
            rowY += ROW_H;
        }
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    void DrawKey(Rect r, string label, bool pressed)
    {
        Texture2D bg = pressed ? texActive : texInactive;
        GUI.DrawTexture(r, bg);
        GUI.Label(r, label, styleKey);
    }

    static Texture2D MakeTex(Color color)
    {
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }
}
