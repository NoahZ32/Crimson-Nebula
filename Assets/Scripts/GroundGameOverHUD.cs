using UnityEngine;

/// <summary>
/// Displays a Game Over overlay when the player dies.
/// Subscribes to GroundPlayerStats.OnPlayerDeath, pauses the game, and shows the cursor.
///
/// Auto-created by GroundPlayerStats.Die() if not already in the scene.
/// </summary>
public class GroundGameOverHUD : MonoBehaviour
{
    [Header("Layout")]
    [SerializeField] private float panelWidth  = 420f;
    [SerializeField] private float panelHeight = 316f;

    [Header("Colours")]
    [SerializeField] private Color bgColor     = new Color(0f, 0f, 0f, 0.82f);
    [SerializeField] private Color titleColor  = new Color(0.90f, 0.15f, 0.15f, 1f);
    [SerializeField] private Color buttonColor = new Color(0.18f, 0.18f, 0.18f, 0.92f);
    [SerializeField] private Color buttonHover = new Color(0.30f, 0.30f, 0.30f, 0.95f);

    // State
    private bool _visible;

    // Textures
    private Texture2D _texBg;
    private Texture2D _texBtn;
    private Texture2D _texBtnHover;

    // Styles
    private GUIStyle _styleTitle;
    private GUIStyle _styleBtn;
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

    void OnEnable()  => GroundPlayerStats.OnPlayerDeath += Show;
    void OnDisable() => GroundPlayerStats.OnPlayerDeath -= Show;

    void OnDestroy()
    {
        Destroy(_texBg);
        Destroy(_texBtn);
        Destroy(_texBtnHover);
    }

    void OnGUI()
    {
        if (!_visible) return;
        if (!_stylesReady) InitStyles();

        float cx = Screen.width  * 0.5f;
        float cy = Screen.height * 0.5f;
        float px = cx - panelWidth  * 0.5f;
        float py = cy - panelHeight * 0.5f;

        // Panel background
        GUI.DrawTexture(new Rect(px, py, panelWidth, panelHeight), _texBg);

        float contentX = px + 30f;
        float contentW = panelWidth - 60f;
        float y        = py + 28f;

        // Title
        GUI.Label(new Rect(contentX, y, contentW, 64f), "GAME OVER", _styleTitle);
        y += 74f;

        // Restart Run
        if (DrawButton(new Rect(contentX, y, contentW, 48f), "Restart Run"))
        {
            Dismiss();
            SceneTransitionManager.Instance?.RestartSurface();
        }
        y += 58f;

        // Return to Main Menu
        if (DrawButton(new Rect(contentX, y, contentW, 48f), "Return to Main Menu"))
        {
            Dismiss();
            SceneTransitionManager.Instance?.ReturnToHub(clearPlayerData: true);
        }
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private void Show()
    {
        _visible                  = true;
        GroundPauseHUD.IsAnyMenuOpen = true;
        Time.timeScale            = 0f;
        Cursor.visible            = true;
        Cursor.lockState          = CursorLockMode.None;
    }

    /// <summary>Called before any scene transition so time and cursor are restored.</summary>
    private void Dismiss()
    {
        _visible                  = false;
        GroundPauseHUD.IsAnyMenuOpen = false;
        Time.timeScale            = 1f;
        Cursor.visible            = false;
        Cursor.lockState          = CursorLockMode.Locked;
    }

    private void InitStyles()
    {
        _styleTitle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 44,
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

        _stylesReady = true;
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
