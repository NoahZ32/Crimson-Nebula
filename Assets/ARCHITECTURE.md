# CRIMSON NEBULA - GAME ARCHITECTURE

## 🎮 Two-Layer Game Design

```
┌─────────────────────────────────────────────────────────┐
│                    SPACE HUB LAYER                       │
│                     (DemoScene)                          │
│                                                          │
│  ┌──────────┐         ┌──────────┐        ┌──────────┐ │
│  │ Planet 1 │         │ Planet 2 │        │ Planet N │ │
│  │ Tinniuq  │◄────────┤  (Future)│        │ (Future) │ │
│  └────┬─────┘         └──────────┘        └──────────┘ │
│       │ Touch = Load Scene                              │
│       ▼                                                  │
└───────┼──────────────────────────────────────────────────┘
        │
        │ Scene Transition (Persist Stats)
        ▼
┌─────────────────────────────────────────────────────────┐
│                  PLANET SURFACE LAYER                    │
│                   (PlanetSurface1)                       │
│                                                          │
│  🏃 Ground Combat       🎯 Roguelike Loop                │
│  💀 Enemies             📦 Loot & Items                  │
│  🔫 Shooting            ⚔️  Boss Fight                   │
│  💎 Powerups            🚪 Exit Zone                     │
│                                                          │
│       Exit Zone → Return to Space Hub                    │
│       Death → Return to Space Hub (Stats Cleared)        │
└──────────────────────────────────────────────────────────┘
```

---

## 📁 File Structure

### Core Systems
- `SceneTransitionManager.cs` - Singleton, persists across scenes
- `PlayerStatsData` - Serializable data container

### Space Hub Scripts (DemoScene)
- `PlanetEntryTrigger.cs` - Attach to planet objects
- `PlayerController1.cs` - Space flight controller (existing)
- `PlayerStats.cs` - Space player stats (existing)
- `CinematicFollowCamera.cs` - Space camera (existing)

### Planet Surface Scripts (PlanetSurface1)
- `GroundPlayerController.cs` - Third-person movement (Megabonk-style)
- `GroundPlayerStats.cs` - Ground combat stats & roguelike progression
- `GroundCameraController.cs` - Third-person camera
- `PlanetExitZone.cs` - Return to ship zones

### Future Systems (To Build)
- Weapon system (shooting mechanics)
- Enemy AI (ground-based)
- Item/powerup system
- Boss encounters
- Procedural generation
- UI systems

---

## 🔄 Data Flow

### Space → Planet Transition
```
1. Player ship touches planet trigger (PlanetEntryTrigger)
2. PlanetEntryTrigger calls SceneTransitionManager.LoadScene()
3. SceneTransitionManager saves PlayerStats to PlayerStatsData
4. Scene loads asynchronously
5. GroundPlayerStats.Awake() checks for saved data
6. If data exists → load stats into ground player
7. Player spawns on planet with carried-over stats
```

### Planet → Space Return
```
Option A: Victory Exit
1. Player enters PlanetExitZone
2. PlanetExitZone awards victory bonuses
3. Returns to hub (keeps stats)

Option B: Death
1. GroundPlayerStats.Die() called
2. Returns to hub (clears stats)
```

---

## 🎯 Roguelike Design Philosophy

### Space Hub = Meta Layer
- **Safe zone** - No combat
- **Ship upgrades** - Persistent improvements
- **Planet selection** - Choose difficulty/rewards
- **Narrative hub** - Story progression

### Planet Surface = Run Layer
- **High risk** - Permadeath
- **Run-specific items** - Lost on death
- **Progressive difficulty** - Scales over time
- **Boss encounters** - Clear objective
- **Temporary buffs** - Powerful but fleeting

### The Loop
```
1. Start in Space Hub
2. Choose planet → Land
3. Fight → Collect items → Get stronger
4. Defeat boss OR die
5. Return to Space Hub
6. Upgrade ship with earnings
7. Repeat with new run
```

---

## 🛠️ Components Breakdown

### SceneTransitionManager
**Purpose**: Central hub for all scene transitions
**Lifecycle**: Persists across all scenes (DontDestroyOnLoad)
**Key Methods**:
- `LoadScene(sceneName, playerStats)` - Load new scene with stat persistence
- `ReturnToHub(clearPlayerData)` - Return to DemoScene
- `GetSavedPlayerData()` - Retrieve saved stats
- `HasSavedPlayerData()` - Check if data exists

### PlanetEntryTrigger
**Purpose**: Detect ship entry and trigger planet landing
**Attach To**: Planet GameObjects (sphere collider)
**Configuration**:
- Entry Distance: Trigger radius (default 50)
- Require Key Press: Manual vs auto-landing
- Planet Scene Name: Which scene to load

### GroundPlayerController
**Purpose**: Third-person character movement
**Features**:
- WASD movement with acceleration
- Sprint (Left Ctrl)
- Double jump
- Dodge/dash (Left Shift)
- Mouse look with smooth rotation
- Air control during jumps

### GroundPlayerStats
**Purpose**: Health, damage, leveling system for ground gameplay
**Features**:
- Modular stats (health, speed, damage, attack speed)
- Level up system with exponential XP curve
- Damage handling with invulnerability frames
- Item bonus application
- Death handling → return to hub
- Loads saved stats from space if available

### GroundCameraController
**Purpose**: Smooth third-person camera
**Features**:
- Follows player camera pivot
- Mouse scroll zoom
- Collision detection (doesn't clip through walls)
- Smooth position/rotation interpolation

### PlanetExitZone
**Purpose**: Extraction point to return to ship
**Attach To**: Exit zones (ship landing pad, extraction points)
**Configuration**:
- Require Key Press: Manual exit vs auto-exit
- Is Victory Exit: Awards bonus XP on exit
- Victory Exp Bonus: Amount of XP for victory

---

## 🔮 Future Expansion Ideas

### Multiple Planets
```
Tinniuq   → Forest Planet  (Easy,  Tutorial-style)
Crimson-7 → Lava Planet    (Hard,  Fire enemies)
Frost-9   → Ice Planet     (Medium, Slow hazards)
Void-X    → Space Station  (Boss,  Final challenge)
```

### Meta Progression
- Ship upgrades persist between runs
- Unlock new planets
- Unlock new starting loadouts
- Permanent stat increases

### Run Modifiers
- Difficulty mutators
- Challenge modes
- Daily runs with leaderboards

