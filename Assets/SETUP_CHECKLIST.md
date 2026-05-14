# ✅ SETUP CHECKLIST - CRIMSON NEBULA

## 📋 PRE-SETUP VERIFICATION

- [ ] Unity project is open
- [ ] DemoScene contains your space flight demo
- [ ] Tinniuq planet object exists in DemoScene
- [ ] Player ship works with existing controls
- [ ] All new scripts are in Assets/Scripts folder

---

## 🌌 DEMOSCENE SETUP (5 Minutes)

### Step 1: Add Scene Manager
- [ ] Create empty GameObject in Hierarchy
- [ ] Rename to "SceneTransitionManager"
- [ ] Add component: SceneTransitionManager.cs
- [ ] Verify component shows in Inspector

### Step 2: Setup Planet Trigger
- [ ] Find "Tinniuq" planet in Hierarchy
- [ ] Add component: PlanetEntryTrigger.cs
- [ ] Set "Planet Scene Name" to: `PlanetSurface1`
- [ ] Set "Entry Distance" to: `50`
- [ ] Uncheck "Require Key Press" (for auto-landing)
- [ ] Verify SphereCollider was auto-created
- [ ] Verify "Is Trigger" is checked on SphereCollider

### Step 3: Tag Player Ship
- [ ] Select player ship object (PlayersShip)
- [ ] In Inspector, set Tag dropdown to "Player"
- [ ] If "Player" tag doesn't exist:
  - [ ] Create it: Edit → Project Settings → Tags and Layers
  - [ ] Click + to add new tag: "Player"

### Step 4: Test Gizmo Visibility
- [ ] Select Tinniuq in Hierarchy
- [ ] Look in Scene view (not Game view)
- [ ] Should see yellow wire sphere around planet
- [ ] Sphere radius should be ~50 units

✅ **DemoScene Complete!**

---

## 🏃 PLANETSURFACE1 CREATION (10 Minutes)

### Step 1: Create New Scene
- [ ] File → New Scene
- [ ] File → Save As...
- [ ] Name: `PlanetSurface1`
- [ ] Location: `Assets/Scenes/PlanetSurface1.unity`
- [ ] Verify file saved successfully

### Step 2: Add Scenes to Build
- [ ] File → Build Settings
- [ ] Click "Add Open Scenes" (for PlanetSurface1)
- [ ] Verify scene list shows:
  - [ ] DemoScene (index 0)
  - [ ] PlanetSurface1 (index 1)
### Step 3: Create Ground Player

#### Create Player Object:
- [ ] Right-click Hierarchy → Create Empty
- [ ] Rename to: `GroundPlayer`
- [ ] Set Position to: `(0, 1, 0)`
- [ ] Set Tag to: `Player`

#### Add CharacterController:
- [ ] With GroundPlayer selected: Add Component → CharacterController
- [ ] Set Height: `2`
- [ ] Set Radius: `0.5`
- [ ] Set Center: `(0, 1, 0)`

#### Add Scripts:
- [ ] Add Component → GroundPlayerController
- [ ] Add Component → GroundPlayerStats
- [ ] Verify both scripts appear in Inspector

#### Create Camera Pivot:
- [ ] Right-click GroundPlayer → Create Empty (as child)
- [ ] Rename to: `CameraTarget`
- [ ] Set Position: `(0, 1.6, 0)` (local position)

#### Add Placeholder Visual:
- [ ] Right-click GroundPlayer → 3D Object → Capsule
- [ ] Set Position: `(0, 1, 0)` (local)
- [ ] Optional: Change color for visibility

✅ **Ground Player Complete!**

### Step 4: Setup Camera

#### Create Camera Object:
- [ ] Right-click Hierarchy → Camera
- [ ] Rename to: `GroundCamera`
- [ ] Set Position: `(0, 3, -5)`
- [ ] Set Tag to: `MainCamera`

