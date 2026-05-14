# Session Overview — March 16, 2026
## Crimson Nebula — Enemy Systems, HUD, Menus & Polish

---

### New: Enemy System (EnemyBase + 3 Enemy Types)

**`EnemyBase.cs`** — shared base for all enemies
- Health, XP/money rewards, time-scaling (health and rewards grow linearly with elapsed minutes)
- `CreatePrimitiveVisual()` — spawns colored primitive child, strips its collider
- `SpawnProjectile()` — fires a colored sphere projectile (URP-compatible coloring)
- `SampleTerrainY(Vector3 pos)` — static helper; returns terrain surface Y beneath any position (used by ground enemies every frame)

**`GroundEnemy1.cs`** — Red cylinder, melee rusher
- Moves straight at player on XZ plane, snaps to terrain height + 1 unit each frame
- Contact damage with 1s cooldown; base 10 dmg, 15 HP

**`GroundEnemy2.cs`** — Orange cylinder, ranged orbiter
- Orbits player at 15u radius, snaps to terrain height + 1 unit each frame
- Fires yellow projectiles; base 5 dmg, 10 HP, 2s shoot interval

**`FlyerEnemy.cs`** — Light-grey sphere, aerial orbiter
- Orbits at 10u radius, 10–20u above player (height oscillates via sine)
- Fires purple projectiles; base 5 dmg, 8 HP, 2.5s shoot interval

**`EnemyProjectile.cs`** — Generic projectile
- Straight-line movement, distance-based hit detection (reliable with `CharacterController`)
- `Init(direction, speed, damage)` called immediately after spawn
- Auto-destroys after 8s

---

### New: EnemySpawner.cs
- First wave after 10s, then every 20s base interval (scales down 3s/min, minimum 5s)
- Wave size: base 3, +0.5/min, max 15
- Weighted type roll: GroundEnemy1 (50), GroundEnemy2 (30), Flyer (20)
- Spawn positions: random angle, 40–80u from player, inside terrain bounds
- Lazy terrain + player resolution in `Update()` — safe against spawn order
- Programmatic enemy creation via generic `CreateEnemy<TEnemy, TCollider>()` (no prefab required)

---

### New: GameTimer.cs
- Singleton, `DontDestroyOnLoad`
- `ElapsedSeconds`, `ElapsedMinutes`, `FormattedTime` ("MM:SS")
- `StartTimer()`, `StopTimer()`, `ResetTimer()`
- Started by `WorldSpawner` at end of `SpawnAll()`; stopped on player death

---

### WorldSpawner Updates
- Spawn radius now computed dynamically: `halfSize - mapEdgeBuffer` (fills terrain to edges)
- Ship spawns at a configurable mid-map radius (not the edge)
- Player spawns adjacent to ship with a 5-unit buffer
- Rarity-based chests: position first, then roll rarity from weighted curve (5 tiers)
- Rocks (3× scale, ±10° tilt) and Trees (20× scale, upright) scattered across map
- Overlap prevention: `_placedObjects` registry + `TryGetClearPoint()` / `IsClear()` helpers
- Skybox assigned via `RenderSettings.skybox`
- Programmatically adds `GroundPlayerStats` and `GroundPauseHUD` if absent on spawned player

---

### New: GroundPlayerStats Integration
- Base health: 100
- `maxLevel = 30`, `money` field, `GainMoney()`, `SpendMoney()`
- `GainExperience()` guards against exceeding max level
- `static event OnPlayerDeath` — fired on death, decoupled from scene transition
- `Die()` stops timer, auto-creates `GroundGameOverHUD` if not in scene, then fires event
- Money persisted through `SceneTransitionManager` on clean exit

---

### New: HUD (GroundTestHUD updates)
- **Timer** — top-right, same style as speedometer, shows MM:SS from `GameTimer`
- **Health bar** — bottom-left, 440×56px, green fill → red below 40% HP, shows "HP current / max"
- Player stats found lazily in `Update()` — safe against late spawns

---

### New: Damage Popups (damangePopup.cs)
- `characterSize` reduced from 1.0 to 0.33 (÷3 scale)

---

### New: GroundGameOverHUD.cs
- Subscribes to `GroundPlayerStats.OnPlayerDeath`; auto-creates itself if not in scene
- Pauses game (`timeScale = 0`), shows cursor, sets `IsAnyMenuOpen = true`
- Buttons: **Restart Run** (reloads `PlanetOneSurface` fresh), **Return to Main Menu** (loads `DemoScene`)

---

