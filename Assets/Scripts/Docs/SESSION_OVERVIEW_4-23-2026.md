# Session Overview — April 23, 2026
## Crimson Nebula — Enemy Model Integration, Performance Fixes & Bug Fixes

---

## Part 1 — Enemy Model Integration

Established a code-driven model injection pipeline so all three enemy types can display
Mixamo FBX models without prefabs. Spawners set `[HideInInspector]` fields on `EnemyBase`
after `AddComponent` but before `Start()` fires; `SetupVisual()` reads them at init time.

### EnemyBase.cs (UPDATED)
- Added `[HideInInspector] public GameObject modelPrefab`
- Added `[HideInInspector] public RuntimeAnimatorController animatorController`
- Added `[HideInInspector] public float modelScale = 0.01f`
- Added `SetupVisual(PrimitiveType, Color, float runSpeed)` — instantiates Mixamo model as
  child if `modelPrefab` is set, otherwise falls back to `CreatePrimitiveVisual`
- Model child: colliders stripped, `applyRootMotion = false`, `EnemyAnimator` attached
- Model local position set to `(0, -1, 0)` to align feet with ground

### EnemyAnimator.cs (NEW)
- Drives `Speed` (Float), `IsJumping` (Bool), `IsSliding` (Bool) parameters via position delta
- `fullRunSpeed` is `public` so spawners can set it to match each enemy's move speed
- Idle freeze: `_anim.speed = 0` when smoothed speed < `idleThreshold`
- Ground enemies always hold `IsJumping = false`, `IsSliding = false`

### GroundEnemy1.cs / GroundEnemy2.cs / BossEnemy.cs (UPDATED)
- Replaced `CreatePrimitiveVisual(...)` with `SetupVisual(...)` in each `Start()`
- Boss: `transform.localScale = Vector3.one * 3f` now only applies when no model is injected

### EnemySpawner.cs (UPDATED)
- Added per-enemy model fields: `groundEnemy1ModelPrefab`, `groundEnemy1AnimController`,
  `groundEnemy1ModelScale` (default `1.5f`); same for GroundEnemy2
- `CreateEnemy<T>()` accepts `modelPrefab`, `animController`, `modelScale` and injects them
  into the `EnemyBase` fields before `Start()` runs

### BossSpawnerInteractable.cs (UPDATED)
- Added `bossModelPrefab`, `bossAnimController`, `bossModelScale` (default `3.75f`) fields
- Programmatic fallback path now adds `CapsuleCollider` before `BossEnemy`, then injects model refs
- `SetRefs()` extended with optional `bossModelOverride`, `animOverride`, `modelScaleOverride` params

### WorldSpawner.cs (UPDATED)
- Added `bossModelPrefab`, `bossAnimController`, `bossModelScale` inspector fields
- `SpawnBossMarker()` passes all three to `_pendingBossSpawner`
- `SpawnPlayer()` passes them again via `SetRefs()` to cover the late-injection path

### Scale values
| Enemy | Model Scale |
|---|---|
| GroundEnemy1 | 1.5 |
| GroundEnemy2 | 1.5 |
| Boss | 3.75 (1.5 × 2.5) |

---

## Part 2 — Performance Fixes

### DamagePopup (damangePopup.cs) — Fix 1
- `_cam` changed to `private static Camera _sharedCam`
- `FindFirstObjectByType` (was `FindObjectOfType`) now runs **at most once per session**,
  shared across all active popup instances
- Added `ClearCameraCache()` static helper for scene-unload cleanup

### BossEnemy.cs + GroundTestHUD.cs — Fix 2
- Added `public static event Action<BossEnemy> OnBossSpawned` to `BossEnemy`
- Fired at end of `Start()` after health scaling is applied
- `GroundTestHUD` subscribes in `Awake()`, unsubscribes in `OnDestroy()`
- Removed `FindObjectOfType<BossEnemy>()` poll from `GroundTestHUD.Update()` entirely —
  this was running every frame for the first 5+ minutes of every run

### GroundTestHUD.cs — Fix 3
- Added `_cachedScreenW / _cachedScreenH` screen-size tracking
- `RebuildLayout()` pre-computes and caches:
  - `_keyRects[6]` — all six key display Rects (W/A/S/D/Ctrl/Space)
  - `_slotStartX`, `_slotRowY` — weapon slot row position
  - `_healthBgRect` — health bar background Rect
  - `_bossBarX` — boss bar horizontal position
- `RebuildLayout()` called once on first `Update()` and only again on screen resize
- `DrawKeypad()` rewrote to use cached Rects — eliminated 12 `new Rect` constructions per OnGUI call
- `DrawKey()` signature changed from `(float x, float y, float w, float h, ...)` to `(Rect r, ...)`
- `DrawWeaponSlots()`, `DrawHealthBar()`, `DrawBossHealthBar()` all use cached values

---

## Part 3 — Bug Fixes & Warnings

### PlayerAnimator.cs
- Added `ValidateParameters()` in `Awake()` — iterates `_anim.parameters` once and caches
  `_hasSpeed`, `_hasIsJumping`, `_hasIsSliding` booleans
- All `SetFloat`/`SetBool` calls guarded by existence flags — eliminates per-frame error spam
  when the wrong AnimatorController is assigned

