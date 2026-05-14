# Session Overview — April 12–13, 2026
## Crimson Nebula — Combat Feel, Audio System, Debug Tools & Visual Polish

---

## Part 1 — Missile Pod Tuning

### MissilePod.cs / PlayerProjectile.cs
- Missiles now fire **straight upward** before arcing down toward the target
  - `homingDelay` = 0.15 s — steering is gated behind this window so the upward arc completes before homing kicks in
- Launch velocity reduced **–20%** (first pass), then another **–20%** (second pass) → final `projectileSpeed` = 0.416 f
- `proximityFuseRadius` added to `PlayerProjectile` — detonates when missile enters within **3.5 u** of target center, fixing overshooting flyers that caused endless looping
- Homing now steers toward `col.bounds.center` instead of `transform.position` to land on-target for large enemies

---

## Part 2 — Damage Popup Billboard Fix

### DamagePopup.cs
- Numbers were not reliably facing the camera because `LookRotation(pos - camPos)` points the forward axis *away* from the viewer
- Fixed to: `Quaternion.LookRotation(-_cam.transform.forward, _cam.transform.up)` — always screen-parallel regardless of camera pitch/yaw

---

## Part 3 — Camera Zoom & Scroll Tuning

### GroundCameraController.cs
- `maxDistance` doubled: **24 → 48 u**
- `scrollSensitivity` doubled: **3 → 6**
- Both values are now **forced in `Start()`** to bypass Unity's prefab-serialized value, which was silently overriding code-side defaults

---

## Part 4 — Flyer Enemy Rebalance

### FlyerEnemy.cs
- `orbitRadius` increased **10 → 42 u** — flyers now hold just outside BlasterPistol's effective range (35 u), forcing the player to advance
- `minHeight` reduced **10 → 6 u**, `maxHeight` reduced **20 → 12 u** — eliminates harsh upward look angles while keeping flyers clearly visible above the horizon

---

## Part 5 — ScatterBlaster & PlasmaCannon Crosshair Aiming

### ScatterBlaster.cs / PlasmaCannon.cs
Both weapons now use an **identical screen-center crosshair raycast** pattern:

```
Camera cam = GetComponentInChildren<Camera>() ?? Camera.main;
Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
RaycastAll → sort by distance → skip player colliders
→ accept only TerrainCollider or EnemyBase → aimPoint
```

- Root cause of "aiming at map center": the player camera lacks the `MainCamera` tag, so `Camera.main` returned null. `GetComponentInChildren<Camera>()` resolves the correct camera without relying on tags
- Boss spawner collider (added last session) was being hit at map center before terrain — fixed by filtering raycast results to only `TerrainCollider` or `EnemyBase`

---

## Part 6 — Plasma Cannon Arc Physics

### PlasmaOrb.cs
- Replaced constant-velocity movement with a **velocity + gravity accumulation** model
- First pass: `OrbGravity = 4.5 f`, launch speed `9 f × speedMultiplier`
- Tuning pass (today): `OrbGravity = 1.8 f`, launch speed `15 f × speedMultiplier` — flatter arc, faster travel

