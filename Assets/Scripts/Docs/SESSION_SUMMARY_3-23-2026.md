# Session Summary — March 23, 2026
## Crimson Nebula — Weapons, Money System, Chest Interactables & Billboard Polish

---

### New: BlasterPistol.cs
- Auto-cast weapon added programmatically to the player by `WorldSpawner`
- Fires at the **nearest enemy with line-of-sight** once per second (interval = 1 / `attackSpeed`)
- Line-of-sight check via `Physics.Raycast` — enemies behind terrain or geometry are skipped
- Damage driven by `GroundPlayerStats.damage.currentValue` — stat buffs apply automatically

### New: PlayerProjectile.cs
- Thin blue capsule (scale 0.04 × 0.9 × 0.04) — visually resembles a laser bolt
- **Homing**: turns toward locked target at 360°/s, travels at 180 u/s
- `_hit` bool guard prevents re-entry after `Destroy` is queued (fixes double-hit / wasp bug)
- Terrain Y check + `Physics.OverlapSphere` for world geometry collision — destroys on impact
- `bounces` field (default 0) — hook for future "Bouncing Bolts" passive item (see `FUTURE_ITEMS_WEAPONS.md`)

---

### New: Money & Kill Reward System
- `EnemyBase.baseMoneyReward` = 13; `rewardScalePerMinute` = 0.20 — rewards scale with `GameTimer`
- `GroundPlayerStats.GainMoney()` / `SpendMoney()` — safe boundary-checked currency methods
- **Money counter HUD** added to `GroundTestHUD` — bottom-right, yellow, `$X,XXX` format with locale commas

---

### New: ChestInteractable.cs
Full chest interaction system added and wired into `WorldSpawner`:

**Targeting**
- XZ distance gate (10 units)
- Horizontal dot-product against `_player.forward` (matches camera yaw — no camera math needed)
- `AIM_DOT_THRESHOLD = 0.5` ≈ 60° forward cone — generous, no pixel-perfect aiming required

**Visuals**
- Yellow highlight on all renderers (URP `_BaseColor` + legacy `color`) when targeted
- Rotating yellow cylinder indicator positioned above terrain surface
- Price label (`TextMesh`) Y-axis billboarded toward player each frame

**Pricing**
- `BASE_PRICE = $25`, doubles per chest opened: `$25 → $50 → $100 → $200…`
- `+$1` per elapsed minute from `GameTimer`
- Static `ChestsOpened` counter reset each run by `WorldSpawner.SpawnAll()`

**Interaction**
- E key opens chest while targeted; deducts price via `SpendMoney()`; logs if insufficient funds
- Chest destroyed on open (`FinishOpen()`) — animation and loot hooks left as TODOs

**Terrain Awareness**
- Indicator and label positioned via `Terrain.SampleHeight` — always above ground even if chest pivot clipped underground
- Chest placement: terrain API (`SampleHeight` + `GetInterpolatedNormal`) for slope alignment; bounds-based lift so bottom of mesh sits just above surface

**Ref Injection (reliability fix)**
- `WorldSpawner` collects all `ChestInteractable` components into `_pendingChests`
- After `SpawnPlayer()`, calls `ci.SetRefs(player, stats, cam)` on every chest — no tag search, no `Camera.main` dependency
- Fallback `ResolveRefs()` path for manually-placed chests uses `FindWithTag("Player")` → `FindObjectOfType<GroundPlayerController>()`

---

### damangePopup.cs — Billboard Fix
- Damage numbers (player and enemy) now rotate on Y-axis each frame to face the camera
- Camera resolved lazily (`Camera.main` → `FindObjectOfType<Camera>`) and cached per instance

---

### WorldSpawner.cs Updates
- `SpawnChests()` — terrain-API placement with slope alignment; stale component + orphaned child cleanup before bounds lift
- `SpawnPlayer()` — injects player/camera refs directly into all pending chests after instantiation
- `BlasterPistol` auto-added if absent on spawned player

---

## Files Changed This Session
| File | Change |
|------|--------|
| `BlasterPistol.cs` | **NEW** — auto-cast line-of-sight weapon |
| `PlayerProjectile.cs` | **NEW** — homing bolt with bounce hook |
| `ChestInteractable.cs` | **NEW** — full chest interaction system |
| `damangePopup.cs` | Camera-facing billboard rotation added |
| `EnemyBase.cs` | `baseMoneyReward` 5→13, `rewardScalePerMinute` 0.10→0.20, `DamagePopup` on hit |
| `GroundTestHUD.cs` | Money counter HUD added (bottom-right) |
| `WorldSpawner.cs` | Chest placement overhaul, ref injection, BlasterPistol auto-add |
| `FUTURE_ITEMS_WEAPONS.md` | **NEW** — Bouncing Bolts item concept documented |

