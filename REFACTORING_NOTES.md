# Code Refactoring Summary

## Overview
The codebase has been refactored to improve modularity, reduce code duplication, and make it easier to add new minigames in the future. This document explains the changes and how to use the new components.

## New Modular Components

### 1. SpriteAnimator (`Components/SpriteAnimator.cs`)
**Purpose**: Provides reusable bounce, squash, and teeter animation for character sprites.

**What it replaces**: Duplicate animation logic in `Player.cs` and `NPC.cs`

**How to use**:
- Add the `SpriteAnimator` component to any GameObject with a sprite
- **IMPORTANT**: Set the target sprite either:
  - In the Inspector (Target Sprite field)
  - Via code using `SetTargetSprite(GameObject target)` in Awake/Start
- Set the `IsAnimating` property to `true` when the character is moving
- Adjust animation settings (bounce height, duration, squash amount, etc.) in the Inspector
- Enable Debug Mode in Inspector to verify animation is working

**Example**:
```csharp
SpriteAnimator animator = GetComponent<SpriteAnimator>();
animator.SetTargetSprite(characterSprite); // Set the sprite to animate
animator.IsAnimating = isMoving; // true when moving, false when idle
```

**Troubleshooting**:
- If animation isn't working, enable Debug Mode in the Inspector
- Check that the target sprite is properly assigned
- Verify IsAnimating is being set to true when moving

### 2. MiniGameBase (`Components/MiniGameBase.cs`)
**Purpose**: Base class for all minigames providing common functionality like camera switching, timer management, and player state control.

**What it replaces**: Repeated camera/player/timer logic in individual minigame scripts

**How to use**:
- Inherit from `MiniGameBase` instead of `MonoBehaviour` for new minigames
- Override the abstract methods:
  - `OnMinigameStart()`: Initialize minigame-specific logic
  - `OnMinigameEnd()`: Cleanup when minigame ends
  - `OnMinigameUpdate()`: Per-frame minigame logic
- Use `StartMinigame()` to begin (validates player position first)
- Timer and camera switching are handled automatically

**Example**:
```csharp
public class MyMinigame : MiniGameBase
{
    protected override void OnMinigameStart()
    {
        // Your minigame initialization
    }

    protected override void OnMinigameEnd()
    {
        // Your minigame cleanup
    }

    protected override void OnMinigameUpdate()
    {
        // Your per-frame logic
    }
}
```

### 3. GrabbableObject (`Components/GrabbableObject.cs`)
**Purpose**: Makes objects grabbable via mouse drag with physics-based interaction using ConfigurableJoint.

**What it replaces**: Complex grab logic embedded in `CatchChildrenMiniGame.cs`

**How to use**:
- Add `GrabbableObject` component to any object that should be draggable
- Configure grab bounds (min/max X, Y, Z offset) in Inspector
- Subscribe to events for game logic:
  - `OnGrabbed`: When object is picked up
  - `OnReleased`: When object is dropped
  - `OnDropped(Vector3 position)`: With drop position

**Example**:
```csharp
GrabbableObject grabbable = child.GetComponent<GrabbableObject>();
grabbable.OnGrabbed += () => { ShowBench(); };
grabbable.OnReleased += () => { HideBench(); };
```

### 4. WaypointPatrol (`Components/WaypointPatrol.cs`)
**Purpose**: Handles waypoint-based patrol navigation using NavMeshAgent.

**What it replaces**: Custom patrol logic in `Child.cs`

**How to use**:
- Add `WaypointPatrol` component to NPCs that need to patrol
- Assign waypoint array in Inspector or via code
- Call `StartPatrol(Transform[] waypoints)` to begin
- Call `ResetToClosestWaypoint()` after teleporting or disrupting navigation

**Example**:
```csharp
WaypointPatrol patrol = GetComponent<WaypointPatrol>();
patrol.StartPatrol(waypointArray);
// Later, after moving the character:
patrol.ResetToClosestWaypoint();
```

### 5. CharacterMovementController (`Components/CharacterMovementController.cs`)
**Purpose**: Unified movement controller supporting both NavMeshAgent and direct transform movement.

**What it replaces**: Scattered movement logic across Player, NPC, and Child scripts

