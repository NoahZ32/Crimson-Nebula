# Session Summary — March 30, 2026
## Crimson Nebula — Weapon System Overhaul, Level-Up UI, Chest Loot & HUD Polish

---

## Part 1 — Weapon Architecture & New Weapons

### New: WeaponBase.cs
Abstract `MonoBehaviour` base class all weapons inherit from. Centralizes:
- Fire-rate cooldown loop (`Time.time >= _nextFireTime`)
- Pause/alive guard (`GroundPauseHUD.IsAnyMenuOpen`, `_stats.IsAlive`)
- `CalcDamage()` with crit chance and crit multiplier
- `Init(GroundPlayerStats)` for runtime `AddComponent<T>()` binding
- Abstract `TryFire()` and `GetUpgrades()` for per-weapon implementation
- Virtual `OnWeaponStart()` / `WeaponUpdate()` hooks

### New: LevelUpChoice.cs
Unified data class for all level-up options (weapon upgrades and new weapon unlocks):
```
weaponContext, displayName, description, bonusLabel, isNewWeapon, System.Action apply
```

### Rewritten: BlasterPistol.cs
- Now extends `WeaponBase` — duplicate cooldown/pause logic removed
- `bounces` field for Bouncing Bolts upgrade
- Reads `_stats.rangeMultiplierBonus` for chest item range bonus
- 5 upgrades: Hot Barrel, High Velocity, Hollow Points, Critical Optics, Bouncing Bolts

### New: PlasmaCannon.cs + PlasmaOrb.cs
- Slow teal AOE orbs (speed 9 u/s) — detonate on enemy/geometry/terrain contact
- Splash damage hits all enemies within `splashRadius`
- 1–4 orbs with angular spread (Twin Orb upgrade)
- 4 upgrades: Wider Blast, Overcharged, Rapid Plasma, Twin Orb

### New: IonBlade.cs
- Instant melee arc via `Physics.OverlapSphere` + angle filter (`slashAngle/2`)
- Spawns cyan flat cylinder flash (0.12s duration)
- 4 upgrades: Honed Edge, Extended Reach, Wide Sweep, Double Strike

### New: ScatterBlaster.cs
- Fires orange ballistic bolts in a horizontal spread cone
- 5 pellets, Lerp-distributed across spread angle
- 4 upgrades: Extra Pellet, Heavy Shot, Tight Pattern, Rapid Scatter
- ⚠️ **Partially fixed this session** — tooltip updated; aim direction (camera pitch) and circular spread fix is pending (see TODO)

### New: BoomerangDisc.cs
- Spinning discs travel to max range then return; hits enemies on both passes
- Per-disc state (`DiscState` class): `direction`, `origin`, `returning`, `hitOutbound`, `hitReturn`
- All disc slots fire simultaneously; next salvo blocked until all discs return
- **Return speed = `returnSpeed + playerSpeed`** (from `CharacterController.velocity`) so disc always catches up when sprinting
- `GetDiscDirection(int index)`: index 0 = player forward; index n = nth-nearest enemy; fallback = 45° angular spread
- 5 upgrades: Razor Edge, Long Throw, Hyperspin, Quick Return, **Dual Disc** (+1 discCount)

### New: MissilePod.cs
- Salvo of homing micro-missiles (red-tinted, 2.5× larger than blaster bolt)
- Spawn origins spread in a circle to make salvo visible as separate projectiles
- `projectileSpeed = 0.65f` — slower travel for visual clarity
- 4 upgrades: Extra Missile, Warhead, Lock-On Speed, Rapid Reload

### Updated: PlayerProjectile.cs
- Two static `Spawn` overloads: homing (`EnemyBase target`) and ballistic (`Vector3 direction`)
- Both accept `int bounces`, `float sizeMultiplier`, `float speedMultiplier`, `Color? color`
- Homing overload also accepts `float homingTurnRate`
- Shared private `Create()` helper builds the capsule visual

---

## Part 2 — Weapon Manager & 5-Slot System

### New: WeaponManager.cs
- 5 weapon slots; slot 0 = BlasterPistol always equipped
- `Init(stats, blaster)` called by `WorldSpawner` after player spawn
- `GetChoices(int count)`: pools all equipped weapon upgrades + new weapon unlock offers (if slots available); Fisher-Yates shuffle; returns first N
- Once all 5 slots filled, only weapon upgrades are offered (no new weapon cards)
- `GetSlotInfo()`: returns `WeaponSlotInfo[]` with `filled`, `abbreviation` (dupe-detected 1–2 char), `weaponName`, `color`
- Color mapping: BlasterPistol=blue, PlasmaCannon=teal, IonBlade=cyan, ScatterBlaster=orange, BoomerangDisc=yellow, MissilePod=red

---

## Part 3 — Level-Up UI & Chest Loot

### New: LevelUpChoiceUI.cs
- Subscribes to `GroundPlayerStats.OnLevelUp`
- Calls `WeaponManager.GetChoices(3)`; pauses game (`Time.timeScale=0`, `IsAnyMenuOpen=true`)
- Cards show: `weaponContext` (small label), `displayName`, `description`, `bonusLabel`
- New weapon cards use gold dark background and gold context label
- `SelectChoice()` calls `choice.apply?.Invoke()`, resumes game

