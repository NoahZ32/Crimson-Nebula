using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Full-screen level-up choice overlay (IMGUI, matches existing HUD style).
///
/// Subscribes to GroundPlayerStats.OnLevelUp. When fired:
///   1. Asks WeaponManager for a shuffled pool of 3 choices (weapon upgrades or new weapon unlocks).
///   2. Pauses the game (Time.timeScale=0, GroundPauseHUD.IsAnyMenuOpen=true).
///   3. Draws a full-screen overlay with three selectable item cards.
///   4. On selection: executes the choice's apply action and resumes play.
///
/// New weapon cards use a gold tint to distinguish them from upgrade cards.
///
/// Auto-created by WorldSpawner. No manual scene placement needed.
/// </summary>
public class LevelUpChoiceUI : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // State
    // -------------------------------------------------------------------------

    private bool                _visible;
    private int                 _newLevel;
    private List<LevelUpChoice> _choices;
    private GroundPlayerStats   _stats;

    // Textures
    private Texture2D _texOverlay;
    private Texture2D _texCard;
    private Texture2D _texCardHover;
    private Texture2D _texNewWeapon;
    private Texture2D _texNewWeaponHover;

    // Styles
    private GUIStyle _styleTitle;
    private GUIStyle _styleSubtitle;
    private GUIStyle _styleWeaponCtx;
    private GUIStyle _styleNewWeaponCtx;
    private GUIStyle _styleItemName;
    private GUIStyle _styleItemDesc;
    private GUIStyle _styleItemBonus;
    private bool     _stylesReady;

    // Layout
    private const float CardWidth  = 260f;
    private const float CardHeight = 210f;
    private const float CardGap    = 24f;

    private readonly Color _overlayColor      = new Color(0f,    0f,    0f,    0.80f);
    private readonly Color _cardColor         = new Color(0.10f, 0.10f, 0.14f, 0.97f);
    private readonly Color _cardHoverColor    = new Color(0.20f, 0.22f, 0.30f, 0.97f);
    private readonly Color _newWeaponColor    = new Color(0.18f, 0.14f, 0.04f, 0.97f);
    private readonly Color _newWeaponHover    = new Color(0.28f, 0.22f, 0.06f, 0.97f);
    private readonly Color _titleColor        = new Color(0.42f, 0.82f, 1f);
    private readonly Color _bonusColor        = new Color(0.6f,  0.92f, 1f);
    private readonly Color _newWeaponCtxColor = new Color(1f,    0.85f, 0.2f);

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Awake()
    {
        _texOverlay       = MakeTex(_overlayColor);
        _texCard          = MakeTex(_cardColor);
        _texCardHover     = MakeTex(_cardHoverColor);
        _texNewWeapon     = MakeTex(_newWeaponColor);
        _texNewWeaponHover = MakeTex(_newWeaponHover);
    }

    void OnEnable()  => GroundPlayerStats.OnLevelUp += HandleLevelUp;
    void OnDisable() => GroundPlayerStats.OnLevelUp -= HandleLevelUp;

    void OnDestroy()
    {
        Destroy(_texOverlay);
        Destroy(_texCard);
        Destroy(_texCardHover);
        Destroy(_texNewWeapon);
        Destroy(_texNewWeaponHover);
        if (_visible) CloseMenu();
    }

    void OnGUI()
    {
        if (!_visible) return;
        if (!_stylesReady) InitStyles();

        // Full-screen semi-transparent overlay
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _texOverlay);

        float cx = Screen.width  * 0.5f;
        float cy = Screen.height * 0.5f;

        // Title + subtitle
        float titleY = cy - CardHeight * 0.5f - 96f;
        GUI.Label(new Rect(cx - 300f, titleY,        600f, 60f), "LEVEL UP!",                              _styleTitle);
        GUI.Label(new Rect(cx - 300f, titleY + 56f,  600f, 30f), $"Level {_newLevel} — Choose an upgrade", _styleSubtitle);

        if (_choices == null || _choices.Count == 0) return;

        float totalW = _choices.Count * CardWidth + (_choices.Count - 1) * CardGap;
        float startX = cx - totalW * 0.5f;

        for (int i = 0; i < _choices.Count; i++)
        {
            LevelUpChoice choice = _choices[i];
            float cardX    = startX + i * (CardWidth + CardGap);
            float cardY    = cy - CardHeight * 0.5f;
            Rect  cardRect = new Rect(cardX, cardY, CardWidth, CardHeight);

            bool      hover   = cardRect.Contains(Event.current.mousePosition);
            Texture2D cardTex = choice.isNewWeapon
                ? (hover ? _texNewWeaponHover : _texNewWeapon)
                : (hover ? _texCardHover      : _texCard);

            GUI.DrawTexture(cardRect, cardTex);

            // Weapon context (small label at top of card)
            GUIStyle ctxStyle = choice.isNewWeapon ? _styleNewWeaponCtx : _styleWeaponCtx;
            GUI.Label(new Rect(cardX + 12f, cardY + 8f,                CardWidth - 24f, 20f), choice.weaponContext, ctxStyle);

            // Item name
            GUI.Label(new Rect(cardX + 12f, cardY + 32f,               CardWidth - 24f, 40f), choice.displayName, _styleItemName);

            // Description
            GUI.Label(new Rect(cardX + 12f, cardY + 78f,               CardWidth - 24f, 80f), choice.description, _styleItemDesc);

            // Bonus label
            GUI.Label(new Rect(cardX + 12f, cardY + CardHeight - 44f,  CardWidth - 24f, 34f), choice.bonusLabel,  _styleItemBonus);

            if (hover && Event.current.type == EventType.MouseDown)
                SelectChoice(choice);
        }
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private void HandleLevelUp(int newLevel)
    {
        _newLevel = newLevel;

        WeaponManager wm = FindObjectOfType<WeaponManager>();
        _choices = wm != null ? wm.GetChoices(3) : new List<LevelUpChoice>();

        if (_stats == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) _stats = go.GetComponent<GroundPlayerStats>();
        }

        if (_choices.Count == 0)
        {
            Debug.LogWarning("[LevelUpChoiceUI] No choices available — skipping level-up screen.");
            return;
        }

        OpenMenu();
    }

    private void SelectChoice(LevelUpChoice choice)
    {
        SoundManager.Play(SoundEvent.UIConfirm, isUiSound: true);
        choice.apply?.Invoke();
        Debug.Log($"[LevelUp] Chose: {choice.displayName}");
        CloseMenu();
    }

    private void OpenMenu()
    {
        _visible                     = true;
        GroundPauseHUD.IsAnyMenuOpen = true;
        Time.timeScale               = 0f;
        Cursor.visible               = true;
        Cursor.lockState             = CursorLockMode.None;
    }

    private void CloseMenu()
    {
        _visible                     = false;
        GroundPauseHUD.IsAnyMenuOpen = false;
        Time.timeScale               = 1f;
        Cursor.visible               = false;
        Cursor.lockState             = CursorLockMode.Locked;
    }

    private void InitStyles()
    {
        _styleTitle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 46,
            fontStyle = FontStyle.Bold
        };
        _styleTitle.normal.textColor = _titleColor;

        _styleSubtitle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 20
        };
        _styleSubtitle.normal.textColor = new Color(0.80f, 0.80f, 0.80f, 1f);

        _styleWeaponCtx = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize  = 13,
            fontStyle = FontStyle.Bold
        };
        _styleWeaponCtx.normal.textColor = new Color(0.55f, 0.55f, 0.65f, 1f);

        _styleNewWeaponCtx = new GUIStyle(_styleWeaponCtx);
        _styleNewWeaponCtx.normal.textColor = _newWeaponCtxColor;

        _styleItemName = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperCenter,
            fontSize  = 22,
            fontStyle = FontStyle.Bold,
            wordWrap  = true
        };
        _styleItemName.normal.textColor = Color.white;

        _styleItemDesc = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize  = 15,
            wordWrap  = true
        };
        _styleItemDesc.normal.textColor = new Color(0.78f, 0.78f, 0.78f, 1f);

        _styleItemBonus = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 17,
            fontStyle = FontStyle.Bold
        };
        _styleItemBonus.normal.textColor = _bonusColor;

        _stylesReady = true;
    }

    private static Texture2D MakeTex(Color color)
    {
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }
}
