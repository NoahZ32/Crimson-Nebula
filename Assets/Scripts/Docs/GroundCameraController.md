# GroundCameraController — Serialized Fields Reference

Third-person orbital camera. Owns yaw and pitch — the player body reads `Yaw` from this script each frame to rotate to match. Attach to **Main Camera**.

---

## Target

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `target` | `Transform` | *(assign in Inspector)* | The Transform the camera orbits around. Auto-found by tag `"Player"` if left empty. |
| `focusOffset` | `Vector3` | `(0, 1.4, 0)` | Offset from `target.position` to the orbit focus point. `Y = 1.4` places the focus at roughly shoulder/head height on a standard-sized player. Increase Y if the camera feels too low. |

---

## Mouse Look

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `mouseSensitivity` | `float` | `2` | Multiplier applied to raw `Mouse X` / `Mouse Y` axes each frame. Scale to taste — `1` is slow, `4+` is fast. |
| `minPitch` | `float` | `-30`° | Lowest the camera can look (below the horizon). Negative = downward. More negative allows looking further down. |
| `maxPitch` | `float` | `70`° | Highest the camera can look (above the horizon). Keeps the camera from flipping upside-down. |

### How yaw/pitch work
- **Yaw** accumulates from `Mouse X` with no clamping — full 360° horizontal rotation.
- **Pitch** accumulates from `Mouse Y` and is clamped to `[minPitch, maxPitch]`.
- Camera position is computed as: `focusPos + Quaternion.Euler(pitch, yaw, 0) × Vector3.back × distance`
- `transform.LookAt(focusPos)` ensures the camera always faces the focus point.
- `Yaw` is exposed as a public property so `GroundPlayerController` can match the player body rotation.

---

## Distance

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `normalDistance` | `float` | `5` m | Starting distance from the focus point. Also the distance restored after collision resolves. |
| `minDistance` | `float` | `1` m | Closest the camera can get (enforced by both scroll and collision). Prevents clipping into the player. |
| `maxDistance` | `float` | `12` m | Furthest the camera can zoom out via scroll wheel. |
| `scrollSensitivity` | `float` | `2` | How much each scroll tick adjusts `desiredDistance`. Higher = faster zoom. |

---

## Smoothing

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `positionSmoothing` | `float` | `12` | `Lerp` speed factor for both position (`Vector3.Lerp`) and distance (`Mathf.Lerp`). Higher = snappier, lower = floatier lag. At `12` with a typical 60 fps the camera reaches ~86% of the target per second. |

---

## Collision

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `collisionDetection` | `bool` | `true` | Enable/disable camera collision. When enabled, the camera pulls in toward the player if geometry is in the way. |
| `collisionRadius` | `float` | `0.3` m | Sphere radius used for `Physics.SphereCast` from focus to camera. Larger radius = camera pulls in earlier before touching walls. |
| `collisionLayers` | `LayerMask` | `-1` (Everything) | Which physics layers can block the camera. Exclude layers like `Player` or `Triggers` to prevent the player's own collider from interfering. |

### Collision detail
A `SphereCast` is fired from `focusPos` toward the ideal camera position each frame.
If it hits, `finalDistance` is clamped to `hit.distance - collisionRadius` (floored at `minDistance`).
`positionSmoothing` is applied to both the distance and world position, so collision pop-in/pop-out is smoothed automatically.

---

## Cursor
Cursor lock and hide are handled in `Start()` — `CursorLockMode.Locked` + `Cursor.visible = false`.
No serialized field; modify in code if you need a different cursor behaviour (e.g. menu pause).
