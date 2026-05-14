# GroundPlayerController — Serialized Fields Reference

Source Engine / Quake movement physics on a Unity `CharacterController`.
Sprint is the default speed; hold **Left Shift** to walk.

---

## Camera

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `groundCamera` | `GroundCameraController` | *(assign in Inspector)* | The camera controller that owns yaw/pitch. The player body rotates each frame to match `groundCamera.Yaw`. Auto-found on `Camera.main` if left empty. |

---

## Ground Movement

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `sprintSpeed` | `float` | `10` m/s | Target horizontal speed while moving normally (sprint is the default mode). |
| `walkSpeed` | `float` | `4` m/s | Target speed while holding **Left Shift**. |
| `groundAccelerate` | `float` | `10` | **sv_accelerate** equivalent. Multiplied by `wishSpeed × dt` each frame to determine how quickly you reach target velocity on the ground. Higher = snappier acceleration from a stop. |
| `groundFriction` | `float` | `4` | **sv_friction** equivalent. Proportional drag applied each grounded frame using the Source formula: `vel *= max(0, speed − control × friction × dt) / speed`. Source default is `4`. Lower = icier, harder to stop; higher = snappier stops. |
| `groundStopSpeed` | `float` | `2` m/s | **sv_stopspeed** equivalent. When your speed falls below this, `control` is clamped to this value so friction scales up — guarantees the player fully stops rather than coasting to zero forever. Source default ≈ `2 m/s`. |

### How ground friction works
At 10 m/s with `friction = 4` and `dt = 0.016`:
- Old `Vector3.Lerp` approach: lost ~30% per frame (too aggressive for bhop).
- Source formula: loses ~6.7% per frame — preserves bhop momentum across a single grounded frame.

---

## Air Movement — Source Engine Style

The **airstrafing bug** that enables surfing and bhopping is intentional and preserved.
The formula only checks the velocity component *in the wish direction* against `airMaxWishSpeed` —
not total speed. By keeping wish direction near-perpendicular to current velocity, the dot product
stays low and the cap is never hit, so speed can keep being added each frame.
Optimal gain angle: `arccos(airMaxWishSpeed / currentSpeed)`.

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `airAccelerate` | `float` | `20` | **sv_airaccelerate** equivalent. CS:S default is `10`; raised to `20` for KZ/long-jump feel — gives noticeably stronger acceleration per strafe cycle without changing the formula shape. |
| `airMaxWishSpeed` | `float` | `6` m/s | Wishspeed cap fed into the air acceleration formula. The primary tuning knob for how forgiving air strafing feels. Controls the effective angle window where you gain speed: `arccos(wishSpeed / speed)` to 90°. See table below. |
| `airTurnBleed` | `float` | `6` | Bleed rate for the perpendicular velocity component when turning past 90°. Angles ≤ 90° (all normal strafing) are completely unaffected. Acts like surf ramp clipping — sharp reversals lose speed while 60–90° strafing angles are untouched. `0` = off, `3` = gentle, `6` = firm (KSF feel), `12` = aggressive. |
| `airTurnBleedMinSpeed` | `float` | `10` m/s | Speed below which turn bleed is completely inactive. Lets you freely build speed from rest through figure-8 or back-and-forth A/D strafing without the reversal penalty. Should match `sprintSpeed` so you can reach normal run pace before bleed kicks in. |
| `airTurnBleedFullSpeed` | `float` | `20` m/s | Speed at which turn bleed reaches full strength. Bleed scales linearly from zero at `airTurnBleedMinSpeed` to `airTurnBleed` at this value. Default is 2× sprint speed — full penalty only once you have real bhop momentum. |

### airMaxWishSpeed angle windows

| Value | Effective gain window | Feel |
|-------|-----------------------|------|
| `2.5` | ~14° | CS:S strict — near-perpendicular strafing required |
| `6.0` | ~37° | KZ / long-jump feel — forgiving A/D strafing |
| `8.0` | ~53° | Very forgiving, wide tolerance for mouse turns |

Higher values also increase per-frame acceleration because `wishSpeed` is used as a multiplier in the formula.

---

## Jumping

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `jumpHeight` | `float` | `2.5` m | Peak jump height. Converted to initial vertical velocity via `sqrt(jumpHeight × -2 × gravity)`. |
| `gravity` | `float` | `-22` m/s² | Downward acceleration applied every frame while airborne. More negative than Unity's default (`-9.81`) for a snappier arc. |
| `jumpBufferTime` | `float` | `0.1` s | How long a jump press is remembered. Allows inputs slightly before landing to fire correctly on the next grounded frame — enables easier bhopping without requiring frame-perfect timing. Keep in the range `0.08–0.12`. |

### Jump + bhop detail
- A `justJumped` flag is set the frame a jump fires. On that frame, `HandleMovement` routes through `AirMove` instead of `GroundMove`, preventing ground friction from scrubbing the horizontal speed you built up during the previous airtime.
- The `OnJump` C# event fires the same frame — used by `GroundAudio` for frame-accurate jump sounds.

---

## Sliding

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `slideDuration` | `float` | `0.65` s | How long a slide lasts before automatically ending. |
| `slideSpeed` | `float` | `15` m/s | Initial slide speed. Lerps down to `0` over `slideDuration`. |
| `slideCapsuleScale` | `float` | `0.5` | Fraction of the default `CharacterController` height used while sliding. `0.5` = half height. The capsule center is adjusted so the player's feet stay grounded. |
| `slideKey` | `KeyCode` | `LeftControl` | Key that triggers a slide. Slides can only start while grounded, not already sliding, and with `horizontalSpeed > 0.5 m/s`. |

---

## Public Read-Only API

These are read by other scripts (camera, audio, HUD) and should not need changing:

| Property / Event | Type | Description |
|-----------------|------|-------------|
| `IsGrounded` | `bool` | True when `CharacterController.isGrounded`. |
| `IsWalking` | `bool` | True while **Left Shift** is held. |
| `IsSliding` | `bool` | True during an active slide. |
| `HorizontalSpeed` | `float` | Current XZ speed in m/s. |
| `OnJump` | `event Action` | Fired the moment a jump executes (after buffer resolves). Subscribe for frame-accurate reactions. |
