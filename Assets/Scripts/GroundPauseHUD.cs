using UnityEngine;

/// <summary>
/// Pause menu — toggled by Escape while playing.
///
/// Exposes the static <see cref="IsAnyMenuOpen"/> flag so other systems
/// (camera, input) can check whether any in-game menu is blocking gameplay.
///
/// Auto-created by WorldSpawner; no manual scene placement required.
/// </summary>
public class GroundPauseHUD : MonoBehaviour
{
    /// <summary>True whenever the pause menu OR the game-over screen is visible.</summary>
    public static bool IsAnyMenuOpen { get; internal set; }

    [Header("Layout")]
    [SerializeField] private float panelWidth  = 420f;
    [SerializeField] private float panelHeight = 368f;

    [Header("Colours")]
    [SerializeField] private Color bgColor     = new Color(0f, 0f, 0f, 0.82f);
    [SerializeField] private Color titleColor  = new Color(0.42f, 0.82f, 1f);
    [SerializeField] private Color buttonColor = new Color(0.18f, 0.18f, 0.18f, 0.92f);
    [SerializeField] private Color buttonHover = new Color(0.30f, 0.30f, 0.30f, 0.95f);

    // State
    private bool    _visible;
    private bool    _debugOpen;
    private Vector2 _debugScroll;

    // Cached debug references (found lazily)
    private GroundPlayerStats _debugStats;
    private WeaponManager     _debugWeapons;

    // Textures
    private Texture2D _texBg;
    private Texture2D _texBtn;
    private Texture2D _texBtnHover;

    // Styles
    private GUIStyle _styleTitle;
    private GUIStyle _styleBtn;
    private GUIStyle _styleSection;
    private bool     _stylesReady;

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Awake()
    {
        _texBg       = MakeTex(bgColor);
        _texBtn      = MakeTex(buttonColor);
        _texBtnHover = MakeTex(buttonHover);
    }

    void OnDestroy()
    {
        Destroy(_texBg);
        Destroy(_texBtn);
        Destroy(_texBtnHover);

        // If this object is destroyed while the menu was open, clean up global state.
        if (_visible)
        {
            IsAnyMenuOpen  = false;
            Time.timeScale = 1f;
            Cursor.visible   = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (_visible)
                Close();
            else if (!IsAnyMenuOpen)   // don't open over the game-over screen
                Open();
        }
    }

    void OnGUI()
    {
        if (!_visible) return;
        if (!_stylesReady) InitStyles();

        if (_debugOpen) { DrawDebugPanel(); return; }

        float cx = Screen.width  * 0.5f;
        float cy = Screen.height * 0.5f;
        float px = cx - panelWidth  * 0.5f;
        float py = cy - panelHeight * 0.5f;

        // Dark panel background
        GUI.DrawTexture(new Rect(px, py, panelWidth, panelHeight), _texBg);

        float contentX = px + 30f;
        float contentW = panelWidth - 60f;
        float y        = py + 28f;

        // Title
        GUI.Label(new Rect(contentX, y, contentW, 56f), "PAUSED", _styleTitle);
        y += 66f;

        // Return to Run
        if (DrawButton(new Rect(contentX, y, contentW, 48f), "Return to Run"))
        {
            SoundManager.Play(SoundEvent.UIClick, isUiSound: true);
            Close();
        }
        y += 58f;

        // Restart Run
        if (DrawButton(new Rect(contentX, y, contentW, 48f), "Restart Run"))
        {
            SoundManager.Play(SoundEvent.UIClick, isUiSound: true);
            Close();
            SceneTransitionManager.Instance?.RestartSurface();
        }
        y += 58f;

        // Return to Main Menu
        if (DrawButton(new Rect(contentX, y, contentW, 48f), "Return to Main Menu"))
        {
            SoundManager.Play(SoundEvent.UIClick, isUiSound: true);
            Close();
            SceneTransitionManager.Instance?.ReturnToHub(clearPlayerData: true);
        }
        y += 58f;

        // Debug
        if (DrawButton(new Rect(contentX, y, contentW, 48f), "Debug"))
        {
            _debugOpen = true;
            if (_debugStats   == null) _debugStats   = FindObjectOfType<GroundPlayerStats>();
            if (_debugWeapons == null) _debugWeapons = FindObjectOfType<WeaponManager>();
        }
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private void Open()
    {
        _visible         = true;
        IsAnyMenuOpen    = true;
        Time.timeScale   = 0f;
        Cursor.visible   = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void Close()
    {
        _visible         = false;
        IsAnyMenuOpen    = false;
        Time.timeScale   = 1f;
        Cursor.visible   = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void InitStyles()
    {
        _styleTitle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 40,
            fontStyle = FontStyle.Bold
        };
        _styleTitle.normal.textColor = titleColor;

        _styleBtn = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 22,
            fontStyle = FontStyle.Bold
        };
        _styleBtn.normal.textColor  = new Color(0.92f, 0.92f, 0.92f, 1f);
        _styleBtn.hover.textColor   = Color.white;
        _styleBtn.normal.background = _texBtn;
        _styleBtn.hover.background  = _texBtnHover;

        _styleSection = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize  = 13,
            fontStyle = FontStyle.Bold
        };
        _styleSection.normal.textColor = new Color(0.55f, 0.55f, 0.55f, 1f);

        _stylesReady = true;
    }