### New: ItemData.cs + ItemDatabase.cs
- `ItemData`: `id`, `displayName`, `description`, `statName`, `bonus`, `weight`, computed `BonusLabel`
- 9 chest items: Iron Heart, Adrenaline Surge, Combat Stims, Serrated Edge, Warhead Rounds, Quick Draw, Overclock, Stim Pack, Extended Barrel
- `RollChestItem()` = weighted random for chests
- `GetRandomChoices(int)` = uniform Fisher-Yates (for future item level-up offerings)

### Updated: ChestInteractable.cs
- `FinishOpen()` now calls `_playerStats.AddItem(item)` and `UINotification.Show(...)`

### Updated: GroundPlayerStats.cs
- Added `List<ItemData> collectedItems` and `AddItem(ItemData)` method
- Added `rangeMultiplierBonus` stat field
- `ApplyItemBonus` extended to handle `"range"` stat name

---

## Part 4 — HUD & UI Polish

### New: UINotification.cs
- Self-bootstrapping singleton; `Show(title, subtitle)` static API
- Displays at top-center for 3s then fades over 0.8s via `GUI.color` alpha

### New: ItemInventoryUI.cs
- Hold Tab to show item inventory overlay (Tab down = visible, Tab up = hidden)
- `ComputeAbbreviations()` — first char of item name; 2-char if any dupe detected in current inventory
- Grid layout: 8 items/row, 76px tiles, abbreviation (large blue) + item name (small grey)
- Auto-closes if pause menu or game-over opens on top

### Updated: GroundTestHUD.cs
- Added 5-slot weapon HUD (bottom-center, above money counter)
- Each slot: colored top border, abbreviation in weapon color, small weapon name below
- Empty slots show slot number in dark grey

### Updated: WorldSpawner.cs
- `WeaponManager` added to player and initialized after spawn
- `LevelUpChoiceUI` and `ItemInventoryUI` auto-instantiated as scene GameObjects

---

## Part 5 — Difficulty & Spawner Tuning

### Updated: EnemySpawner.cs
| Stat | Before | After |
|------|--------|-------|
| `initialDelay` | 8s | **5s** |
| `baseSpawnInterval` | 15s | **10s** |
| `minSpawnInterval` | 5s | **3s** |

---

## Files Changed This Session
| File | Change |
|------|--------|
| `WeaponBase.cs` | **NEW** — abstract weapon base |
| `LevelUpChoice.cs` | **NEW** — unified level-up data class |
| `LevelUpChoiceUI.cs` | **NEW** — pause + 3-choice level-up screen |
| `WeaponManager.cs` | **NEW** — 5-slot weapon management |
| `BlasterPistol.cs` | **REWRITTEN** — now extends WeaponBase |
| `PlasmaCannon.cs` | **NEW** — AOE orb weapon |
| `PlasmaOrb.cs` | **NEW** — AOE projectile component |
| `IonBlade.cs` | **NEW** — melee arc weapon |
| `ScatterBlaster.cs` | **NEW** — shotgun spread weapon |
| `BoomerangDisc.cs` | **NEW** — returning multi-disc weapon |
| `MissilePod.cs` | **NEW** — homing missile salvo weapon |
| `PlayerProjectile.cs` | Updated — two Spawn overloads, optional color/homing |
| `ItemData.cs` | **NEW** — chest item data class |
| `ItemDatabase.cs` | **NEW** — 9 items, weighted/uniform roll methods |
| `UINotification.cs` | **NEW** — fading pickup notification |
| `ItemInventoryUI.cs` | **NEW** — Tab-hold item overlay |
| `ChestInteractable.cs` | Updated — AddItem + UINotification on open |
| `GroundPlayerStats.cs` | Updated — collectedItems, AddItem, rangeMultiplierBonus |
| `GroundTestHUD.cs` | Updated — 5-slot weapon HUD added |
| `WorldSpawner.cs` | Updated — WeaponManager, LevelUpChoiceUI, ItemInventoryUI init |
| `EnemySpawner.cs` | Updated — faster initial spawn timing |

---

## Todo List

### ✅ Completed This Session
- [x] Level-up choice UI (pause + 3 weapon upgrade/unlock picks)
- [x] Item drops from chests (weighted loot table)
- [x] 5-slot weapon system with per-weapon upgrades
- [x] New weapons: Plasma Cannon, Ion Blade, Scatter Blaster, Boomerang Disc, Missile Pod
- [x] Weapon slot HUD with color-coded abbreviation sprites
- [x] Tab-hold item inventory overlay
- [x] Fading UI notification on chest item pickup
- [x] Boomerang return speed compensates for player sprint
- [x] Dual Disc upgrade (second disc targets next nearest enemy)
- [x] Enemy spawn timing tightened for harder early game

### 🔲 Carry-Over / In-Progress
- [ ] **ScatterBlaster** — aim direction should use camera forward (pitch included), not flat forward; spread should be circular (random disc sampling) not horizontal-only
- [ ] **IonBlade** — attack flash should be translucent (low opacity) so it's less visually obstructive
- [ ] **DamagePopup** — numbers should always face the camera (billboard); reduce font size
- [ ] **Difficulty scaling** — review and tune enemy HP/damage ramp-up curve for harder mid/late game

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
- [ ] Player attack animations and hitbox
