# 🎯 VISUAL SETUP GUIDE - CRIMSON NEBULA

## Step-by-Step Visual Hierarchy

### 🌌 DEMOSCENE (Space Hub) Setup

```
DemoScene Hierarchy:
├── 🎮 SceneTransitionManager (NEW!)
│   └── Component: SceneTransitionManager.cs
│
├── 🌍 Tinniuq (Your existing planet)
│   ├── Component: PlanetEntryTrigger.cs (NEW!)
│   │   ├── Planet Scene Name: "PlanetSurface1"
│   │   ├── Entry Distance: 50
│   │   └── Require Key Press: false
│   └── SphereCollider (auto-added by script)
│       ├── Is Trigger: ✓
│       └── Radius: 50
│
├── 🚀 PlayersShip (Your existing ship)
│   ├── Tag: "Player" ⚠️ IMPORTANT
│   ├── Component: PlayerController (existing)
│   ├── Component: PlayerStats (existing)
│   └── Component: Rigidbody
│
└── 📷 Camera (Your existing space camera)
    └── Component: CinematicFollowCamera
```

### Inspector Settings for Tinniuq Planet:
```
┌─────────────────────────────────────┐
│ PlanetEntryTrigger (Script)         │
├─────────────────────────────────────┤
│ Scene Settings                      │
│  Planet Scene Name: PlanetSurface1  │
│  Entry Distance: 50                 │
│                                     │
│ UI Prompt                           │
│  Prompt UI: None (optional)         │
│  Landing Key: F                     │
│  Require Key Press: ☐ (unchecked)   │
│                                     │
│ Visual Feedback                     │
│  Highlight Color: Cyan              │
│  Planet Renderer: [Tinniuq Mesh]    │
└─────────────────────────────────────┘
```

---

## 🏃 PLANETSURFACE1 (Ground Combat) Setup

```
PlanetSurface1 Hierarchy:
├── 🏃 GroundPlayer (NEW!)
│   ├── Tag: "Player" ⚠️ IMPORTANT
│   ├── Transform:
│   │   └── Position: (0, 1, 0)
│   ├── Components:
│   │   ├── CharacterController
│   │   ├── GroundPlayerController.cs
│   │   └── GroundPlayerStats.cs
│   ├── 📍 CameraTarget (child)
│   │   └── Position: (0, 1.6, 0)
│   └── 🧊 Capsule (visual placeholder)
│       └── Position: (0, 1, 0)
│
├── 📷 GroundCamera (NEW!)
│   ├── Tag: "MainCamera"
│   ├── Position: (0, 3, -5)
│   └── Component: GroundCameraController.cs
│       └── Target: CameraTarget
│
├── 🌍 Ground (NEW!)
│   ├── 3D Object → Plane
│   ├── Scale: (10, 1, 10)
│   └── Material: [Your choice]
│
├── ☀️ Directional Light
│   └── Rotation: (50, -30, 0)
│
└── 🚪 ExitZone (Optional - for testing)
    ├── Transform: (20, 0, 20)
    ├── Component: BoxCollider
    │   ├── Is Trigger: ✓
    │   └── Size: (5, 5, 5)
    └── Component: PlanetExitZone.cs
        ├── Exit Key: E
        ├── Require Key Press: ✓
        └── Is Victory Exit: ☐
```

### Inspector Settings for GroundPlayer:

```
┌─────────────────────────────────────┐
│ CharacterController                 │
├─────────────────────────────────────┤
│ Height: 2                           │
│ Radius: 0.5                         │
│ Center: (0, 1, 0)                   │
└─────────────────────────────────────┘

┌─────────────────────────────────────┐
│ GroundPlayerController (Script)     │
├─────────────────────────────────────┤
│ Movement                            │
│  Walk Speed: 5                      │
│  Sprint Speed: 8                    │
│  Acceleration: 10                   │
│                                     │
│ Jumping                             │
│  Jump Height: 2                     │
│  Gravity: -20                       │
│  Max Jumps: 2 (double jump!)        │
│                                     │
│ Dodge/Dash                          │
│  Dodge Enabled: ✓                   │
│  Dodge Distance: 5                  │
│  Dodge Duration: 0.3                │
│  Dodge Cooldown: 1                  │
│                                     │
│ Mouse Look                          │
│  Camera Target: CameraTarget        │
│  Mouse Sensitivity: 2               │
│  Min Pitch: -40                     │
│  Max Pitch: 60                      │
└─────────────────────────────────────┘

┌─────────────────────────────────────┐
│ GroundPlayerStats (Script)          │
├─────────────────────────────────────┤
│ Player Progression                  │
│  Level: 1                           │
│  Experience: 0                      │
│  Exp To Next Level: 100             │
│                                     │
│ Core Stats                          │
│  Max Health: 100 (+20 per level)    │
│  Move Speed: 5 (+0.5 per level)     │
│  Damage: 10 (+2 per level)          │
│  Attack Speed: 1 (+0.1 per level)   │
│                                     │
│ Health                              │
│  Current Health: [auto-fills]       │
│                                     │
│ Invulnerability                     │
│  Invulnerability Duration: 1        │
└─────────────────────────────────────┘
```

