[![Review Assignment Due Date](https://classroom.github.com/assets/deadline-readme-button-22041afd0340ce965d47ae6ef1cefeee28c7c493a6346c4f15d667ab976d596c.svg)](https://classroom.github.com/a/KXamrcql)

#  CRIMSON NEBULA
### A Two-Layer Third-Person Roguelike Space Shooter

Navigate space, land on hostile planets, fight for survival!

---

##  Game Overview

**Crimson Nebula** features a unique two-layer gameplay system:

###  Layer 1: Space Hub (DemoScene)
- Fly your ship through the Crimson Nebula sector
- Navigate between planets and engage enemy interceptors
- Space enemy spawner with Mixamo-animated ship models
- Background music playlist (round-robin)

###  Layer 2: Planet Surface (PlanetSurface1)
- Third-person ground combat (Megabonk / Risk of Rain 2 inspired)
- Roguelike mechanics: items, leveling, difficulty scaling, permadeath
- Fight ground enemies and flyers, open loot chests, defeat the boss
- Extract via the exit zone after the boss dies

---

##  Key Features

- **Dual Gameplay Modes**: Space flight + third-person ground combat
- **Scene Persistence**: Items and stats carry over between layers, wipe on death
- **Roguelike Progression**: Level-up item choices, weighted chest loot, time-scaled enemy difficulty
- **Responsive Controls**: Virtual-joystick space flight + fluid third-person movement with dodge/sprint/bunny-hop
- **Modular Stat System**: Health, damage, speed, attack speed, range, regen, free-chest chance
- **Weapon System**: 6 distinct weapons (Blaster Pistol, Scatter Blaster, Missile Pod, Ion Blade, Boomerang Disc, Plasma Cannon / Orb)
- **Enemy Variety**: Ground melee (GroundEnemy1), orbiting ranged (GroundEnemy2), aerial (FlyerEnemy), space interceptors (SpaceInterceptor)
- **Two-Phase Boss Fight**: Orbit/Burst/Charge cycle in Phase 1; Ground Pound and Sniper Barrage attacks with visual telegraphs in Phase 2
- **Loot Chests**: Escalating price curve, Lucky Token free-chest mechanic
- **VHS Post-Process**: Full-screen scanline/chromatic-aberration/film-grain shader (URP 17)
- **Spatial Audio**: 3-D positional SFX + per-scene background music playlists via SoundManager singleton
- **Mixamo Models & Animations**: All player and enemy characters use Mixamo rigs

---

##  Controls

### Space Flight (DemoScene)
| Input | Action |
|-------|--------|
| Mouse Movement | Pitch / Yaw (virtual joystick) |
| W / S | Throttle Up / Down |
| A / D | Strafe Left / Right |
| Q / E | Roll Left / Right |
| Space | Move Up |
| Left Ctrl | Move Down |

### Ground Combat (PlanetSurface1)
| Input | Action |
|-------|--------|
| W / A / S / D | Move |
| Mouse | Look Around |
| Left Mouse Button | Shoot |
| Space | Jump / Bunny Hop |
| Left Ctrl | Sprint |
| Left Shift | Dodge / Dash |
| Mouse Scroll | Zoom Camera In / Out |
| E | Interact (chests, boss spawner, exit zone) |
| Tab | Open Item Inventory |
| Escape | Pause |

---

##  Weapons

| Weapon | Type | Notes |
|--------|------|-------|
| Blaster Pistol | Hitscan / projectile | Default sidearm |
| Scatter Blaster | Shotgun spread | Close-range burst |
| Missile Pod | Explosive projectile | AOE splash |
| Ion Blade | Melee | Fast swing, short range |
| Boomerang Disc | Returning projectile | Hits on out and return |
| Plasma Cannon / Orb | Charged projectile | High damage, slow fire rate |

---

##  Items & Roguelike Loop

Items drop from level-up choices and loot chests. All stats scale with time to keep late-game challenging.

| Item | Effect |
|------|--------|
| Iron Heart | +25 Max HP |
| Adrenaline Surge | +40 Max HP |
| Stim Pack | +35 HP (instant) |
| Combat Stims | +1.5 Move Speed |
| Serrated Edge | +5 Damage |
| Warhead Rounds | +10 Damage |
| Quick Draw | +20% Attack Speed |
| Overclock | +35% Attack Speed |
| Extended Barrel | +50% Weapon Range |
| Repair Nanites | +2 HP/s Regen |
| Lucky Token | 10% chance next chest is free |

### Chest Pricing
Chests scale exponentially up to the 5th chest (~$800), then switch to a flat +$200/chest to stay affordable:

```
Price = BASE_PRICE × 2^(min(opened, 5)) + max(0, opened - 5) × 200 + elapsedMinutes × 2
```

---

##  Enemies

| Enemy | Scene | Behaviour |
|-------|-------|-----------|
| SpaceInterceptor | Space | Patrols → chases → orbits → fires; avoids planet entry zone |
| GroundEnemy1 | Ground | Melee charger |
| GroundEnemy2 | Ground | Orbiting ranged (yellow projectiles, 20 dmg) |
| FlyerEnemy | Ground | 3-D aerial orbit, fires purple projectiles (20 dmg) |
| BossEnemy | Ground | Two-phase boss (see below) |

### Boss — Phase 1
- **Orbit**: Circles the player firing spread volleys (24 base dmg/shot)
- **Circle Burst**: Transition state — fires a ring of projectiles outward
- **Charge**: Sprints at the player for melee contact damage (50 base dmg)

### Boss — Phase 2 (triggered at 50% HP)
- **Ground Pound**: Boss dashes to a target point; expanding red-orange warning ring telegraphs the impact zone before slam
- **Sniper Barrage**: Boss locks on and fires rapid precision shots; gold emission flash charges up then holds for the barrage duration

All boss damage scales with elapsed time.

---

##  Audio

- **SoundManager**: Persistent singleton (survives scene loads), auto-created before any scene via `RuntimeInitializeOnLoadMethod`
- **SoundEventBank**: ScriptableObject assigning clips to events; includes `musicSpace` and `musicGround` playlist groups
- **Round-robin playlists**: Each scene's music cycles through its clip group sequentially
- **Spatial SFX**: Enemy attacks, pickups, chest open/deny, flyer hum/alert, etc.

---

##  Post-Processing

- **VHSEffect.shader**: URP 17 full-screen blit shader
  - Chromatic aberration, CRT scanlines, film grain, barrel warp
  - No scan-line tracking artifact (removed)
  - Tunable via `VHSRendererFeature` inspector properties

---

##  Project Structure

```
Assets/
├── Scenes/
│   ├── DemoScene.unity              # Space hub
│   └── PlanetSurface1.unity         # Planet surface combat
├── Scripts/
│   ├── Player/
│   │   ├── PlayerController1.cs         # Space flight controller
│   │   ├── PlayerStats.cs               # Space player stats
│   │   ├── GroundPlayerController.cs    # Third-person movement
│   │   ├── GroundPlayerStats.cs         # Ground stats (HP, dmg, regen, items)
│   │   ├── GroundCameraController.cs    # Third-person camera
│   │   ├── PlayerAnimator.cs            # Mixamo animation controller
│   │   └── WeaponManager.cs             # Weapon switching + firing
│   ├── Weapons/
│   │   ├── WeaponBase.cs
│   │   ├── BlasterPistol.cs
│   │   ├── ScatterBlaster.cs
│   │   ├── MissilePod.cs
│   │   ├── IonBlade.cs
│   │   ├── BoomerangDisc.cs
│   │   ├── PlasmaCannon.cs
│   │   └── PlasmaOrb.cs
│   ├── Enemies/
│   │   ├── EnemyBase.cs
│   │   ├── EnemyProjectile.cs
│   │   ├── EnemyAnimator.cs
│   │   ├── GroundEnemy1.cs
│   │   ├── GroundEnemy2.cs
│   │   ├── FlyerEnemy.cs
│   │   ├── BossEnemy.cs
│   │   ├── SpaceInterceptor.cs
│   │   ├── EnemySpawner.cs
│   │   └── SpaceEnemySpawner.cs
│   ├── Systems/
│   │   ├── SceneTransitionManager.cs
│   │   ├── WorldSpawner.cs
│   │   ├── PlanetSurfaceSetup.cs
│   │   ├── GameTimer.cs
│   │   ├── ItemData.cs
│   │   ├── ItemDatabase.cs
│   │   ├── SoundManager.cs
│   │   ├── SoundEventBank.cs
│   │   ├── damangePopup.cs
│   │   └── UINotification.cs
│   ├── Interactables/
│   │   ├── ChestInteractable.cs
│   │   ├── BossSpawnerInteractable.cs
│   │   ├── PlanetEntryTrigger.cs
│   │   └── PlanetExitZone.cs
│   └── UI/
│       ├── GroundTestHUD.cs
│       ├── GroundGameOverHUD.cs
│       ├── GroundPauseHUD.cs
│       ├── VictoryScreenHUD.cs
│       ├── LevelUpChoiceUI.cs
│       ├── ItemInventoryUI.cs
│       ├── SpacePauseHUD.cs
│       ├── SpaceMainMenuHUD.cs
│       ├── WaypointHUD.cs
│       └── CommanderDialogueHUD.cs
├── Shaders/
│   └── VHSEffect.shader             # URP 17 full-screen VHS post-process
└── Prefabs/
    ├── PlayersShip.prefab
    └── [Enemy / chest / projectile prefabs]
```

---

##  Tech Stack

- **Engine**: Unity 6 (URP 17.3)
- **Language**: C#
- **Rendering**: Universal Render Pipeline — custom `ScriptableRendererFeature` for VHS post-process
- **Models / Animation**: Mixamo (all characters and enemies)
- **Architecture**:
  - DontDestroyOnLoad singletons (SoundManager, SceneTransitionManager)
  - ScriptableObject data (SoundEventBank, ItemData)
  - Component-based enemy AI with shared EnemyBase
  - Static events for boss state broadcasting (OnBossDied, OnBossPhase2Started)

---

##  Development Status

### Complete
- [x] Space flight 6DOF controller
- [x] Third-person ground controller (sprint, dodge, bunny-hop, air strafe)
- [x] Camera systems (space + ground)
- [x] Scene transition + data persistence
- [x] Planet entry / exit triggers
- [x] Player stats — health, damage, speed, attack speed, range, regen, free-chest chance
- [x] Full weapon system (6 weapons)
- [x] Ground enemy AI — melee charger, orbiting ranged, aerial flyer
- [x] Space enemy AI — interceptor with patrol/chase/orbit/shoot
- [x] Two-phase boss fight with visual telegraphs
- [x] Item / loot system — 11 items, level-up choices, weighted chest drops
- [x] Loot chests with escalating price curve and Lucky Token mechanic
- [x] Time-scaled enemy and boss difficulty
- [x] Wave spawning (EnemySpawner + SpaceEnemySpawner)
- [x] VHS post-process shader (URP 17)
- [x] Spatial audio + per-scene background music playlists
- [x] Mixamo models and animations for all characters
- [x] Full UI suite (HUD, pause, game over, victory, level-up, inventory)

### Remaining / Stretch Goals
- [ ] Multiple planets with distinct biomes and bosses
- [ ] Ship meta-progression upgrades (space layer)
- [ ] Additional weapon types
- [ ] Original soundtrack
- [ ] Controller support

---

##  Quick Start

1. Open **DemoScene** in Unity
2. Press **Play**
3. Fly toward the planet and enter the landing trigger to transition to the surface
4. On the surface: fight enemies, open chests, trigger the boss, extract via the exit zone
5. Dying returns you to the space hub with wiped ground stats

---

##  Unique Selling Points

1. **Two-Layer System**: Space flight hub connects multiple roguelike planet runs
2. **Space + Ground**: Combines arcade space flight with third-person shooter mechanics
3. **Meaningful Progression**: Items and stats persist across planets, lost on death
4. **Responsive Feel**: Megabonk-inspired movement — dodge, sprint, Source-style air acceleration and bunny-hopping
5. **Escalating Threat**: All enemies and bosses scale damage with elapsed time; boss enters Phase 2 at 50% HP with telegraphed new attacks

---

##  Contributing

Solo class project by **Noah Benoit** for CMPS 499.

---

##  License

Educational project

---

> *"This game will attempt to merge Third Person Arcade Space Shooters with the Roguelike genre — similar to Megabonk and Risk of Rain 2."*
> — Project Proposal

**Built with love and lots of coffee**
