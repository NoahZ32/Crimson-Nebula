using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Pause menu for the DemoScene (Space Scene). Toggled with Escape.
/// Auto-created alongside SpaceMainMenuHUD — no manual scene placement required.
/// </summary>
public class SpacePauseHUD : MonoBehaviour
{
    [Header("Layout")]
    [SerializeField] private float panelWidth  = 420f;
    [SerializeField] private float panelHeight = 250f;

    [Header("Colours")]
    [SerializeField] private Color bgColor     = new Color(0f, 0f, 0.08f, 0.88f);
    [SerializeField] private Color titleColor  = new Color(0.42f, 0.82f, 1f, 1f);
    [SerializeField] private Color buttonColor = new Color(0.18f, 0.18f, 0.18f, 0.92f);
    [SerializeField] private Color buttonHover = new Color(0.30f, 0.30f, 0.30f, 0.95f);

    private bool _visible;

    private Texture2D _texBg;
    private Texture2D _texBtn;
    private Texture2D _texBtnHover;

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

    void OnDestroy()
    {
        Destroy(_texBg);
        Destroy(_texBtn);
        Destroy(_texBtnHover);

        if (_visible)
        {
            GroundPauseHUD.IsAnyMenuOpen = false;
            Time.timeScale = 1f;
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (_visible)
                Close();
            else if (!GroundPauseHUD.IsAnyMenuOpen)
                Open();
        }
    }

    void OnGUI()
    {
        if (!_visible) return;
        if (!_stylesReady) InitStyles();

        float cx = Screen.width  * 0.5f;
        float cy = Screen.height * 0.5f;
        float px = cx - panelWidth  * 0.5f;
        float py = cy - panelHeight * 0.5f;

        GUI.DrawTexture(new Rect(px, py, panelWidth, panelHeight), _texBg);

        float contentX = px + 30f;
        float contentW = panelWidth - 60f;
        float y        = py + 28f;

        GUI.Label(new Rect(contentX, y, contentW, 52f), "PAUSED", _styleTitle);
        y += 62f;

        if (DrawButton(new Rect(contentX, y, contentW, 48f), "Return to Game"))
            Close();
        y += 58f;

        if (DrawButton(new Rect(contentX, y, contentW, 48f), "Main Menu"))
        {
            Close();
            SceneManager.LoadScene("DemoScene");
        }
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private void Open()
    {
        _visible                     = true;
        GroundPauseHUD.IsAnyMenuOpen = true;
        Time.timeScale               = 0f;
        Cursor.visible               = true;
        Cursor.lockState             = CursorLockMode.None;
    }

    private void Close()
    {
        _visible                     = false;
        GroundPauseHUD.IsAnyMenuOpen = false;
        Time.timeScale               = 1f;
        // Space scene keeps cursor visible for the mouse virtual stick.
        Cursor.visible   = true;
        Cursor.lockState = CursorLockMode.None;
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