### New: GroundPauseHUD.cs
- Escape key toggles; won't open over game-over screen
- Pauses game, shows cursor; Escape or "Return to Run" closes
- Buttons: **Return to Run**, **Restart Run**, **Return to Main Menu**
- `static bool IsAnyMenuOpen` — shared flag used by camera, ship controller, and all menu HUDs
- Auto-created by `WorldSpawner.SpawnPlayer()` — no manual scene placement needed

---

### New: SpaceMainMenuHUD.cs
- Full-screen overlay shown when `DemoScene` loads
- "CRIMSON NEBULA" title + "Space Combat" subtitle + **Enter Ship** button
- Pauses time until dismissed; cursor visible throughout space scene (required for virtual stick)
- Auto-created by `SceneTransitionManager.OnSceneLoaded` on every DemoScene load
- `RuntimeInitializeOnLoadMethod` fallback for play-mode-start directly in DemoScene

### New: SpacePauseHUD.cs
- Escape toggles while in space scene gameplay
- Buttons: **Return to Game**, **Main Menu** (reloads DemoScene → shows main menu)
- Auto-created alongside `SpaceMainMenuHUD`

---

### SceneTransitionManager Updates
- `RestartSurface()` — clears saved data, reloads `PlanetOneSurface`
- `OnSceneLoaded` now clears `IsAnyMenuOpen` on every scene transition (prevents stale menu state)
- `OnSceneLoaded` handles `"DemoScene"` — creates space menus one frame after load

---

### PlayerController2 (Space Ship) Updates
- `Update()` and `FixedUpdate()` early-return when `GroundPauseHUD.IsAnyMenuOpen`
- Ship idles completely while any menu is open

### GroundCameraController Updates
- `HandleMouseLook()` skips when `IsAnyMenuOpen`
- Cursor re-lock block suppressed when `IsAnyMenuOpen` (prevents camera fighting menus)

---

## Architecture Flow (Updated)

```
DemoScene (Space)
  └─ SpaceMainMenuHUD (auto-created) → "Enter Ship"
  └─ SpacePauseHUD   (auto-created) → Escape
  └─ PlanetEntryTrigger
       └─ SceneTransitionManager.LoadScene("PlanetOneSurface", planetId)
            └─ TerrainGenerator.Generate()
                 └─ WorldSpawner.SpawnAll()
                      ├─ Ship, Boss Marker, Chests, Rocks, Trees
                      ├─ GroundPlayer.prefab
                      │    └─ GroundPlayerStats (auto-added)
                      ├─ GroundPauseHUD (auto-created)
                      └─ EnemySpawner (in scene) → waves every N seconds
                           ├─ GroundEnemy1 (melee, terrain-snapped)
                           ├─ GroundEnemy2 (ranged orbit, terrain-snapped)
                           └─ FlyerEnemy   (aerial orbit)

Player Death:
  GroundPlayerStats.Die()
    └─ GameTimer.StopTimer()
    └─ GroundGameOverHUD (auto-created if absent)
    └─ OnPlayerDeath.Invoke()
         └─ GroundGameOverHUD.Show() → Restart / Return to Main Menu
```

---

## Todo List

### ✅ Completed
- [x] Add `GroundTestHUD` to camera/HUD object in `PlanetOneSurface`
- [x] Add `SceneTransitionManager` to `DemoScene`
- [x] Rename `DemoScene` to `SpaceScene` and update all string references
- [x] Test full loop: Space menu → Planet → Enemies → Die → Game Over → Restart
- [x] Verify health bar, pause menu, and scene transitions
- [x] Tune enemy difficulty to RoR2 Monsoon pacing (pack size, interval, HP scaling)
- [x] Verify ground enemies walk on terrain surface
- [x] Chest interactable — yellow highlight, price label, E-key open, doubling price + timer scaling
- [x] Money system — time-scaled kill rewards, HUD counter bottom-right ($X,XXX)
- [x] XP system — RoR2 1.55× curve, +30% HP/+20% damage per level, XP bar + level HUD
- [x] Player weapon — BlasterPistol auto-cast, homing projectiles, 35u range, line-of-sight
- [x] Projectile hit detection uses `ClosestPoint` on collider (top/side of models register)
- [x] Damage popups and chest price label Y-axis billboard toward camera/player
- [x] Camera max zoom distance doubled (12 → 24)
- [x] BlasterPistol `rangeMultiplier` field exposed for item upgrades
- [x] `OnLevelUp` event hook ready for level-up choice UI

---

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
