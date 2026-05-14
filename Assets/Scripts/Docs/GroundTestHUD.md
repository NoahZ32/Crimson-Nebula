# GroundTestHUD — Serialized Fields Reference

Debug / prototype HUD rendered via `OnGUI` (no Canvas, no prefabs required).
Attach to **Main Camera** or any always-active GameObject.

Displays:
- **Speed readout** — horizontal speed in m/s, centred in the upper portion of the screen
- **Key display** — WASD, Ctrl, and Space keys; highlights red when held

---

## References

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `player` | `GroundPlayerController` | *(assign in Inspector)* | Source of `HorizontalSpeed` for the speedometer. Auto-found via tag `"Player"` if left empty. Shows `0.0 u/s` if no player is found. |

---

## Speed Display

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `speedFontSize` | `int` | `30` | Font size for the speed readout label. |
| `speedTextColor` | `Color` | `(0.42, 0.82, 1.0, 1.0)` — light blue | Text colour for the speed number and `u/s` label. |
| `speedBgColor` | `Color` | `(0, 0, 0, 0.52)` — semi-transparent black | Background rectangle colour behind the speed text. Alpha controls how much the scene shows through. |

The background box is auto-sized to fit the text with a small padding (`PAD = 10 px`) on each side. Position is centred horizontally and placed at `7%` from the top of the screen.

---

## Key Display

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `keyFontSize` | `int` | `16` | Font size for key labels (W, A, S, D, CTRL, SPACE). |
| `keyInactiveColor` | `Color` | `(0.11, 0.11, 0.11, 0.85)` — dark grey | Background colour of a key when not pressed. |
| `keyActiveColor` | `Color` | `(0.88, 0.12, 0.12, 0.92)` — red | Background colour of a key when held down. |
| `keyTextColor` | `Color` | `(0.92, 0.92, 0.92, 1.0)` — off-white | Text colour for all key labels (same whether pressed or not). |

### Layout constants (not serialized — edit in code to adjust)

| Constant | Value | Description |
|----------|-------|-------------|
| `KS` | `52 px` | WASD key square side length |
| `KG` | `6 px` | Gap between adjacent keys |
| `CW` | `76 px` | Ctrl key width |
| `CH` | `38 px` | Ctrl / Space key height |
| `SW` | `168 px` | Space bar width |
| `PAD` | `10 px` | Inner padding for speed box |

### Key layout (bottom-centre of screen)
```
        [ W ]
   [ A ][ S ][ D ]
   [ CTRL ][ SPACE          ]
```
The entire block is centred horizontally, anchored `20 px` from the bottom of the screen.

---

## Rendering notes
- All drawing uses `OnGUI` with 1×1 `Texture2D` solid-colour backgrounds scaled by `GUI.DrawTexture`.
- `GUIStyle` objects are created lazily on the first `OnGUI` call (required because `GUI.skin` is only valid inside `OnGUI`).
- Textures are created in `Awake` and destroyed in `OnDestroy` to avoid leaks.