### GroundPlayerController.cs
- Added `DeduplicateAudioListeners()` in `Awake()` — finds all `AudioListener` components,
  disables any not inside the player's hierarchy (silences the "two listeners" warning)

### PlanetExitZone.cs
- Removed unused `[SerializeField] private float exitDelay = 1f` (CS0414 warning)

### damangePopup.cs
- `FindObjectOfType` → `FindFirstObjectByType` (CS0618 deprecation warning)

---

## Files Changed This Session

| File | Change |
|---|---|
| `EnemyBase.cs` | modelPrefab/animatorController/modelScale fields; SetupVisual(); model offset (0,-1,0) |
| `EnemyAnimator.cs` | NEW — position-delta animator driver for enemy models |
| `GroundEnemy1.cs` | CreatePrimitiveVisual → SetupVisual |
| `GroundEnemy2.cs` | CreatePrimitiveVisual → SetupVisual |
| `BossEnemy.cs` | SetupVisual; OnBossSpawned event; conditional primitive scale |
| `EnemySpawner.cs` | Model/anim/scale fields per enemy type; CreateEnemy injection |
| `BossSpawnerInteractable.cs` | bossModelPrefab/animController/scale fields; SetRefs overloads |
| `WorldSpawner.cs` | bossModelPrefab/animController/scale fields passed through |
| `PlayerAnimator.cs` | Parameter existence validation; guarded Set calls |
| `GroundPlayerController.cs` | DeduplicateAudioListeners() in Awake |
| `damangePopup.cs` | Static shared camera cache; FindFirstObjectByType |
| `GroundTestHUD.cs` | OnBossSpawned subscription; RebuildLayout() Rect caching; DrawKey refactor |
| `PlanetExitZone.cs` | Removed unused exitDelay field |

---

## TODO List (Updated April 23, 2026)

### ✅ Completed (All Previous Sessions)
- [x] Full SoundManager singleton with 14-source pool
- [x] SoundEventBank ScriptableObject
- [x] Sound wired across all gameplay scripts
- [x] Debug menu in pause screen
- [x] Missile pod upward launch arc + proximity fuse
- [x] Camera zoom distance doubled, scroll speed doubled
- [x] Flyer orbit radius + height tuning
- [x] ScatterBlaster + PlasmaCannon crosshair raycast
- [x] PlasmaOrb arc physics
- [x] Gameplay loop fully closed — spawn boss → kill boss → exit planet → victory screen
- [x] BossSpawnerInteractable — timed activation, look/range gating, world-space label
- [x] BossEnemy three-state combat: Orbit → Burst → Charge → Burst → Orbit cycle
- [x] Boss circle burst attack on every state transition (12 orange projectiles, 360°)
- [x] Boss spread volleys during orbit (3-shot fan, ±8°, faster fire rate)
- [x] Boss stats scale with spawn time (0.35/min — steeper than regular enemies)
- [x] VictoryScreenHUD — full run stats, Restart/Menu buttons
- [x] Boss health bar on HUD (top-center, crimson→orange at 25%)
- [x] Audio volume mix — masterVolume 0.7 + per-event GetMixScale() table
- [x] Speedometer + timer pinned to top screen border
- [x] Weapon slots overhauled — wider, full name, colored left border, no GC per frame
- [x] Items list added to HUD (above health bar, bottom-left)
- [x] Plasma cannon fire rate halved (0.4 → 0.2)
- [x] Player Mixamo model integrated — Running, Running Jump animations, idle freeze
- [x] IsJumping + HasJumpQueued on GroundPlayerController for reliable animation
- [x] Player idle animation from Mixamo
- [x] Enemy models integrated — GroundEnemy1, GroundEnemy2, Boss (Mixamo FBX injection)
- [x] EnemyAnimator.cs — position-delta driven, idle freeze, shared AnimatorController reuse
- [x] DamagePopup camera lookup — static shared cache, runs at most once per session
- [x] BossEnemy.OnBossSpawned event — HUD subscribes instead of polling every frame
- [x] GroundTestHUD layout Rect caching — rebuilt only on screen resize
- [x] Duplicate AudioListener deduplication on player spawn
- [x] PlayerAnimator parameter validation — no error spam on wrong controller
- [x] FindObjectOfType deprecation warnings resolved

### 🔲 Gameplay — Combat & Weapons
- [ ] Weapon upgrade balance pass (damage numbers, cooldowns, splash radii)
- [ ] Difficulty scaling — review HP/damage ramp-up curve for mid/late game
- [ ] Invulnerability window playtesting (currently 1s)

### ✅ Gameplay — Boss
- [x] Boss phase 2 — dual health bar: Phase 1 (red) drains first, Phase 2 (purple) drains after; `OnBossPhase2Started` event; `IsPhase2`, `Phase2CurrentHealth`, `Phase2MaxHealth` properties on BossEnemy

### 🔲 Gameplay — Space Scene
- [x] Space scene HUD — ship health bar, speed display
- [x] Space ship death / game over handling
- [ ] Space intro scene and lead-up to planet

### 🔲 Audio
- [ ] Background music — space, planet surface, boss fight

### 🔲 Polish / Stability
- [ ] Victory screen — weapons and items layout overhaul (too dense/bunched)
- [ ] EnemyAnimator per-frame throttle (every 2nd frame) — carry forward
