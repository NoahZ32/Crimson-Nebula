# GroundAudio — Serialized Fields Reference

Footstep, jump, and land audio for the ground player.
Attach to the **GroundPlayer** GameObject alongside `GroundPlayerController`.
Requires an `AudioSource` component (added automatically via `[RequireComponent]`).

All three clip arrays are optional — missing arrays are silently skipped.

---

## References

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `player` | `GroundPlayerController` | *(assign in Inspector)* | The player script this audio system reads state from. Auto-found via tag `"Player"` if left empty. |

---

## Footsteps

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `footstepClips` | `AudioClip[]` | *(empty)* | Pool of footstep sounds. Assign 3–6 clips for variety. The system never plays the same clip twice in a row (anti-repeat shuffle). |
| `sprintStepInterval` | `float` | `0.32` s | Seconds between footstep sounds while sprinting. Lower = faster cadence. |
| `walkStepInterval` | `float` | `0.50` s | Seconds between footstep sounds while walking (Left Shift held). |
| `minMoveSpeed` | `float` | `0.5` m/s | Minimum horizontal speed required to trigger footsteps. Prevents a step sound firing when the player is standing still but barely drifting. |
| `footstepVolume` | `float [0–1]` | `0.65` | Playback volume for each footstep clip. |
| `pitchVariance` | `float [0–0.25]` | `0.07` | Random ± pitch offset added to each footstep. Prevents repeated clips from sounding robotic. `0` = no variation, `0.25` = maximum allowed. |

### Footstep cadence detail
The system uses a **counting timer** (adds `dt` each frame, resets at each interval) rather than a countdown. This means any fractional remainder carries forward — the step rhythm stays consistent at the edges and never drifts out of sync over time.

Steps do **not** reset the timer to zero when the player is airborne or sliding. This prevents a land sound and a footstep from firing simultaneously on the first frame back on the ground.

---

## Jump

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `jumpClips` | `AudioClip[]` | *(empty)* | Pool of jump sounds. Played via the player's `OnJump` C# event — fires on the exact frame the jump executes (after buffer resolves), not when the key is pressed. |
| `jumpVolume` | `float [0–1]` | `0.75` | Playback volume for jump clips. |

Jump sounds use a one-shot random pick without anti-repeat (no `lastIndex` tracking), since back-to-back jumps during a bhop chain are intentional.

---

## Land

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `landClips` | `AudioClip[]` | *(empty)* | Pool of landing sounds. Played when the player transitions from airborne to grounded with sufficient downward speed. |
| `landVolume` | `float [0–1]` | `0.70` | Playback volume for land clips. |
| `landFallThreshold` | `float` | `0.5` m/s | Minimum estimated downward speed required to trigger a land sound. `0.5` catches all landings including bunnyhops. Raise (e.g. `4–6`) to only play on hard falls, suppressing bhop land sounds. |

### Landing detection detail
Fall speed is estimated from the **position delta** each frame (`prevY - currentY / dt`) rather than reading a velocity property from the player. This keeps `GroundAudio` decoupled from `GroundPlayerController`'s internals.

Landing fires when: `!wasGrounded && IsGrounded && estimatedFallSpeed > landFallThreshold`.

---

## AudioSource configuration
The `AudioSource` is configured in `Awake`:
- `playOnAwake = false`
- `spatialBlend = 0` — pure 2D, no world-space attenuation for first-person/self audio.

All sounds use `PlayOneShot` so overlapping clips (e.g. a footstep finishing while a land plays) do not cut each other off.