    // -------------------------------------------------------------------------
    // Debug panel
    // -------------------------------------------------------------------------

    private const float DbgW = 520f;
    private const float DbgH = 580f;

    private void DrawDebugPanel()
    {
        float cx = Screen.width  * 0.5f;
        float cy = Screen.height * 0.5f;
        float px = cx - DbgW * 0.5f;
        float py = cy - DbgH * 0.5f;

        GUI.DrawTexture(new Rect(px, py, DbgW, DbgH), _texBg);

        float contentX = px + 20f;
        float contentW = DbgW - 40f;
        float y        = py + 20f;

        // Title
        GUI.Label(new Rect(contentX, y, contentW, 44f), "DEBUG MENU", _styleTitle);
        y += 52f;

        // Scroll view (leaves room for Back button at bottom)
        float scrollH  = DbgH - 52f - 20f - 56f; // title + padding + back button
        Rect  viewRect = new Rect(px + 10f, y, DbgW - 20f, scrollH);

        // Compute content height
        float btnH     = 38f;
        float gap      = 5f;
        float secH     = 26f;
        // weapons: header + 5 buttons; items: header + 9 buttons; utility: header + 2 buttons
        float contentH = secH + 5 * (btnH + gap) + 12f
                       + secH + ItemDatabase.All.Length * (btnH + gap) + 12f
                       + secH + 2 * (btnH + gap);

        _debugScroll = GUI.BeginScrollView(viewRect, _debugScroll,
                            new Rect(0, 0, viewRect.width - 18f, contentH));

        float sw  = viewRect.width - 18f;
        float sy  = 0f;

        // --- WEAPONS ---
        GUI.Label(new Rect(0, sy, sw, secH), "WEAPONS", _styleSection);
        sy += secH;

        DrawDbgWeaponBtn<PlasmaCannon>  (ref sy, sw, btnH, gap, "Give Plasma Cannon");
        DrawDbgWeaponBtn<IonBlade>      (ref sy, sw, btnH, gap, "Give Ion Blade");
        DrawDbgWeaponBtn<ScatterBlaster>(ref sy, sw, btnH, gap, "Give Scatter Blaster");
        DrawDbgWeaponBtn<BoomerangDisc> (ref sy, sw, btnH, gap, "Give Boomerang Disc");
        DrawDbgWeaponBtn<MissilePod>    (ref sy, sw, btnH, gap, "Give Missile Pod");
        sy += 12f;

        // --- ITEMS ---
        GUI.Label(new Rect(0, sy, sw, secH), "ITEMS", _styleSection);
        sy += secH;

        foreach (ItemData item in ItemDatabase.All)
        {
            if (DrawButton(new Rect(0, sy, sw, btnH), $"Give {item.displayName}"))
            {
                _debugStats?.AddItem(item);
                UINotification.Show(item.displayName, item.BonusLabel);
            }
            sy += btnH + gap;
        }
        sy += 12f;

        // --- UTILITY ---
        GUI.Label(new Rect(0, sy, sw, secH), "UTILITY", _styleSection);
        sy += secH;

        if (DrawButton(new Rect(0, sy, sw, btnH), "Force Level Up"))
        {
            if (_debugStats != null)
                _debugStats.GainExperience(_debugStats.expToNextLevel - _debugStats.experience);
        }
        sy += btnH + gap;

        if (DrawButton(new Rect(0, sy, sw, btnH), "Max Money (+99999)"))
            _debugStats?.GainMoney(99999);

        GUI.EndScrollView();

        // Back button (outside scroll, pinned to bottom of panel)
        float backY = py + DbgH - 56f;
        if (DrawButton(new Rect(px + 20f, backY, DbgW - 40f, 46f), "Back"))
            _debugOpen = false;
    }

    private void DrawDbgWeaponBtn<T>(ref float sy, float sw, float btnH, float gap, string label)
        where T : WeaponBase
    {
        bool equipped  = _debugWeapons != null && _debugWeapons.GetComponent<T>() != null;
        bool slotsFull = _debugWeapons != null && _debugWeapons.AllSlotsFilled && !equipped;
        bool disabled  = equipped || slotsFull;

        string text = equipped  ? $"{label}  [equipped]"
                    : slotsFull ? $"{label}  [slots full]"
                    : label;

        Color prev = GUI.color;
        if (disabled) GUI.color = new Color(1f, 1f, 1f, 0.38f);

        if (DrawButton(new Rect(0, sy, sw, btnH), text) && !disabled)
        {
            _debugWeapons.DebugEquipWeapon<T>();
            UINotification.Show(label.Replace("Give ", ""), "Weapon Equipped");
        }

        GUI.color = prev;
        sy += btnH + gap;
    }

    private bool DrawButton(Rect rect, string label)
    {
        bool hover = rect.Contains(Event.current.mousePosition);
        _styleBtn.normal.background = hover ? _texBtnHover : _texBtn;
        return GUI.Button(rect, label, _styleBtn);
    }

    private static Texture2D MakeTex(Color color)
    {
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }
}
