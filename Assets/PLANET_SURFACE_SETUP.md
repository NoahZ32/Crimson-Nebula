# CRIMSON NEBULA - PLANET SURFACE SETUP GUIDE

## 🚀 What's Been Created

You now have a complete two-layer game system:
- **Space Hub (DemoScene)**: Your existing space flight navigation system
- **Planet Surface (PlanetSurface1)**: New third-person ground shooter gameplay

---

## 📦 New Scripts Created

### Core Systems
1. **SceneTransitionManager.cs** - Handles scene loading and player data persistence
2. **PlanetEntryTrigger.cs** - Detects when player touches planet and loads surface scene
3. **GroundPlayerController.cs** - Third-person Megabonk-style movement controller
4. **GroundPlayerStats.cs** - Health, leveling, and roguelike stat system for ground gameplay
5. **GroundCameraController.cs** - Smooth third-person camera with collision detection

---

## 🔧 SETUP INSTRUCTIONS

### Step 1: Setup DemoScene (Space Hub)

1. **Add Scene Transition Manager**:
   - Create empty GameObject in DemoScene
   - Name it "SceneTransitionManager"
   - Add `SceneTransitionManager` component
   - This persists across scenes automatically

2. **Setup Tinniuq Planet Trigger**:
   - Find your "Tinniuq" planet GameObject in DemoScene
   - Add component: `PlanetEntryTrigger`
   - Configure settings:
     - Planet Scene Name: "PlanetSurface1"
     - Entry Distance: 50 (adjust based on planet size)
     - Require Key Press: FALSE (auto-lands) or TRUE (press F to land)
   - The script automatically creates a SphereCollider trigger

3. **Tag Your Player**:
   - Select your player ship prefab (PlayersShip)
   - Set Tag to "Player" (create tag if it doesn't exist)

### Step 2: Create PlanetSurface1 Scene

1. **Create New Scene**:
   - File → New Scene
   - Save as "Assets/Scenes/PlanetSurface1.unity"

2. **Add to Build Settings**:
   - File → Build Settings
   - Add "DemoScene" (index 0)
   - Add "PlanetSurface1" (index 1)

3. **Setup Ground Player in PlanetSurface1**:
   
   **Create Player GameObject**:
   - Create empty GameObject, name it "GroundPlayer"
   - Position: (0, 1, 0)
   - Tag: "Player"
   
   **Add Components to GroundPlayer**:
   - CharacterController component
     - Height: 2
     - Radius: 0.5
     - Center: (0, 1, 0)
   - Add `GroundPlayerController` script
   - Add `GroundPlayerStats` script
   
   **Create Camera Pivot**:
   - Create empty child of GroundPlayer
   - Name it "CameraTarget"
   - Position: (0, 1.6, 0) - eye height
   
   **Add Placeholder Visual** (temporary):
   - Create Capsule as child of GroundPlayer
   - Scale: (1, 1, 1)
   - Position: (0, 1, 0)

4. **Setup Camera**:
   - Create new Camera GameObject, name it "GroundCamera"
   - Position: (0, 3, -5)
   - Add `GroundCameraController` script
   - Assign "CameraTarget" to the Target field
   - Tag as "MainCamera"

5. **Add Environment** (basic terrain):
   - Create 3D Object → Plane (or Terrain)
   - Scale: (10, 1, 10) for larger area
   - Add Material/color for visibility

6. **Add Lighting**:
   - Create Directional Light
   - Rotation: (50, -30, 0) for daylight angle

### Step 3: Test the System

1. **Test in Play Mode**:
   - Start in DemoScene
   - Fly your ship toward Tinniuq planet
   - When you enter trigger radius (~50 units):
     - If auto-land enabled: Instant transition
     - If key press required: Press F to land
   - Should load into PlanetSurface1 with ground controls

2. **Ground Controls**:
   - **WASD**: Move
   - **Mouse**: Look around
   - **Left Ctrl**: Sprint
   - **Space**: Jump (double jump enabled)
   - **Left Shift**: Dodge/Dash
   - **Mouse Scroll**: Zoom camera in/out

3. **Return to Space**:
   - Currently: Death returns to hub
   - TODO: Add "Return to Ship" zone/button

---

## 🎮 CONTROLS REFERENCE

### Space (DemoScene)
- **Mouse Movement**: Pitch/Yaw (virtual joystick)
- **W/S**: Throttle up/down
- **A/D**: Strafe left/right
- **Q/E**: Roll
- **Space**: Move up
- **Ctrl**: Move down

### Ground (PlanetSurface1)
- **WASD**: Move
- **Mouse**: Camera control
- **Space**: Jump (double jump)
- **Left Ctrl**: Sprint
- **Left Shift**: Dodge
- **Scroll Wheel**: Zoom camera

---

## 🔄 DATA PERSISTENCE

The system automatically saves player stats when transitioning:
- Level
- Experience
- Current Health
- Max Health

When player dies on planet → returns to space hub with data cleared.

---

## 🚧 NEXT STEPS (What You Can Build)

### Immediate Additions:
1. **Weapon System** - Shooting mechanics for ground player
2. **Enemy Spawning** - Ground-based enemies in PlanetSurface1
3. **Item/Loot System** - Powerups that modify stats
4. **Exit Zone** - Way to return to ship without dying

### Roguelike Features:
1. **Procedural Generation** - Random terrain/rooms
2. **Difficulty Scaling** - Progressive enemy waves
3. **Boss Fight** - End-of-run boss encounter
4. **Meta Progression** - Unlocks that persist across runs
5. **Multiple Planets** - Different biomes/challenges

### Polish:
1. **UI System** - Health bar, ammo counter, minimap
2. **Particle Effects** - Jump/dodge trails, hit effects
3. **Sound Effects** - Footsteps, gunshots, ambient audio
4. **Visual Models** - Replace capsule with actual character model

---

## 🐛 TROUBLESHOOTING

### "SceneTransitionManager not found"
- Make sure SceneTransitionManager GameObject exists in DemoScene
- Check that component is attached

### Player falls through floor
- Ensure ground has collider
- Check CharacterController is enabled
- Verify player is above ground (Y > 0)

### Camera doesn't follow player
- Check "Target" is assigned in GroundCameraController
- Ensure CameraTarget exists as child of player
- Verify camera has GroundCameraController component

### Can't transition from space to planet
- Verify player ship has "Player" tag
- Check PlanetEntryTrigger is on planet GameObject
- Ensure SphereCollider trigger radius is large enough
- Check "PlanetSurface1" scene is in Build Settings

### Player stats not carrying over
- Ensure PlayerStats component exists on space ship
- Check SceneTransitionManager has "Persist Player Stats" enabled
- Verify GroundPlayerStats exists on ground player

---

## 💡 DESIGN NOTES

This two-layer system gives you unique gameplay opportunities:
- **Space = Safe Hub**: Exploration, ship upgrades, planet selection
- **Surface = High Risk**: Combat, looting, permadeath roguelike runs
- **Persistence**: Bring stats from space into surface runs
- **Meta Loop**: Return to space after runs to upgrade ship, unlock new planets

You've essentially built "FTL meets Risk of Rain"! 🚀

