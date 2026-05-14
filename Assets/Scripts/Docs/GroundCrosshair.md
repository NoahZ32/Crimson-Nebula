# GroundCrosshair — Serialized Fields Reference

Draws a solid circular dot at the centre of the screen using `OnGUI`.
No Canvas, no prefabs, no UI Camera required.
Attach to **Main Camera** (or any always-active GameObject).

---

## Fields

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `dotRadius` | `float` | `4` px | Radius of the dot in screen pixels. The drawn rect is `dotRadius × 2` on each side. Increase for a larger, more visible dot. |
| `dotColor` | `Color` | `Color.red` — `(1, 0, 0, 1)` | Fill colour of the crosshair dot. Change to any colour; alpha is respected. |

---

## How it works
A 16×16 `Texture2D` is generated in `Awake` by testing each pixel's distance from the centre — pixels within the radius receive `dotColor`, pixels outside are `Color.clear`. This gives a smooth circular shape at a fixed resolution.

In `OnGUI`, the texture is drawn centred on screen:
```
x = Screen.width  / 2 - dotRadius
y = Screen.height / 2 - dotRadius
size = dotRadius × 2
```

The texture is destroyed in `OnDestroy` to avoid memory leaks in the editor.

> **Note:** `dotRadius` controls the *drawn size* (the display rect), not the texture resolution (always 16×16). Increasing `dotRadius` scales the texture up — the dot stays smooth up to about `8 px` radius before visible pixelation.