#### Add Camera Script:
- [ ] Add Component → GroundCameraController
- [ ] Drag "CameraTarget" to "Target" field
- [ ] Leave other settings at defaults

✅ **Camera Complete!**

### Step 5: Create Environment

#### Add Ground:
- [ ] Right-click Hierarchy → 3D Object → Plane
- [ ] Rename to: `Ground`
- [ ] Set Scale: `(10, 1, 10)`
- [ ] Optional: Add material/color

#### Add Lighting:
- [ ] Right-click Hierarchy → Light → Directional Light
- [ ] Set Rotation: `(50, -30, 0)`

✅ **Environment Complete!**

### Step 6: (Optional) Add Exit Zone
- [ ] Right-click Hierarchy → Create Empty
- [ ] Rename to: `ExitZone`
- [ ] Set Position: `(20, 0, 20)` (somewhere on map)
- [ ] Add Component → BoxCollider
  - [ ] Check "Is Trigger"
  - [ ] Set Size: `(5, 5, 5)`
- [ ] Add Component → PlanetExitZone
  - [ ] Check "Require Key Press"
  - [ ] Set Exit Key: `E`

✅ **PlanetSurface1 Scene Complete!**

---

## 🧪 TESTING (5 Minutes)

### Test 1: Basic Transition
- [ ] Open DemoScene
- [ ] Press Play
- [ ] Fly ship toward Tinniuq planet
- [ ] Get close (within 50 units)
- [ ] Should automatically load PlanetSurface1
- [ ] Should spawn as ground player

**If it doesn't work:**
- Check console for error messages
- Verify "Player" tag on ship
- Verify PlanetEntryTrigger component exists

### Test 2: Ground Controls
In PlanetSurface1 (after landing):

Movement:
- [ ] Press W - Player moves forward
- [ ] Press S - Player moves backward  
- [ ] Press A - Player moves left
- [ ] Press D - Player moves right

Advanced Movement:
- [ ] Hold Left Ctrl while moving - Sprint (faster)
- [ ] Press Space - Jump
- [ ] Press Space mid-air - Double jump works
- [ ] Press Left Shift - Dodge/dash

Camera:
- [ ] Move mouse - Camera rotates smoothly
- [ ] Mouse scroll wheel - Camera zooms in/out
- [ ] Camera follows player movement

**If controls don't work:**
- Check GroundPlayerController is enabled
- Verify CharacterController exists
- Check cursor is locked (should be hidden)

### Test 3: Exit Zone (if created)
- [ ] Walk to exit zone location
- [ ] See prompt (if UI added)
- [ ] Press E
- [ ] Should return to DemoScene space hub

---

## 🎯 FINAL VERIFICATION

### All Systems Check:
- [ ] Can fly in space (DemoScene)
- [ ] Can land on planet (touch Tinniuq)
- [ ] Loads planet surface (PlanetSurface1)
- [ ] Ground movement works (WASD)
- [ ] Jump works (Space)
- [ ] Sprint works (Left Ctrl)
- [ ] Dodge works (Left Shift)
- [ ] Camera follows player
- [ ] Can return to space (optional exit zone)

### Performance Check:
- [ ] Smooth framerate in space
- [ ] Smooth framerate on ground
- [ ] No console errors
- [ ] Scene transitions are smooth

---

## 🚀 READY TO BUILD!

✅ **All checkboxes complete?**

**You now have:**
- ✨ Two-layer game system working
- 🌌 Space hub for navigation
- 🏃 Ground combat framework
- 🔄 Data persistence between scenes
- 📦 Foundation for roguelike features

**Next Steps:**
1. Read IMPLEMENTATION_SUMMARY.md for overview
2. Check ARCHITECTURE.md for system design
3. Start building gameplay features!

**Need help?** Ask me to build:
- Weapon/shooting system
- Enemy AI
- Item/powerup system
- UI elements
- Boss fights
- Whatever you want!

🎉 **Congratulations - Crimson Nebula is now a real game!** 🌠