### PlasmaCannon.cs
- Added same crosshair raycast as ScatterBlaster (see above)
- Explosion prefab reference moved out of `PlasmaCannon` (runtime `AddComponent<T>()` can't carry serialized values) → stored as `WorldSpawner.plasmaExplosionPrefab`, applied via `PlasmaOrb.ExplosionPrefab` (static) in `SpawnPlayer()`

---

## Part 7 — Ion Blade Visual Polish

### IonBlade.cs
- Slash flash alpha reduced **0.25 → 0.225 f** — 10% more transparent so it's less visually obstructive during melee

---

## Part 8 — World Prop Colliders

### WorldSpawner.cs — `EnsureCollider()`
- New helper added; called during world spawn for:
  - All **rock** GameObjects (convex `MeshCollider` added if none present)
  - All **chests**
  - The **boss spawner**
- Prevents players/projectiles from clipping through decorative geometry

---

## Part 9 — Full Audio System

### New: SoundManager.cs
Singleton (`DontDestroyOnLoad`) with:
- **14-source AudioSource pool** — round-robin with steal-oldest for 2D sounds
- `Play(SoundEvent, isUiSound)` — 2D one-shot
- `PlayAt(SoundEvent, Vector3)` — 3D positioned one-shot
- `PlayLoopOn(SoundEvent, GameObject)` — attaches looping AudioSource to a target object
- `StartHeartbeat()` / `StopHeartbeat()` — dedicated low-health heartbeat loop
- **Anti-repeat**: `PickClip()` avoids re-playing the last clip from a group when multiple clips are available
- `SoundEventBank` ScriptableObject assigned in Inspector (`[CreateAssetMenu(menuName = "Crimson Nebula/Sound Event Bank")]`)

### New: SoundEventBank.cs
- One `SoundClipGroup` per `SoundEvent` enum value
- Each group: `clips[]`, `volume`, `pitchMin`, `pitchMax`
- 30+ events defined (see enum below)

### SoundEvent Enum (complete list)
```
PlayerFootstep, PlayerHit, PlayerDeath, PlayerHeartbeat,
BlasterFire, ScatterBlasterFire, PlasmaCannonFire, MissileFire,
IonBladeSwing, IonBladeHit, BoomerangThrow, BoomerangReturn,
PlasmaExplode, MissileExplode, ProjectileImpact,
EnemyHit, EnemyDeath, EnemyAttack,
FlyerHum, FlyerAlert, FlyerHit, FlyerDeath, FlyerShoot,
ChestOpen, ChestDeny, ItemPickup,
LevelUp, UIClick, UIHover, UIConfirm, UIDeny
```

### Sound Wiring — Scripts Updated
| Script | Events Wired |
|--------|-------------|
| `GroundPlayerController.cs` | `PlayerFootstep` (interval: 0.40s sprint / 0.65s walk) |
| `GroundPlayerStats.cs` | `PlayerHit`, `PlayerDeath`, `LevelUp`; `UpdateHeartbeat()` at <25% HP |
| `EnemyBase.cs` | `EnemyHit` / `FlyerHit`, `EnemyDeath` / `FlyerDeath` (type-checked) |
| `FlyerEnemy.cs` | `FlyerHum` loop on `Start()`, `FlyerAlert` on aggro, `FlyerShoot` on fire |
| `BlasterPistol.cs` | `BlasterFire` |
| `ScatterBlaster.cs` | `ScatterBlasterFire` |
| `PlasmaCannon.cs` | `PlasmaCannonFire` |
| `PlasmaOrb.cs` | `PlasmaExplode` (positional) |
| `MissilePod.cs` | `MissileFire` |
| `IonBlade.cs` | `IonBladeHit` (enemies hit) / `IonBladeSwing` (miss) |
| `BoomerangDisc.cs` | `BoomerangThrow`, `BoomerangReturn` |
| `ChestInteractable.cs` | `ChestOpen`, `ItemPickup`, `ChestDeny` |
| `LevelUpChoiceUI.cs` | `UIConfirm` on pick |
| `GroundPauseHUD.cs` | `UIClick` on all buttons |

---

## Part 10 — Debug Menu

### GroundPauseHUD.cs
- Pause panel height expanded **310 → 368 px** to fit new Debug button
- **Debug** button added at bottom of pause menu
- Debug panel: **520 × 580 px**, scrollable
- Sections:
  - **WEAPONS** — Give Plasma Cannon, Ion Blade, Scatter Blaster, Boomerang Disc, Missile Pod (greyed out if equipped or slots full)
  - **ITEMS** — one button per `ItemData` in `ItemDatabase.All`; calls `_debugStats.AddItem()` + `UINotification.Show()`
  - **UTILITY** — Force Level Up, Max Money (+99999)
- `DrawDbgWeaponBtn<T>()` helper handles disable states and `[equipped]` / `[slots full]` labels

---

## Files Changed This Session

| File | Change |
|------|--------|
| `MissilePod.cs` | Upward launch arc, homingDelay, velocity –40% total |
| `PlayerProjectile.cs` | proximityFuseRadius, bounds.center homing, homingDelay gate |
| `DamagePopup.cs` | Billboard fix — `-cam.transform.forward` rotation |
| `GroundCameraController.cs` | maxDistance 48, scrollSensitivity 6, forced in Start() |
| `FlyerEnemy.cs` | orbitRadius 42, minHeight 6, maxHeight 12; hum/alert/shoot sounds |
| `ScatterBlaster.cs` | Crosshair raycast (GetComponentInChildren + filter) |
| `PlasmaCannon.cs` | Crosshair raycast matching ScatterBlaster |
| `PlasmaOrb.cs` | Velocity + gravity arc; explosion via static ExplosionPrefab; OrbGravity 1.8, speed 15 |
| `IonBlade.cs` | Flash alpha 0.225; hit/swing sound split |
| `BoomerangDisc.cs` | BoomerangThrow + BoomerangReturn sounds |
| `GroundPlayerController.cs` | Footstep timer + PlayerFootstep sound |
| `GroundPlayerStats.cs` | PlayerHit, PlayerDeath, LevelUp, UpdateHeartbeat() |
| `EnemyBase.cs` | EnemyHit/FlyerHit, EnemyDeath/FlyerDeath type-check |
| `ChestInteractable.cs` | ChestOpen, ChestDeny, ItemPickup sounds |
| `LevelUpChoiceUI.cs` | UIConfirm sound on pick |
| `GroundPauseHUD.cs` | Expanded panel, Debug button, full debug sub-panel, UIClick sounds |
| `WorldSpawner.cs` | soundEventBank + plasmaExplosionPrefab fields; EnsureCollider(); SoundManager init |
| `SoundManager.cs` | **NEW** — singleton audio system |
| `SoundEventBank.cs` | **NEW** — ScriptableObject clip bank |

---

## TODO List (Updated April 13, 2026)

### ✅ Completed This Session
- [x] Missile pod upward launch arc before homing
- [x] Missile pod proximity fuse — eliminates overshooting/looping
- [x] Missile pod velocity reduced (×0.6 of original)
- [x] Damage popup always faces camera (billboard fix)
- [x] Camera max zoom distance doubled
- [x] Scroll wheel zoom speed doubled
- [x] Flyers stay outside starting blaster range (force player to advance)
- [x] Flyer height reduced to eliminate harsh upward look angles
- [x] ScatterBlaster crosshair raycast from screen center (correct aim)
- [x] PlasmaCannon crosshair raycast (same pattern as ScatterBlaster)
- [x] PlasmaOrb arc physics (gravity + velocity model)
- [x] PlasmaOrb explosion wired to WorldSpawner-held prefab (bypasses AddComponent null issue)
- [x] Ion blade 10% more transparent
- [x] Convex colliders auto-added to rocks, chests, boss spawner
- [x] Full SoundManager singleton with 14-source pool
- [x] SoundEventBank ScriptableObject — easily swappable clips per event
- [x] Sound wired across all 14 gameplay scripts
- [x] Low-health heartbeat loop (start/stop at 25% HP threshold)
- [x] Debug menu in pause screen (give weapons, give items, force level up, max money)
- [x] PlasmaOrb gravity reduced + velocity increased (flatter, faster arc)

### 🔲 Audio — Needs Asset Setup
- [ ] Tune per-group `volume`, `pitchMin`, `pitchMax` values in playtest

### 🔲 Gameplay — Combat & Weapons
- [ ] **PlasmaOrb** — further velocity/gravity tuning pass if arc still feels off in play
- [ ] Weapon upgrade balance pass (damage numbers, cooldowns, splash radii)

### 🔲 Gameplay — Interactables
- [ ] Wire up `PlanetExitZone` — player enters zone to return to space (saves run stats)
- [ ] Wire up boss spawner — highlight on look, spawn boss on interact
- [ ] Boss spawner only activates after minimum time threshold (e.g. 5 min)

### 🔲 Gameplay — Boss
- [ ] Design boss (moveset, health pool, phases, death reward)
- [ ] Boss script — movement, attack patterns, time-scaled stats
- [ ] Boss arena boundary enforcement during fight
- [ ] Boss death triggers run-end or special reward

### 🔲 Gameplay — Progression
- [ ] Difficulty scaling — review and tune enemy HP/damage ramp-up curve for harder mid/late game
- [ ] Invulnerability window playtesting (currently 1 s)

### 🔲 Gameplay — Space Scene
- [ ] Space scene HUD — ship health bar, speed display
- [ ] Space ship death / game over handling
- [ ] Space intro scene and leadup to the planet

### 🔲 Content
- [ ] Player model and animations (currently capsule)
- [ ] Enemy models and animations (currently primitives)
- [ ] Boss model and animations
- [ ] Background music — space, planet surface, boss fight

### 🔲 Polish / Stability
- [ ] DamagePopup font size reduction (numbers are large)
- [ ] Enemy pathfinding on steep terrain (currently straight-line, gets stuck on slopes)
- [ ] Player attack animations and hitbox polish