**How to use**:
- Add component to any character that needs movement
- Choose movement type (NavMesh or Direct) in Inspector
- Use `SetDestination(Vector3)` or `SetTarget(Transform)` for movement
- Check `IsMoving` property for animation triggers

**Note**: Currently unused in the refactored code but available for future use.

## Refactored Scripts

### CatchChildrenMiniGame
**Changes**:
- Now inherits from `MiniGameBase`
- Uses `GrabbableObject` component for child drag logic
- Uses `WaypointPatrol` component for child patrol
- Reduced from 289 lines to ~200 lines
- Much cleaner separation of concerns

**Setup Requirements**:
- Add `GrabbableObject` component to Child1 and Child2
- Add `WaypointPatrol` component to Child1 and Child2
- Assign camera references to base class fields

### Player
**Changes**:
- Now uses `SpriteAnimator` component for animation
- Removed duplicate animation code (35+ lines)
- Cleaner, more focused on input and navigation

**Setup Requirements**:
- Add `SpriteAnimator` component to Player GameObject
- Character sprite reference still works with SpriteAnimator

### NPC
**Changes**:
- Now uses `SpriteAnimator` component for animation
- Removed duplicate animation code
- Simplified follow logic
- More maintainable

**Setup Requirements**:
- Add `SpriteAnimator` component to NPC GameObject

### Child
**Changes**:
- Now acts as lightweight wrapper for `WaypointPatrol`
- Reduced from 75 lines to 41 lines
- All patrol logic delegated to `WaypointPatrol` component

**Setup Requirements**:
- Add `WaypointPatrol` component to Child GameObject (already required by RequireComponent)

### Other Scripts
- **SitInteraction**: Added comprehensive comments
- **NPCFollow**: Added comprehensive comments
- **SeatManager**: Added comprehensive comments
- **SitIndicator**: Added comprehensive comments

## Benefits of Refactoring

1. **Code Reusability**: Components can be used across multiple minigames and characters
2. **Easier Maintenance**: Changes to animation or movement logic only need to be made in one place
3. **Better Testing**: Modular components can be tested independently
4. **Faster Development**: New minigames can leverage existing components
5. **Clearer Code**: Comprehensive comments make it easier for other programmers to understand
6. **Succinct Naming**: Variable and method names are descriptive and concise

## Adding New Minigames

To create a new minigame:

1. Create a new script inheriting from `MiniGameBase`
2. Implement the three abstract methods
3. Add any modular components you need (GrabbableObject, WaypointPatrol, etc.)
4. Configure references in the Inspector
5. Bind the `StartMinigame()` method to your dialogue system

Example structure:
```csharp
public class NewMinigame : MiniGameBase
{
    [SerializeField] private GameObject targetObject;

    protected override void OnMinigameStart()
    {
        targetObject.SetActive(true);
    }

    protected override void OnMinigameEnd()
    {
        targetObject.SetActive(false);
    }

    protected override void OnMinigameUpdate()
    {
        // Game logic here
    }
}
```

## Migration Notes

When upgrading existing code:

1. **For animation**: Replace custom bounce logic with `SpriteAnimator` component
2. **For minigames**: Inherit from `MiniGameBase` instead of implementing camera/timer logic
3. **For draggable objects**: Use `GrabbableObject` component instead of custom joint logic
4. **For patrol**: Use `WaypointPatrol` component instead of custom waypoint logic

## Future Expansion Ideas

The modular structure makes it easy to add:

- **New minigame types**: Just inherit from `MiniGameBase`
- **New character types**: Use `SpriteAnimator` and `CharacterMovementController`
- **New interactable objects**: Use `GrabbableObject` or create similar components
- **New navigation patterns**: Extend `WaypointPatrol` or create new patrol components

## Component Directory Structure

```
Assets/Scripts/
├── Components/              # NEW: Reusable modular components
│   ├── SpriteAnimator.cs
│   ├── MiniGameBase.cs
│   ├── GrabbableObject.cs
│   ├── WaypointPatrol.cs
│   └── CharacterMovementController.cs
├── Mini Games/             # Minigame-specific scripts
│   ├── CatchChildrenMiniGame.cs
│   ├── Child.cs
│   ├── Bench.cs
│   └── SitIndicator.cs
├── Player.cs
├── NPC.cs
├── NPCFollow.cs
├── SitInteraction.cs
├── SeatManager.cs
└── GameManager.cs
```

