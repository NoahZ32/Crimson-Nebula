using System;
using UnityEngine;

/// <summary>
/// Commander briefing popup shown the first time the player clicks "Enter Ship".
/// Undertale-style typewriter: letters burst out quickly within each word, then
/// a short gap before the next word begins. Punctuation extends the gap.
/// All timing uses unscaled time (game is paused while this is visible).
/// </summary>
public class CommanderDialogueHUD : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Inspector
    // -------------------------------------------------------------------------

    [Header("Commander")]
    [Tooltip("Portrait texture. Leave null to display a labelled placeholder.")]
    public Texture2D commanderPortrait;
    public string    commanderName = "COMMANDER HAYES";

    [Header("Dialogue")]
    [TextArea(6, 20)]
    public string dialogueText =
        "Commander Hayes here. Listen up — we don't have much time.\n\n" +
        "Three days ago we lost all contact with the Kerridan-9 mining colony on the surface below. " +
        "We sent a scout team. What they found was... nothing. " +
        "Every last colonist gone. The drill site cracked something deep in that rock, " +
        "and whatever was down there came up.\n\n" +
        "We're calling them the Crimson. Insectoid. Relentless. " +
        "They've already spread across half the continent and they don't stop moving.\n\n" +
        "Intel says the whole swarm is being coordinated by a single organism — " +
        "a Hive Controller buried in the crater where the colony stood. " +
        "You cut out the Controller, the swarm goes dark.\n\n" +
        "You're the only ship we have in range. " +
        "Get to the crater. Find it. Kill it.\n\n" +
        "Don't come back until it's done.";

    [Header("Typewriter")]
    [Tooltip("Target reading pace. Letter speed is automatically adjusted to hit this value even with punctuation pauses.")]
    public float wordsPerMinute = 270f;
    [Tooltip("Audio clip played for each revealed non-whitespace character.")]
    public AudioClip letterSound;
    [Range(0f, 1f)]
    public float letterVolume   = 0.45f;

    // -------------------------------------------------------------------------
    // Callback
    // -------------------------------------------------------------------------

    public Action onClosed;

    // -------------------------------------------------------------------------
    // Layout
    // -------------------------------------------------------------------------

    private const float PANEL_W  = 960f;
    private const float PANEL_H  = 540f;
    private const float PAD      = 34f;
    private const float PORT_W   = 210f;
    private const float PORT_H   = 300f;
    private const float NAME_H   = 52f;
    private const float PORT_GAP = 8f;
    private const float BORDER_T = 2f;

    // -------------------------------------------------------------------------
    // Colours
    // -------------------------------------------------------------------------

    private static readonly Color ColBg          = new Color(0.03f, 0.04f, 0.09f, 0.97f);
    private static readonly Color ColBorder       = new Color(0.28f, 0.52f, 0.88f, 0.85f);
    private static readonly Color ColPortBg       = new Color(0.07f, 0.09f, 0.16f, 1.00f);
    private static readonly Color ColPortBorder   = new Color(0.18f, 0.32f, 0.62f, 0.80f);
    private static readonly Color ColDialogueBg   = new Color(0.02f, 0.03f, 0.07f, 0.98f);
    private static readonly Color ColName         = new Color(0.42f, 0.84f, 1.00f, 1.00f);
    private static readonly Color ColText         = new Color(0.90f, 0.90f, 0.90f, 1.00f);
    private static readonly Color ColHint         = new Color(0.42f, 0.42f, 0.50f, 1.00f);
    private static readonly Color ColPlaceholder  = new Color(0.28f, 0.32f, 0.46f, 1.00f);

    // -------------------------------------------------------------------------
    // Textures & styles
    // -------------------------------------------------------------------------

    private Texture2D _texBg, _texBorder, _texPortBg, _texPortBorder, _texDialogueBg;
    private GUIStyle  _styleName, _styleText, _styleHint, _stylePlaceholder;
    private bool      _stylesReady;

    // -------------------------------------------------------------------------
    // Typewriter state
    // -------------------------------------------------------------------------

    private bool    _visible;
    private bool    _done;
    private int     _revealed;
    private float   _elapsed;
    private float   _pauseTimer;
    private float   _lastSoundTime;
    private Vector2 _scrollPos;

    private AudioSource _audio;

    private static bool _shownThisSession;
    public  static bool ShownThisSession => _shownThisSession;

    /// <summary>Called by SceneTransitionManager when DemoScene reloads so the
    /// briefing plays again on the next "Enter Ship" press.</summary>
    public static void ResetSession() => _shownThisSession = false;

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Awake()
    {
        _texBg         = MakeTex(ColBg);
        _texBorder     = MakeTex(ColBorder);
        _texPortBg     = MakeTex(ColPortBg);
        _texPortBorder = MakeTex(ColPortBorder);
        _texDialogueBg = MakeTex(ColDialogueBg);

        _audio              = gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake  = false;
        _audio.spatialBlend = 0f;
        _audio.priority     = 64;
    }

    void OnDestroy()
    {
        Destroy(_texBg);       Destroy(_texBorder);
        Destroy(_texPortBg);   Destroy(_texPortBorder);
        Destroy(_texDialogueBg);
    }

    void Update()
    {
        if (!_visible) return;

        if (Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.E)     ||
            Input.GetKeyDown(KeyCode.Return))
        {
            if (!_done) FinishTyping();
            else        Close();
        }

        if (!_done) AdvanceTypewriter();
    }

    private const float minSoundInterval = 0.03f;

    // 6.5 chars/word accounts for spaces + compensates for punctuation pause time,
    // so the net pace stays near the wordsPerMinute target.
    private float CharsPerSecond => wordsPerMinute * 6.5f / 60f;

    private void AdvanceTypewriter()
    {
        if (_pauseTimer > 0f)
        {
            _pauseTimer -= Time.unscaledDeltaTime;
            return;
        }

        _elapsed += Time.unscaledDeltaTime;
        float cps    = CharsPerSecond;
        int   target = Mathf.Min(Mathf.FloorToInt(_elapsed * cps), dialogueText.Length);

        for (int i = _revealed; i < target; i++)
        {
            char c = dialogueText[i];
            if (c != ' ' && c != '\n' && c != '\r')
            {
                if (Time.unscaledTime - _lastSoundTime >= minSoundInterval)
                {
                    PlayLetter();
                    _lastSoundTime = Time.unscaledTime;
                }
            }

            float pause = PunctuationPause(c);
            if (pause > 0f)
            {
                _revealed   = i + 1;
                _elapsed    = _revealed / cps;   // re-sync so no catch-up burst after pause
                _pauseTimer = pause;
                return;
            }
        }

        _revealed = target;
        if (_revealed >= dialogueText.Length)
            _done = true;
    }

    private static float PunctuationPause(char c)
    {
        if (c == '.' || c == '!' || c == '?') return 0.18f;
        if (c == ',' || c == ';' || c == ':') return 0.10f;
        if (c == '—')                          return 0.08f;
        return 0f;
    }

    // -------------------------------------------------------------------------
    // OnGUI
    // -------------------------------------------------------------------------

    void OnGUI()
    {
        if (!_visible) return;
        if (!_stylesReady) InitStyles();

        float cx = Screen.width  * 0.5f;
        float cy = Screen.height * 0.5f;
        float px = cx - PANEL_W * 0.5f;
        float py = cy - PANEL_H * 0.5f;

        // ── Panel ─────────────────────────────────────────────────────────────
        GUI.DrawTexture(new Rect(px, py, PANEL_W, PANEL_H), _texBg);
        GUI.DrawTexture(new Rect(px, py,                         PANEL_W, BORDER_T), _texBorder);
        GUI.DrawTexture(new Rect(px, py + PANEL_H - BORDER_T,   PANEL_W, BORDER_T), _texBorder);
        GUI.DrawTexture(new Rect(px, py,                         BORDER_T, PANEL_H), _texBorder);
        GUI.DrawTexture(new Rect(px + PANEL_W - BORDER_T, py,   BORDER_T, PANEL_H), _texBorder);

        float ix = px + PAD;
        float iy = py + PAD;
        float iw = PANEL_W - PAD * 2f;

        // ── Portrait column ───────────────────────────────────────────────────
        Rect portRect = new Rect(ix, iy + NAME_H + PORT_GAP, PORT_W, PORT_H);

        GUI.DrawTexture(new Rect(portRect.x - 1, portRect.y - 1,
                                 portRect.width + 2, portRect.height + 2), _texPortBorder);
        GUI.DrawTexture(portRect, _texPortBg);

        if (commanderPortrait != null)
            GUI.DrawTexture(portRect, commanderPortrait, ScaleMode.ScaleToFit);
        else
            GUI.Label(portRect, "[ PORTRAIT\nPLACEHOLDER ]", _stylePlaceholder);

        GUI.Label(new Rect(ix, iy, PORT_W, NAME_H), commanderName, _styleName);

        // ── Dialogue box ──────────────────────────────────────────────────────
        float dx  = ix + PORT_W + PAD;
        float dw  = iw - PORT_W - PAD;
        float dh  = NAME_H + PORT_GAP + PORT_H;
        Rect diagRect = new Rect(dx, iy, dw, dh);

        GUI.DrawTexture(diagRect, _texDialogueBg);

        string displayed = dialogueText.Substring(0, _revealed);
        float  textW     = dw - 28f;
        float  contentH  = _styleText.CalcHeight(new GUIContent(displayed), textW) + 16f;
        float  viewH     = dh - 24f;

        _scrollPos.y = Mathf.Max(0f, contentH - viewH);

        GUI.BeginScrollView(new Rect(dx + 14f, iy + 12f, textW, viewH),
                            _scrollPos,
                            new Rect(0f, 0f, textW, contentH),
                            GUIStyle.none, GUIStyle.none);
        GUI.Label(new Rect(0f, 0f, textW, contentH), displayed, _styleText);
        GUI.EndScrollView();

        // Blinking ▼ when done
        if (_done && Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0)
            GUI.Label(new Rect(dx + dw - 30f, iy + dh - 28f, 24f, 24f), "▼", _styleHint);

        // ── Footer hint ───────────────────────────────────────────────────────
        string hint = _done ? "[ SPACE / E  —  Proceed ]" : "[ SPACE / E  —  Skip ]";
        GUI.Label(new Rect(ix, iy + dh + 10f, iw, 22f), hint, _styleHint);
    }

    // -------------------------------------------------------------------------
    // Public API
    // -------------------------------------------------------------------------

    public void Show()
    {
        _visible          = true;
        _done             = false;
        _revealed         = 0;
        _elapsed          = 0f;
        _pauseTimer       = 0f;
        _lastSoundTime    = -999f;
        _scrollPos        = Vector2.zero;
        _shownThisSession = true;
    }

    // -------------------------------------------------------------------------
    // Private helpers
    // -------------------------------------------------------------------------

    private void FinishTyping()
    {
        _revealed   = dialogueText.Length;
        _elapsed    = dialogueText.Length / CharsPerSecond;
        _pauseTimer = 0f;
        _done       = true;
    }

    private void Close()
    {
        _visible = false;
        onClosed?.Invoke();
    }

    private void PlayLetter()
    {
        if (letterSound == null || _audio == null) return;
        _audio.PlayOneShot(letterSound, letterVolume);
    }

    private void InitStyles()
    {
        _styleName = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize  = 18,
            fontStyle = FontStyle.Bold,
            wordWrap  = true,
        };
        _styleName.normal.textColor = ColName;

        _styleText = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize  = 16,
            wordWrap  = true,
            richText  = true,
        };
        _styleText.normal.textColor = ColText;

        _styleHint = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleRight,
            fontSize  = 13,
        };
        _styleHint.normal.textColor = ColHint;

        _stylePlaceholder = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 13,
            wordWrap  = true,
        };
        _stylePlaceholder.normal.textColor = ColPlaceholder;

        _stylesReady = true;
    }

    private static Texture2D MakeTex(Color c)
    {
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }
}