### Inspector Settings for GroundCamera:

```
┌─────────────────────────────────────┐
│ GroundCameraController (Script)     │
├─────────────────────────────────────┤
│ Target                              │
│  Target: CameraTarget (from player) │
│  Target Offset: (0, 0.5, 0)         │
│                                     │
│ Camera Distance                     │
│  Normal Distance: 5                 │
│  Min Distance: 1                    │
│  Max Distance: 10                   │
│  Scroll Sensitivity: 2              │
│                                     │
│ Camera Smoothing                    │
│  Position Smoothing: 10             │
│  Rotation Smoothing: 8              │
│                                     │
│ Collision                           │
│  Collision Detection: ✓             │
│  Collision Radius: 0.3              │
│  Collision Layers: Default          │
└─────────────────────────────────────┘
```

---

## ⚙️ BUILD SETTINGS

### Required Scene Order:
```
File → Build Settings → Scenes In Build:

✓ Assets/Scenes/DemoScene.unity         [0]
✓ Assets/Scenes/PlanetSurface1.unity    [1]

(Order matters for scene indices!)
```

---

## 🏷️ TAG SETUP

### Required Tags:
```
Edit → Project Settings → Tags and Layers

Tags:
├── Player ⚠️ MUST EXIST
├── Enemy (for future use)
├── Obstacle (existing)
└── Projectile (for future use)
```

---

## 🎨 VISUAL CHECKLIST

### DemoScene:
- [ ] SceneTransitionManager GameObject exists
- [ ] Tinniuq has PlanetEntryTrigger component
- [ ] Player ship tagged as "Player"
- [ ] Yellow gizmo sphere visible around Tinniuq in Scene view

### PlanetSurface1:
- [ ] GroundPlayer at (0, 1, 0)
- [ ] CameraTarget child at (0, 1.6, 0)
- [ ] GroundCamera exists with script
- [ ] Ground plane or terrain exists
- [ ] Both scenes in Build Settings
---

## 🎬 TESTING WORKFLOW

### Test 1: Scene Transition
```
1. Open DemoScene
2. Press Play
3. Use mouse to steer ship toward Tinniuq planet
4. Get within 50 units
5. Should auto-load PlanetSurface1
```

**Expected Result**: Smooth transition to planet surface

**Common Issues**:
- Not loading? → Check PlanetEntryTrigger component exists
- Player falling? → Check ground collider exists
- Camera not following? → Check Target is assigned

### Test 2: Ground Movement
```
1. In PlanetSurface1
2. W/A/S/D to move
3. Mouse to look around
4. Space to jump
5. Space again mid-air for double jump
6. Left Ctrl while moving to sprint
7. Left Shift to dodge
8. Scroll wheel to zoom camera
```

**Expected Result**: Responsive, Megabonk-like controls

### Test 3: Data Persistence
```
1. In DemoScene, check player's PlayerStats level
2. Modify level to 5 in Inspector (for testing)
3. Fly to Tinniuq
4. Load PlanetSurface1
5. Check Console for: "Loaded stats from space: Level 5..."
```

**Expected Result**: Stats carry over from space to planet

---

## 📸 SCREENSHOT REFERENCE

### What Tinniuq Should Look Like:
```
Scene View:
┌──────────────────────────────┐
│     [Yellow Gizmo Sphere]    │ ← Entry trigger radius
│         ╱  │  ╲              │
│        ╱   │   ╲             │
│       │ Tinniuq │            │
│        ╲   │   ╱             │
│         ╲  │  ╱              │
│           [^]                │ ← Player ship approaching
└──────────────────────────────┘
```

### What PlanetSurface1 Should Look Like:
```
Scene View:
┌──────────────────────────────┐
│        ☀️ Light              │
│                              │
│     📷                       │ ← Camera behind player
│        ╲                     │
│         🏃 Player            │
│         ─────────            │ ← Ground plane
│    ═══════════════           │
└──────────────────────────────┘
```

---

## ✅ SUCCESS INDICATORS

You'll know it's working when:
1. ✅ Ship can fly freely in DemoScene
2. ✅ Yellow sphere gizmo visible around Tinniuq
3. ✅ Touching planet loads new scene
4. ✅ Ground controls feel responsive
5. ✅ Camera follows player smoothly
6. ✅ Double jump works
7. ✅ Dodge has satisfying dash feeling

**Ready to test? Let me know if you hit any issues!** 🚀
