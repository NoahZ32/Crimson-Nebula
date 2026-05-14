using UnityEngine;

/// <summary>
/// Self-bootstrapping on-screen notification that fades out after a fixed duration.
/// Call UINotification.Show(title, subtitle) from anywhere to display a message.
///
/// Appears at the top-centre of the screen. If a notification is already showing,
/// the new one replaces it immediately.
///
/// Auto-creates itself on first call. No scene placement needed.
/// </summary>
public class UINotification : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Static API
    // -------------------------------------------------------------------------

    private static UINotification _instance;

    public static void Show(string title, string subtitle = "")
    {
        if (_instance == null)
        {
            GameObject go = new GameObject("UINotification");
            _instance = go.AddComponent<UINotification>();
        }
        _instance.Display(title, subtitle);
    }

    // -------------------------------------------------------------------------
    // State
    // -------------------------------------------------------------------------

    private string _title;
    private string _subtitle;
    private float  _showUntil;

    private const float DisplayDuration = 3.0f;
    private const float FadeDuration    = 0.8f;

    // Textures / styles (lazily created inside OnGUI)
    private Texture2D _texBg;
    private GUIStyle  _styleTitle;
    private GUIStyle  _styleSubtitle;
    private bool      _stylesReady;

    private readonly Color BgColor       = new Color(0.08f, 0.08f, 0.12f, 0.92f);
    private readonly Color TitleColor    = new Color(0.42f, 0.82f, 1f);
    private readonly Color SubtitleColor = new Color(0.6f,  0.92f, 1f);

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Awake()
    {
        _texBg = MakeTex(BgColor);
    }

    void OnDestroy()
    {
        Destroy(_texBg);
        if (_instance == this) _instance = null;
    }

    void OnGUI()
    {
        float remaining = _showUntil - Time.time;
        if (remaining <= 0f) return;

        if (!_stylesReady) InitStyles();

        // Fade alpha during the last FadeDuration seconds
        float alpha = remaining < FadeDuration ? remaining / FadeDuration : 1f;

        // Panel dimensions
        const float PanelW = 420f;
        const float PanelH = 76f;
        float px = (Screen.width - PanelW) * 0.5f;
        float py = Screen.height * 0.10f;   // 10% from top — below speedometer/timer

        Color prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha);

        GUI.DrawTexture(new Rect(px, py, PanelW, PanelH), _texBg);
        GUI.Label(new Rect(px, py + 6f,  PanelW, 36f), _title,    _styleTitle);
        GUI.Label(new Rect(px, py + 42f, PanelW, 26f), _subtitle, _styleSubtitle);

        GUI.color = prev;
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private void Display(string title, string subtitle)
    {
        _title     = title;
        _subtitle  = subtitle;
        _showUntil = Time.time + DisplayDuration;
    }

    private void InitStyles()
    {
        _styleTitle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 22,
            fontStyle = FontStyle.Bold
        };
        _styleTitle.normal.textColor = TitleColor;

        _styleSubtitle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 16
        };
        _styleSubtitle.normal.textColor = SubtitleColor;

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
