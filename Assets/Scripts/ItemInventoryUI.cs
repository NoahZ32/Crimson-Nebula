using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tab-press item inventory overlay.
/// Shows all items collected from chests this run in a grid of icon tiles.
///
/// Each tile displays a two-character abbreviation "sprite" using the same convention
/// as the weapon slot HUD: first letter of the item name; if two items in the current
/// inventory share a first letter, both use their first two letters instead.
///
/// The game is NOT paused — this is a quick-look overlay.
/// Press Tab again (or Escape while not paused) to close.
///
/// Auto-created by WorldSpawner. No manual scene placement needed.
/// </summary>
public class ItemInventoryUI : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // State
    // -------------------------------------------------------------------------

    private bool              _visible;
    private GroundPlayerStats _stats;

    // Textures
    private Texture2D _texOverlay;
    private Texture2D _texPanel;
    private Texture2D _texItemBg;

    // Styles
    private GUIStyle _styleTitle;
    private GUIStyle _styleItemAbbr;
    private GUIStyle _styleItemName;
    private GUIStyle _styleEmpty;
    private bool     _stylesReady;

    // Layout
    private const float ItemSize  = 76f;
    private const float ItemGap   = 8f;
    private const int   ItemsPerRow = 8;

    private readonly Color OverlayColor = new Color(0f,    0f,    0f,    0.70f);
    private readonly Color PanelColor   = new Color(0.07f, 0.07f, 0.10f, 0.97f);
    private readonly Color ItemBgColor  = new Color(0.14f, 0.14f, 0.20f, 0.95f);
    private readonly Color TitleColor   = new Color(0.42f, 0.82f, 1f);
    private readonly Color AbbrColor    = new Color(0.6f,  0.92f, 1f);

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Awake()
    {
        _texOverlay = MakeTex(OverlayColor);
        _texPanel   = MakeTex(PanelColor);
        _texItemBg  = MakeTex(ItemBgColor);
    }

    void OnDestroy()
    {
        Destroy(_texOverlay);
        Destroy(_texPanel);
        Destroy(_texItemBg);
    }

    void Update()
    {
        // Lazily resolve player stats
        if (_stats == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) _stats = go.GetComponent<GroundPlayerStats>();
        }

        if (Input.GetKeyDown(KeyCode.Tab)) _visible = true;
        if (Input.GetKeyUp(KeyCode.Tab))   _visible = false;

        // Close if pause menu or game-over opened on top
        if (_visible && GroundPauseHUD.IsAnyMenuOpen)
            _visible = false;
    }

    void OnGUI()
    {
        if (!_visible) return;
        if (!_stylesReady) InitStyles();

        List<ItemData> items = _stats?.collectedItems ?? new List<ItemData>();

        // Compute abbreviations with dupe detection across current inventory
        string[] abbrs = ComputeAbbreviations(items);

        // Panel size
        int   rows   = items.Count == 0 ? 1 : Mathf.CeilToInt((float)items.Count / ItemsPerRow);
        float panelW = ItemsPerRow * ItemSize + (ItemsPerRow - 1) * ItemGap + 40f;
        float panelH = rows * ItemSize + (rows - 1) * ItemGap + 80f;  // 80 for title
        float panelX = (Screen.width  - panelW) * 0.5f;
        float panelY = (Screen.height - panelH) * 0.5f;

        // Dim background
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _texOverlay);

        // Panel
        GUI.DrawTexture(new Rect(panelX, panelY, panelW, panelH), _texPanel);

        // Title
        GUI.Label(new Rect(panelX, panelY + 10f, panelW, 36f), "ITEMS", _styleTitle);

        if (items.Count == 0)
        {
            GUI.Label(new Rect(panelX, panelY + 52f, panelW, 30f), "No items collected yet.", _styleEmpty);
            return;
        }

        // Item grid
        float gridStartX = panelX + 20f;
        float gridStartY = panelY + 54f;

        for (int i = 0; i < items.Count; i++)
        {
            int   col  = i % ItemsPerRow;
            int   row  = i / ItemsPerRow;
            float ix   = gridStartX + col * (ItemSize + ItemGap);
            float iy   = gridStartY + row * (ItemSize + ItemGap);

            Rect itemRect = new Rect(ix, iy, ItemSize, ItemSize);
            GUI.DrawTexture(itemRect, _texItemBg);

            // Abbreviation (large, colored)
            GUI.Label(new Rect(ix, iy + 8f,  ItemSize, 36f), abbrs[i],              _styleItemAbbr);

            // Item name (small, bottom of tile)
            GUI.Label(new Rect(ix + 2f, iy + ItemSize - 28f, ItemSize - 4f, 26f),
                      items[i].displayName, _styleItemName);
        }

        // Close hint
        GUI.Label(new Rect(panelX, panelY + panelH - 24f, panelW, 20f),
                  "[TAB] Hold to view", _styleEmpty);
    }

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private string[] ComputeAbbreviations(List<ItemData> items)
    {
        string[] result = new string[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            string name      = items[i].displayName;
            char   firstChar = name.Length > 0 ? char.ToUpper(name[0]) : '?';

            bool isDupe = false;
            for (int j = 0; j < items.Count; j++)
            {
                if (j == i) continue;
                string other = items[j].displayName;
                if (other.Length > 0 && char.ToUpper(other[0]) == firstChar)
                { isDupe = true; break; }
            }

            result[i] = (isDupe && name.Length >= 2)
                ? name.Substring(0, 2).ToUpper()
                : firstChar.ToString();
        }
        return result;
    }

    private void InitStyles()
    {
        _styleTitle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 26,
            fontStyle = FontStyle.Bold
        };
        _styleTitle.normal.textColor = TitleColor;

        _styleItemAbbr = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 26,
            fontStyle = FontStyle.Bold
        };
        _styleItemAbbr.normal.textColor = AbbrColor;

        _styleItemName = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 10,
            wordWrap  = true
        };
        _styleItemName.normal.textColor = new Color(0.75f, 0.75f, 0.75f, 1f);

        _styleEmpty = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize  = 16
        };
        _styleEmpty.normal.textColor = new Color(0.55f, 0.55f, 0.60f, 1f);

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