---

# Refactoring Round 2 — Shared Infrastructure

## New Components (`Assets/Scripts/Components/`)

### Singleton<T>
Generic singleton base. `Instance` + duplicate destruction + optional persistence.
- **Scene-scoped** (default): `LevelManager`, `StorylineManager`, `BoolTracker`, `CinemachineCameraManager`
- **Persistent** (`PersistAcrossScenes => true`): `GameManager`, `GameStateTracker`, `FadeOutLoading`
- Override `Awake`/`OnDestroy` and call `base` first when adding logic.
- `Instance` is cleared on destroy, so `X.Instance != null` is reliable across scene loads.

### MovementLock
`Lock()` snapshots and freezes Rigidbody, NavMeshAgent, NPCFollow, and Player.canMove;
`Unlock()` restores them (warps the agent back to the character). Idempotent — safe to
call `Lock()` twice. Use `MovementLock.GetOrAdd(go)` to get-or-add the component.
Replaces the per-seat snapshot arrays that used to live in `SitInteraction`.

### CoroutineUtils
Static coroutine helpers: `WaitForAnimator`, `SpawnVFX` (instantiate + play + timed destroy),
`PlayAndDestroyVFX`, `FadeCanvasGroup`. Call via `StartCoroutine(CoroutineUtils.X(...))`.

### PlayerProximityTrigger
Abstract base for "player entered/left trigger" logic — handles 3D + 2D trigger callbacks,
player tag detection, and Player caching. Override `OnPlayerEnterRange`/`OnPlayerExitRange`.
`DialogueNPCTrigger` now inherits from it.

## New Helpers

### LevelCleanup (root Scripts)
Static shutdown routines: `StopAllMinigames` (calls `EndMinigame()` directly, no SendMessage),
`StopAllFollowers`, `StopAllPatrols`, `StandUpAll`, `DisableBenches`, `DisableAllStorylines`.
`LevelManager.ConcludeLevelCoroutine` now delegates to these instead of owning the Find-loops.

## Unified Systems

### NPCFollow — the single follow component
NavMesh-only follow: moves toward the target beyond `followDistance`, stops inside
`stopDistance`, holds state between (hysteresis). Requires a `NavMeshAgent`
(auto-added via `RequireComponent`). Auto-drives `SpriteAnimator` walk state.
Key setters: `SetMoveSpeed`, `SetFollowRange` (no `stoppingDistance` side effect),
`SetStopDistance` (writes `agent.stoppingDistance` — avoid when agent config is
managed elsewhere).

- `NPC` is a facade over `NPCFollow` — only configures it when the NPC adds the
  component itself; pre-existing scene `NPCFollow`s keep their inspector settings.
