using UnityEngine;

/// <summary>
/// Screen-space waypoint arrow that always points toward the PlanetEntryTrigger.
/// When the target is on-screen a pulsing diamond is drawn over it.
/// When off-screen a directional arrow appears at the screen edge.
/// Auto-attached by SpaceEnemySpawner when DemoScene loads.
/// </summary>
public class WaypointHUD : MonoBehaviour
{
    [Tooltip("Leave null — auto-found from PlanetEntryTrigger at Start.")]
    public Transform target;

    [Header("Style")]
    public Color  waypointColor = new Color(0.30f, 1.00f, 0.50f, 0.90f);
    public float  markerSize    = 30f;
    public float  edgePadding   = 64f;

    // ── Runtime ──────────────────────────────────────────────────────────────

    private Camera    _cam;
    private Texture2D _texFill;
    private Texture2D _texArrow;   // 16×16 upward-pointing arrow
    private GUIStyle  _styleLabel;
    private bool      _stylesReady;

    // ── Unity ────────────────────────────────────────────────────────────────

    void Start()
    {
        _cam = Camera.main;

        if (target == null)
        {
            PlanetEntryTrigger pet = FindObjectOfType<PlanetEntryTrigger>();
            if (pet != null) target = pet.transform;
        }

        _texFill  = MakeSolidTex(Color.white);
        _texArrow = MakeArrowTex();
    }

    void OnDestroy()
    {
        if (_texFill  != null) Destroy(_texFill);
        if (_texArrow != null) Destroy(_texArrow);
    }

    void OnGUI()
    {
        if (target == null || _cam == null) return;
        if (!_stylesReady) InitStyles();

        // Project target to GUI screen space (GUI y = Screen.height - viewport y).
        Vector3 vp = _cam.WorldToScreenPoint(target.position);
        Vector2 sp = new Vector2(vp.x, Screen.height - vp.y);

        float dist  = Vector3.Distance(_cam.transform.position, target.position);
        string label = dist >= 1000f
            ? $"CRATER  {dist / 1000f:F1} km"
            : $"CRATER  {Mathf.RoundToInt(dist)} m";

        bool inFront  = vp.z > 0f;
        bool onScreen = inFront
                     && sp.x > edgePadding && sp.x < Screen.width  - edgePadding
                     && sp.y > edgePadding && sp.y < Screen.height - edgePadding;

        float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f);

        if (onScreen)
        {
            DrawOnScreen(sp, label, pulse);
        }
        else
        {
            Vector2 edge  = ClampToEdge(sp, inFront);
            float   angle = EdgeAngle(edge);
            DrawOffScreen(edge, angle, label, pulse);
        }
    }

    // ── On-screen ────────────────────────────────────────────────────────────

    private void DrawOnScreen(Vector2 sp, string label, float pulse)
    {
        float half = markerSize * 0.5f * (0.8f + 0.2f * pulse);
        GUI.color = new Color(waypointColor.r, waypointColor.g, waypointColor.b,
                              waypointColor.a * pulse);

        // Draw as rotated diamond (45° square).
        Matrix4x4 prev = GUI.matrix;
        GUIUtility.RotateAroundPivot(45f, sp);
        GUI.DrawTexture(new Rect(sp.x - half, sp.y - half, half * 2f, half * 2f), _texFill);
        GUI.matrix = prev;

        GUI.color = Color.white;
        DrawLabel(sp.x, sp.y + half + 6f, label);
    }

    // ── Off-screen ───────────────────────────────────────────────────────────

    private void DrawOffScreen(Vector2 edge, float angle, string label, float pulse)
    {
        GUI.color = new Color(waypointColor.r, waypointColor.g, waypointColor.b,
                              waypointColor.a * pulse);

        Matrix4x4 prev = GUI.matrix;
        GUIUtility.RotateAroundPivot(angle, edge);

        float half = markerSize * 0.5f;
        GUI.DrawTexture(new Rect(edge.x - half, edge.y - half,
                                  markerSize, markerSize), _texArrow);
        GUI.matrix = prev;

        GUI.color = Color.white;
        DrawLabel(edge.x, edge.y + half + 4f, label);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Clamps the target screen position to the viewport edge, with padding.
    /// When the target is behind the camera the direction is flipped.
    /// </summary>
    private Vector2 ClampToEdge(Vector2 sp, bool inFront)
    {
        float cx = Screen.width  * 0.5f;
        float cy = Screen.height * 0.5f;

        Vector2 dir = inFront
            ? new Vector2(sp.x - cx, sp.y - cy)
            : new Vector2(cx - sp.x, cy - sp.y);

        if (dir.sqrMagnitude < 0.001f) dir = Vector2.up;
        dir.Normalize();

        float bx = cx - edgePadding;
        float by = cy - edgePadding;

        float tX = bx / Mathf.Max(Mathf.Abs(dir.x), 0.001f);
        float tY = by / Mathf.Max(Mathf.Abs(dir.y), 0.001f);
        float t  = Mathf.Min(tX, tY);

        return new Vector2(cx + dir.x * t, cy + dir.y * t);
    }

    /// <summary>Angle (degrees, CW) to rotate the upward-pointing arrow to face outward from centre.</summary>
    private float EdgeAngle(Vector2 edge)
    {
        Vector2 fromCentre = new Vector2(
            edge.x - Screen.width  * 0.5f,
            edge.y - Screen.height * 0.5f);
        // Atan2 in GUI y-down space; +90° converts from "right=0" to "up=0".
        return Mathf.Atan2(fromCentre.y, fromCentre.x) * Mathf.Rad2Deg + 90f;
    }

    private void DrawLabel(float cx, float topY, string text)
    {
        const float W = 180f, H = 22f;
        GUI.Label(new Rect(cx - W * 0.5f, topY, W, H), text, _styleLabel);
    }

    private void InitStyles()
    {
        _styleLabel = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperCenter,
            fontSize  = 13,
            fontStyle = FontStyle.Bold,
        };
        _styleLabel.normal.textColor = waypointColor;
        _stylesReady = true;
    }

    // ── Texture helpers ──────────────────────────────────────────────────────

    private static Texture2D MakeSolidTex(Color c)
    {
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    /// <summary>Creates a 16×16 upward-pointing arrow (tip at y=15 in SetPixel coords).</summary>
    private static Texture2D MakeArrowTex()
    {
        const int S = 16;
        var t = new Texture2D(S, S, TextureFormat.RGBA32, false);

        Color clear = new Color(0, 0, 0, 0);
        Color fill  = Color.white;

        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
            t.SetPixel(x, y, clear);

        // Arrowhead triangle (y 8-15): each row widens by 1 px each side as y falls.
        for (int row = 8; row < S; row++)
        {
            int half = S - 1 - row;          // 0 at tip (row=15), 7 at base (row=8)
            int cx   = S / 2;
            for (int x = cx - half; x <= cx + half; x++)
                if (x >= 0 && x < S) t.SetPixel(x, row, fill);
        }

        // Stem (y 0-7): 4 px wide centred
        for (int row = 0; row < 8; row++)
        for (int x = 6; x <= 9; x++)
            t.SetPixel(x, row, fill);

        t.Apply();
        return t;
    }
}
