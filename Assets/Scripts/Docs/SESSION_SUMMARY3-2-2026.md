# Ground Player System — Session Summary

This document covers everything built and iterated on during the ground player movement session.

---

## Overview

Built a complete ground player movement system from scratch in Unity using a `CharacterController`, modelled on Source Engine / Quake movement physics. The system covers movement, camera, audio, HUD, and crosshair — all written without Rigidbody, UI Canvas, or prefab dependencies.

---

## Scripts Created

### GroundPlayerController.cs
The core movement script. Uses a `CharacterController` with world-space horizontal velocity to replicate Source Engine movement physics.

**Features built:**
- WASD movement with sprint (default) and walk (Left Shift)
- Source-style ground friction (`vel *= max(0, speed − control×friction×dt) / speed`) replacing an earlier `Vector3.Lerp` approach that was scrubbing too much speed per frame (~30% vs ~6.7%)
- `groundStopSpeed` — sv_stopspeed equivalent that guarantees a full stop rather than infinite deceleration
- Source Engine / Quake air acceleration formula — the airstrafing "bug" is intentional and preserved. The formula caps the velocity component *in the wish direction*, not total speed, so strafing near-perpendicular to your current velocity keeps adding speed
- Jump buffer (`jumpBufferTime = 0.1s`) — remembers a jump press for a short window before landing, making bhopping easier without requiring frame-perfect timing
- `justJumped` flag — on the frame a jump fires, movement routes through `AirMove` instead of `GroundMove` so ground friction doesn't kill the horizontal speed built during the previous airtime
- Slide system — crouches the `CharacterController` capsule to half height while preserving foot position, with speed lerping to zero over `slideDuration`
- Public API: `IsGrounded`, `IsWalking`, `IsSliding`, `HorizontalSpeed`, `event OnJump`

**Air movement iterations:**
1. Initial implementation with `airAccelerate = 10`, `airMaxWishSpeed = 2.5` — too slow and strict
2. Raised to `airAccelerate = 20`, `airMaxWishSpeed = 6` for KZ / long-jump feel — more forgiving strafe angle window (~37° vs ~14°), stronger per-frame acceleration
3. Added **turn bleed** — when the wish direction is past 90° from current velocity, the perpendicular velocity component is bled each frame. Strafing angles of 60–90° are completely unaffected; only sharp reversals are penalised
4. Added **speed-gated turn bleed** (`airTurnBleedMinSpeed = 10`, `airTurnBleedFullSpeed = 20`) — bleed is zero below sprint speed so you can freely build from rest through figure-8 or back-and-forth A/D strafing without the reversal penalty fighting you. Bleed scales linearly up to full strength at 2× sprint speed

---

### GroundCameraController.cs
Third-person orbital camera. Fully rewritten after the original version was locked on the Y axis.

**Root cause of the Y-axis lock:** The original controller used `target.forward` which depended on the player controller's own rotation — creating a circular dependency that prevented vertical orbit.

**Rewrite:**
- Camera now owns yaw and pitch independently
- Position computed as `focusPos + Quaternion.Euler(pitch, yaw, 0) × Vector3.back × distance`, giving correct spherical orbit at all angles
- `transform.LookAt(focusPos)` keeps the camera always facing the player
- Exposes `public float Yaw` — the player body reads this each frame to match horizontal rotation
- Scroll-wheel zoom with `minDistance` / `maxDistance` clamp
- `Physics.SphereCast` collision detection — camera pulls in when geometry is in the way, smoothed via `positionSmoothing` to avoid pop
- Cursor lock/hide lives here

---

### GroundCrosshair.cs
Red dot crosshair rendered via `OnGUI`. No Canvas or UI Camera required.

- Generates a circular `Texture2D` in `Awake` by testing per-pixel distance from centre
- `dotRadius` and `dotColor` are Inspector-configurable
- Texture destroyed in `OnDestroy` to prevent editor memory leaks

---

### GroundTestHUD.cs
Prototype debug HUD via `OnGUI`.

- **Speed readout** — shows `HorizontalSpeed` in m/s, centred horizontally in the upper screen area, with an auto-sized semi-transparent background
- **Key display** — WASD, Ctrl, and Space keys rendered at the bottom centre of the screen; each key highlights red when held
- All rendering uses 1×1 solid `Texture2D` backgrounds scaled by `GUI.DrawTexture`
- `GUIStyle` objects created lazily inside `OnGUI` (required because `GUI.skin` is only valid there)

---

### GroundAudio.cs
Footstep, jump, and land audio. Attach to the GroundPlayer GameObject alongside the player controller. Requires `AudioSource`.

- **Footsteps** — counting timer (remainder carries forward for consistent cadence), branches on `IsWalking` for sprint vs walk interval, skips when airborne or sliding so the land sound and first footstep don't stack
- **Jump sounds** — subscribed to `player.OnJump` C# event for frame-accurate playback (fires the exact frame the jump executes, not on key press)
- **Land sounds** — detects `wasGrounded → IsGrounded` transition; fall speed is estimated from position delta each frame (`prevY - currentY / dt`) rather than exposing a velocity property on the player controller
- **Anti-repeat shuffle** — `PickRandom(ref lastIndex)` guarantees a different clip is never played back-to-back
- `AudioSource` configured as pure 2D (`spatialBlend = 0`); all playback via `PlayOneShot` so overlapping sounds don't cut each other off

---

## Documentation Created

Five markdown reference files in `Assets/Scripts/Docs/`:

| File | Contents |
|------|----------|
| `GroundPlayerController.md` | Every serialized field with defaults, units, and behavioural description. Includes the Source friction formula, `airMaxWishSpeed` angle table, turn bleed speed-scaling detail, and the full public API |
| `GroundCameraController.md` | Target offset, mouse look clamping, zoom range, position smoothing, SphereCast collision detail, and how yaw feeds back to the player body |
| `GroundAudio.md` | All clip arrays, step intervals, fall threshold, counting-timer cadence explanation, and `PlayOneShot` rationale |
| `GroundTestHUD.md` | All colour/size fields plus a table of the non-serialized layout constants (`KS`, `KG`, `CW`, `CH`, `SW`) |
| `GroundCrosshair.md` | Both fields plus a note on the 16×16 texture resolution and pixelation limit at large radii |

---

## Key Decisions

| Decision | Reason |
|----------|--------|
| `CharacterController` over `Rigidbody` | Source Engine movement is velocity-driven with manual friction/acceleration each frame — fighting Unity's physics solver would be counterproductive |
| World-space `horizontalVelocity` | Required for the Source formula; local-space velocity breaks when strafing at angles |
| Source friction formula over `Vector3.Lerp` | Lerp at `deceleration = 18` was losing ~30% speed per grounded frame. Source formula loses ~6.7% — correct bhop feel |
| `justJumped` flag | Without it, the grounded friction step fires on the same frame as the jump, killing momentum built during airtime |
| Turn bleed gated by speed | Without the speed gate, the bleed penalty was fighting you at low speeds when trying to build from rest — figure-8 strafing was being punished instead of rewarded |
| Event-based jump audio | Polling `Input.GetButtonDown` in the audio script would misfire during buffered jumps. The `OnJump` event fires precisely when the jump actually executes |
| Position-delta fall speed | Avoids coupling `GroundAudio` to the player controller's private `verticalVelocity` field |