- `NPCStorylineController` `FollowingPlayer` state delegates movement to `NPCFollow`
  (get-or-added at runtime, configured from the controller's own settings).

### SpriteAnimator walk state
`SetMoving(bool)` drives bounce animation AND `SpriteTo3D` walk/idle material swaps
(auto-resolves SpriteTo3D from the target sprite). `SetMovingFromAgent(agent)` derives
state from agent velocity. `Player`, `NPC`, and `UncleWalkingMiniGame` all use these —
do not set `IsAnimating`/`SetWalkMaterials` manually for movement.

### GameStateTracker flags (BoolTracker removed)
`GameStateTracker` now owns all game state tracking including:
- Level flags (cleared per level): `SetLevelFlag`/`GetLevelFlag`/`ClearLevelFlags`
- Persistent flags (story decisions): `SetPersistentFlag`/`GetPersistentFlag`
- Variables: `SetInt`/`GetInt`, `SetFloat`/`GetFloat`, `SetString`/`GetString`
- Dialogue history: `RecordDialoguePlayed`, `HasPlayedDialogue`, `GetTimesTalkedTo`
- Relationships: `SetRelationship`, `GetRelationship`, `ModifyRelationship`
- Backward compatibility: `BusStation_*` properties kept for existing code

BoolTracker has been removed. All usages migrated to GameStateTracker directly.

### SitInteraction
Hop-on/hop-off coroutines unified into `HopArcRoutine`. ~180 lines of physics
save/restore replaced by `MovementLock`.

### LevelDirectors bug fix
`HideCutsceneObjects`/`ShowCutsceneObjects` now use `cutsceneProps` (previously duplicated
`objectsToHideCameraClip` — `cutsceneProps` was serialized but never used).
Shared `SetObjectsActive` helper added.

## Gotchas
- `NPCFollow.SetStopDistance` writes `agent.stoppingDistance`; use `SetFollowRange` when
  the agent's stopping distance is managed elsewhere.
- `MiniGameBase` manages the player via `SetActive(false)` — `MovementLock` is for
  characters that stay active (seats, cutscenes).
- Level flags are cleared in `LevelManager.Start` — safe to read during gameplay,
  not reliable inside other `Start` methods.
- New `.cs` files require Unity to regenerate `.csproj` (happens on editor focus).

---

## Unified NPC System (`Assets/Scripts/NPC Systems/`)

The old scripts (`NPC`, `NPCFollow`, `NPCStorylineController`, `ReactiveNPCController`)
and the NEW folder now form ONE system: **`NPC` inherits `NonPC`**, so every NPC —
legacy or ambient — shares the same components and capabilities.

### Simple mode (recommended for commuter NPCs)
Add to an NPC prefab:
1. `NonPC` (or legacy `NPC`) + `SpriteAnimator` + `NavMeshAgent`
2. `SimpleNPCBrain` — auto-adds `AIController` if movement isn't wired
3. Assign a `NPCZone` (on the brain or the NPC's `HomeZone` field)
4. Optionally: `NonPCSensor`, `NonPCSpeechBubble`, `QueueZone`s, `NPCPointOfInterest`s

The brain re-decides every ~2s using weighted scores driven by the NPC's
**Personality** (Irritation / Kaypoh / Vocal sliders on `NonPC.Personality`):
wander, join queues, investigate noises/POIs/crowds, socialize, or avoid when annoyed.
It yields automatically if a `BehaviorTree` is present, and disables `NonPCWander`
to avoid destination fights.

### NPCZone — walkable areas (in-editor drawing)
`NPCZone` replaces `Area` (`Area` is now a subclass alias — old references still work).
- Circle mode: just set `Radius`.
- Polygon mode: select the zone → **Edit Polygon** in inspector → in Scene view:
  **Shift+Click** add point, **drag** move, **Delete** remove, **right-click** finish.
- `Contains(pos)`, `GetRandomPoint()`, `GetRandomPointNear(center, radius, stayInZone)`.

### QueueZone — lines and formations
Place at the front of a queue; `Direction` points toward the back. NPCs join via the
brain (weighted by Kaypoh/Irritation and `Attractiveness`). Members get small random
slot offsets plus occasional "bad" slots (misbehavior). Front member is served after
`FrontWaitTime` and `OnMemberServed` fires. Group/formation cohesion is still handled
by `Group` + `Formation` ScriptableObjects + BehaviorTree tasks.

### Perception
`NonPCSensor` (vision FOV + raycast, hearing via `NoiseSystem`) is driven by
`NonPCManager`. **WorldGrid is now optional** — without it the manager falls back to
a simple distance scan, fine for small/medium crowds. `SimpleNPCBrain` also does its
own cheap proximity scan each decision tick, so basic awareness works even without
a sensor or manager.

### Personality effects (SimpleNPCBrain)
- **Irritation**: builds `annoyance` in crowds; high annoyance/hostiles → Avoid state,
  more misbehavior, more complaining.
- **Kaypoh**: boosts Investigate (noise/POI/crowd/herd effect), Queue joining, Socialize.
- **Vocal**: gates speech frequency via `ChatterLines` + `NonPCSpeechBubble`.

### Gotchas
- Old `NPC`/`NPCFollow`/`NPCStorylineController`/`ReactiveNPCController`/`DialogueNPCTrigger`
  APIs are unchanged — scene and prefab references are preserved.
- Don't put `SimpleNPCBrain` and `NonPCWander`/`BehaviorTree` on the same NPC expecting
  both to drive it — the brain disables `NonPCWander` and idles when a `BehaviorTree` exists.
- `NPCZone.Polygon` points are LOCAL space (XZ plane) — keep zone objects unrotated/level.
