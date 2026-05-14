using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Full-screen main menu shown when the DemoScene (Space Scene) loads.
/// Pauses time and blocks ship input until the player clicks "Enter Ship".
///
/// Created automatically by SceneTransitionManager when DemoScene loads.
/// Also self-creates via RuntimeInitializeOnLoadMethod for the case where
/// DemoScene is the very first scene (no SceneTransitionManager in memory yet).
/// </summary>
public class SpaceMainMenuHUD : MonoBehaviour
{
    [Header("Colours")]
    [SerializeField] private Color bgColor       = new Color(0f, 0f, 0.06f, 0.96f);
    [SerializeField] private Color titleColor    = new Color(0.85f, 0.20f, 0.20f, 1f);
    [SerializeField] private Color subtitleColor = new Color(0.42f, 0.82f, 1f, 1f);
    [SerializeField] private Color buttonColor   = new Color(0.18f, 0.18f, 0.18f, 0.92f);
    [SerializeField] private Color buttonHover   = new Color(0.30f, 0.30f, 0.30f, 0.95f);

    private bool _visible;

    private Texture2D _texBg;
    private Texture2D _texBtn;
    private Texture2D _texBtnHover;

    private GUIStyle _styleTitle;
    private GUIStyle _styleSubtitle;
    private GUIStyle _styleBtn;
    private bool     _stylesReady;

    // -------------------------------------------------------------------------
    // Fallback auto-create for play-mode start directly in DemoScene
    // (SceneTransitionManager handles all subsequent loads via OnSceneLoaded)
    // -------------------------------------------------------------------------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreateOnFirstLoad()
    {
        if (SceneManager.GetActiveScene().name != "DemoScene") return;
        if (Object.FindObjectOfType<SpaceMainMenuHUD>() != null) return;

        var go = new GameObject("SpaceMenuManager");
        go.AddComponent<SpaceMainMenuHUD>();
        go.AddComponent<SpacePauseHUD>();
    }

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Awake()
    {
        _texBg       = MakeTex(bgColor);
        _texBtn      = MakeTex(buttonColor);
        _texBtnHover = MakeTex(buttonHover);
    }

    void Start()
    {
        Show();
    }

    void OnDestroy()
    {
        Destroy(_texBg);
        Destroy(_texBtn);
        Destroy(_texBtnHover);

        if (_visible)
            Dismiss();
    }

    void OnGUI()
    {
        if (!_visible) return;
        if (!_stylesReady) InitStyles();

        // Full-screen dark overlay
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _texBg);

        // Centred content column
        float contentW = 520f;
        float cx       = (Screen.width  - contentW) * 0.5f;
        float cy       = Screen.height  * 0.36f;   // slightly above centre

        // Title
        GUI.Label(new Rect(cx, cy,        contentW, 72f), "CRIMSON NEBULA", _styleTitle);

        // Subtitle
        GUI.Label(new Rect(cx, cy + 76f,  contentW, 34f), "Space Combat", _styleSubtitle);

        // Enter Ship button
        if (DrawButton(new Rect(cx, cy + 128f, contentW, 58f), "Enter Ship"))
            OnEnterShipClicked();
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private void OnEnterShipClicked()
    {
        if (!CommanderDialogueHUD.ShownThisSession)
        {
            CommanderDialogueHUD hud = Object.FindObjectOfType<CommanderDialogueHUD>(true);
            if (hud != null)
            {
                _visible     = false;   // hide main menu; game stays paused
                hud.onClosed = Dismiss;
                hud.Show();
                return;
            }
        }
        Dismiss();
    }

    private void Show()
    {
        _visible                     = true;
        GroundPauseHUD.IsAnyMenuOpen = true;
        Time.timeScale               = 0f;
        Cursor.visible               = true;
        Cursor.lockState             = CursorLockMode.None;
    }

    private void Dismiss()
    {
        _visible                     = false;
        GroundPauseHUD.IsAnyMenuOpen = false;
        Time.timeScale               = 1f;
        Cursor.visible               = true;    // space scene keeps cursor visible for virtual stick
        Cursor.lockState             = CursorLockMode.None;
    }

    private void InitStyles()
    {
        _styleTitle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 52,
            fontStyle = FontStyle.Bold
        };
        _styleTitle.normal.textColor = titleColor;

        _styleSubtitle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 22,
            fontStyle = FontStyle.Normal
        };
        _styleSubtitle.normal.textColor = subtitleColor;

        _styleBtn = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 26,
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
