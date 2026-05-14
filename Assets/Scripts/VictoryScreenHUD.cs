using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Post-run victory screen displayed after the player boards the ship.
/// Pauses the game, shows run statistics, and offers Restart Run / Main Menu.
///
/// Created and shown by PlanetExitZone via Show(stats, weapons).
/// Follows the same OnGUI pattern as GroundGameOverHUD.
/// </summary>
public class VictoryScreenHUD : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Layout
    // -------------------------------------------------------------------------

    private const float PANEL_W     = 560f;
    private const float PAD         = 28f;
    private const float ROW_H       = 26f;
    private const float BTN_H       = 48f;
    private const float SECTION_GAP = 10f;

    // Computed in Show() once loadout entry counts are known.
    private float _panelH = 680f;

    // -------------------------------------------------------------------------
    // Colours
    // -------------------------------------------------------------------------

    private static readonly Color BgColor      = new Color(0.04f, 0.06f, 0.04f, 0.93f);
    private static readonly Color TitleColor   = new Color(0.25f, 1f,    0.35f, 1f);
    private static readonly Color HeaderColor  = new Color(0.55f, 0.85f, 0.55f, 1f);
    private static readonly Color LabelColor   = new Color(0.75f, 0.75f, 0.75f, 1f);
    private static readonly Color ValueColor   = new Color(1f,    1f,    1f,    1f);
    private static readonly Color BtnColor     = new Color(0.15f, 0.25f, 0.15f, 0.95f);
    private static readonly Color BtnHover     = new Color(0.25f, 0.40f, 0.25f, 1f);

    // -------------------------------------------------------------------------
    // Snapshotted run data
    // -------------------------------------------------------------------------

    private string       _runTime;
    private int          _finalLevel;
    private int          _totalKills;
    private int          _totalDamageDealt;
    private int          _totalDamageTaken;
    private float        _killEfficiency;    // damage dealt per kill
    private int          _totalXP;
    private int          _moneyGained;
    private int          _moneySpent;
    private int          _chestsOpened;
    private int          _nearDeathCount;
    // Deduplicated loadout entries — built in Show(), drawn in OnGUI.
    private readonly List<(string name, int count)> _weaponEntries = new List<(string, int)>();
    private readonly List<(string name, int count)> _itemEntries   = new List<(string, int)>();

    // -------------------------------------------------------------------------
    // UI state
    // -------------------------------------------------------------------------

    private bool      _visible;
    private Texture2D _texBg;
    private Texture2D _texBtn;
    private Texture2D _texBtnHover;
    private Texture2D _texDivider;

    private GUIStyle _styleTitle;
    private GUIStyle _styleHeader;
    private GUIStyle _styleLabel;
    private GUIStyle _styleValue;
    private GUIStyle _styleBtn;
    private bool     _stylesReady;

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Awake()
    {
        _texBg       = MakeTex(BgColor);
        _texBtn      = MakeTex(BtnColor);
        _texBtnHover = MakeTex(BtnHover);
        _texDivider  = MakeTex(new Color(0.3f, 0.5f, 0.3f, 0.6f));
    }

    void OnDestroy()
    {
        Destroy(_texBg);
        Destroy(_texBtn);
        Destroy(_texBtnHover);
        Destroy(_texDivider);
    }

    // -------------------------------------------------------------------------
    // Public API — called by PlanetExitZone
    // -------------------------------------------------------------------------

    /// <summary>
    /// Snapshot all run statistics and show the victory panel.
    /// Call this before any scene transition begins.
    /// </summary>
    public void Show(GroundPlayerStats stats, WeaponManager weapons)
    {
        // Time
        _runTime = GameTimer.Instance != null ? GameTimer.Instance.FormattedTime : "--:--";
        GameTimer.Instance?.StopTimer();

        // Level
        _finalLevel = stats != null ? stats.level : 1;

        // Combat
        _totalKills       = EnemyBase.TotalKills;
        _totalDamageDealt = Mathf.RoundToInt(EnemyBase.TotalDamageDealt);
        _totalDamageTaken = stats != null ? stats.totalDamageTaken : 0;
        _killEfficiency   = _totalKills > 0 ? EnemyBase.TotalDamageDealt / _totalKills : 0f;

        // Economy
        _totalXP      = stats != null ? stats.totalXPGained    : 0;
        _moneyGained  = stats != null ? stats.totalMoneyGained  : 0;
        _moneySpent   = stats != null ? stats.totalMoneySpent   : 0;
        _chestsOpened = ChestInteractable.ChestsOpened;
        _nearDeathCount = stats != null ? stats.nearDeathCount  : 0;

        // Weapons — deduplicated
        _weaponEntries.Clear();
        if (weapons != null)
        {
            var wCounts = new Dictionary<string, int>();
            foreach (WeaponManager.WeaponSlotInfo slot in weapons.GetSlotInfo())
                if (slot.filled)
                    wCounts[slot.weaponName] = wCounts.TryGetValue(slot.weaponName, out int wc) ? wc + 1 : 1;
            foreach (var kv in wCounts)
                _weaponEntries.Add((kv.Key, kv.Value));
        }

        // Items — deduplicated
        _itemEntries.Clear();
        if (stats != null)
        {
            var iCounts = new Dictionary<string, int>();
            foreach (ItemData item in stats.collectedItems)
            {
                string n = item.displayName;
                iCounts[n] = iCounts.TryGetValue(n, out int ic) ? ic + 1 : 1;
            }
            foreach (var kv in iCounts)
                _itemEntries.Add((kv.Key, kv.Value));
        }

        // Dynamic panel height: fixed skeleton + one row per unique weapon/item type.
        const float FIXED_H = PAD + 52f + 30f + 12f            // title block
                            + (ROW_H + 2f + 5 * ROW_H + SECTION_GAP) + 12f  // combat
                            + (ROW_H + 2f + 5 * ROW_H + SECTION_GAP) + 12f  // economy
                            + ROW_H + 2f                        // LOADOUT header
                            + ROW_H                             // "Weapons" sub-label
                            + ROW_H                             // "Items" sub-label
                            + SECTION_GAP + 14f + BTN_H + PAD; // divider + buttons
        _panelH = FIXED_H + (_weaponEntries.Count + _itemEntries.Count) * ROW_H;

        _visible = true;
        GroundPauseHUD.IsAnyMenuOpen = true;
        Time.timeScale   = 0f;
        Cursor.visible   = true;
        Cursor.lockState = CursorLockMode.None;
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
        float py = cy - _panelH * 0.5f;

        GUI.DrawTexture(new Rect(px, py, PANEL_W, _panelH), _texBg);

        float x = px + PAD;
        float w = PANEL_W - PAD * 2f;
        float y = py + PAD;

        // ── Title ─────────────────────────────────────────────────────────────
        GUI.Label(new Rect(x, y, w, 56f), "VICTORY!", _styleTitle);
        y += 52f;

        // Run time sub-label under title
        GUI.Label(new Rect(x, y, w, 24f), $"Run completed in  {_runTime}  ·  Level {_finalLevel}", _styleHeader);
        y += 30f;

        DrawDivider(x, y, w); y += 12f;

        // ── Combat ────────────────────────────────────────────────────────────
        DrawSectionHeader(x, y, w, "COMBAT"); y += ROW_H + 2f;
        DrawStat(x, y, w, "Enemies Killed",     _totalKills.ToString("N0"));       y += ROW_H;
        DrawStat(x, y, w, "Damage Dealt",       _totalDamageDealt.ToString("N0")); y += ROW_H;
        DrawStat(x, y, w, "Damage Taken",       _totalDamageTaken.ToString("N0")); y += ROW_H;
        DrawStat(x, y, w, "Avg Dmg per Kill",   _killEfficiency.ToString("N0"));   y += ROW_H;
        DrawStat(x, y, w, "Near-Death Moments", _nearDeathCount.ToString());        y += ROW_H + SECTION_GAP;

        DrawDivider(x, y, w); y += 12f;

        // ── Economy ───────────────────────────────────────────────────────────
        DrawSectionHeader(x, y, w, "ECONOMY"); y += ROW_H + 2f;
        DrawStat(x, y, w, "XP Gained",      _totalXP.ToString("N0"));                    y += ROW_H;
        DrawStat(x, y, w, "Money Earned",   "$" + _moneyGained.ToString("N0"));           y += ROW_H;
        DrawStat(x, y, w, "Money Spent",    "$" + _moneySpent.ToString("N0"));            y += ROW_H;
        DrawStat(x, y, w, "Net Money",      "$" + (_moneyGained - _moneySpent).ToString("N0")); y += ROW_H;
        DrawStat(x, y, w, "Chests Opened",  _chestsOpened.ToString());                    y += ROW_H + SECTION_GAP;

        DrawDivider(x, y, w); y += 12f;

        // ── Loadout ───────────────────────────────────────────────────────────
        DrawSectionHeader(x, y, w, "LOADOUT"); y += ROW_H + 2f;

        DrawStat(x, y, w, "Weapons", "");  y += ROW_H;
        if (_weaponEntries.Count == 0)
        {
            DrawStat(x, y, w, "    None", "");  y += ROW_H;
        }
        else
        {
            foreach (var e in _weaponEntries)
            {
                DrawStat(x, y, w, "    • " + e.name, e.count > 1 ? $"x{e.count}" : "");
                y += ROW_H;
            }
        }

        DrawStat(x, y, w, "Items", "");  y += ROW_H;
        if (_itemEntries.Count == 0)
        {
            DrawStat(x, y, w, "    None", "");  y += ROW_H;
        }
        else
        {
            foreach (var e in _itemEntries)
            {
                DrawStat(x, y, w, "    • " + e.name, e.count > 1 ? $"x{e.count}" : "");
                y += ROW_H;
            }
        }
        y += SECTION_GAP;

        DrawDivider(x, y, w); y += 14f;

        // ── Buttons ───────────────────────────────────────────────────────────
        float btnW = (w - 16f) * 0.5f;

        if (DrawButton(new Rect(x, y, btnW, BTN_H), "Restart Run"))
        {
            Dismiss();
            SceneTransitionManager.Instance?.RestartSurface();
        }

        if (DrawButton(new Rect(x + btnW + 16f, y, btnW, BTN_H), "Main Menu"))
        {
            Dismiss();
            SceneTransitionManager.Instance?.ReturnToHub(clearPlayerData: false);
        }
    }

    // -------------------------------------------------------------------------
    // Drawing helpers
    // -------------------------------------------------------------------------

    private void DrawSectionHeader(float x, float y, float w, string text)
    {
        GUI.Label(new Rect(x, y, w, ROW_H), text, _styleHeader);
    }

    private void DrawStat(float x, float y, float w, string label, string value)
    {
        float labelW = w * 0.55f;
        float valueX = x + labelW;
        float valueW = w * 0.45f;
        GUI.Label(new Rect(x,      y, labelW, ROW_H), label, _styleLabel);
        GUI.Label(new Rect(valueX, y, valueW, ROW_H), value, _styleValue);
    }

    private void DrawDivider(float x, float y, float w)
    {
        GUI.DrawTexture(new Rect(x, y, w, 1f), _texDivider);
    }

    private bool DrawButton(Rect rect, string label)
    {
        bool hover = rect.Contains(Event.current.mousePosition);
        _styleBtn.normal.background = hover ? _texBtnHover : _texBtn;
        return GUI.Button(rect, label, _styleBtn);
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private void Dismiss()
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
            fontSize  = 48,
            fontStyle = FontStyle.Bold,
        };
        _styleTitle.normal.textColor = TitleColor;

        _styleHeader = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 14,
            fontStyle = FontStyle.Bold,
        };
        _styleHeader.normal.textColor = HeaderColor;

        _styleLabel = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize  = 14,
        };
        _styleLabel.normal.textColor = LabelColor;

        _styleValue = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleRight,
            fontSize  = 14,
            fontStyle = FontStyle.Bold,
        };
        _styleValue.normal.textColor = ValueColor;

        _styleBtn = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 20,
            fontStyle = FontStyle.Bold,
        };
        _styleBtn.normal.textColor  = new Color(0.9f, 1f, 0.9f);
        _styleBtn.hover.textColor   = Color.white;
        _styleBtn.normal.background = _texBtn;
        _styleBtn.hover.background  = _texBtnHover;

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