---

---

## Part 2 — Difficulty Tuning, XP System & Polish

### Difficulty Tuning (RoR2 Monsoon reference)
- `EnemySpawner`: base pack 3→**5**, growth 0.5→**1.0/min**, cap 15→**20**, interval 20s→**15s**, reduction 3→**2s/min** (floor still 5s — reaches floor at 5 min instead of instantly)
- `EnemyBase`: `healthScalePerMinute` 0.15→**0.20** (+20%/min, matching RoR2 Monsoon HP curve)

### XP System — RoR2 Style
- `GroundPlayerStats`: starting `expToNextLevel` 100→**80**; level multiplier 1.5→**1.55×** (each level costs 55% more than the last)
- Stat gains per level adjusted: `maxHealth.bonusPerLevel` 20→**30** (+30% base HP, matching RoR2)
- Added `public static event Action<int> OnLevelUp` — the Megabonk/Vamp Survivors weapon choice UI will subscribe here

### HUD — XP Bar + Level Display
- Added `[XP BAR][LVL 5]` row stacked above money counter at bottom-right
- XP bar fills left-to-right; lighter blue (`new Color(0.6f, 0.92f, 1f)`) vs speed text blue
- Level text matches bar color; both auto-size to content

### Weapon & Combat Polish
- `BlasterPistol`: effective range set to **35 units**; `rangeMultiplier` field exposed for item upgrades
- `PlayerProjectile`: hit detection now uses `collider.ClosestPoint()` — shots register anywhere on the enemy model, not just within 1u of the pivot
- `GroundCameraController`: `maxDistance` doubled **12→24** for wider zoom range

---

## Files Changed (Part 2)
| File | Change |
|------|--------|
| `EnemySpawner.cs` | Spawn rate, pack size, cap all increased |
| `EnemyBase.cs` | Health scale rate increased to 0.20/min |
| `GroundPlayerStats.cs` | XP curve, stat bonuses, `OnLevelUp` event |
| `GroundTestHUD.cs` | XP bar + level label added |
| `BlasterPistol.cs` | Range 20→35, `rangeMultiplier` field added |
| `PlayerProjectile.cs` | Hit detection uses `ClosestPoint` on collider |
| `GroundCameraController.cs` | Max zoom distance doubled |

---

## Todo List

### 🔲 Gameplay — Progression
- [ ] Level-up choice UI — pause and present weapon/upgrade picks on level-up (Megabonk/Vamp Survivors style); `GroundPlayerStats.OnLevelUp` hook is ready
- [ ] Item drops from chests (roguelike loot table)
- [ ] Player attack animations and hitbox

### 🔲 Gameplay — Interactables
- [ ] Wire up `PlanetExitZone` — player enters zone to return to space (saves run stats)
- [ ] Wire up boss spawner — highlight on look, spawn boss on interact
- [ ] Boss spawner only activates after minimum time threshold

### 🔲 Gameplay — Boss
- [ ] Design boss (moveset, health pool, phases, death reward)
- [ ] Boss script — movement, attack patterns, time-scaled stats
- [ ] Boss arena boundary enforcement during fight
- [ ] Boss death triggers run-end or special reward

### 🔲 Gameplay — Space Scene
- [ ] Space scene HUD — ship health bar, speed display
- [ ] Space ship death / game over handling
- [ ] Multiple planet entry triggers for Planet 2 & 3

### 🔲 Content
- [ ] Player model and animations
- [ ] Enemy models and animations (currently primitives)
- [ ] Boss model and animations
- [ ] Sound effects — footsteps, hits, damage, death, chest open, level up
- [ ] Background music — space, planet surface, boss fight
- [ ] Planet 2 prefab set (terrain config, enemy mix, chest table, boss)
- [ ] Planet 3 prefab set
- [ ] Skybox variants per planet

### 🔲 Polish / Stability
- [ ] Tune bhop / movement feel on uneven terrain
- [ ] Enemy pathfinding on steep terrain (currently straight-line, gets stuck on slopes)
- [ ] Test and tune invulnerability window (currently 1s)
- [ ] Ensure `SceneTransitionManager` persists when entering play mode directly from `PlanetOneSurface`
