# Level Director System V2

A data-driven scene execution system for Unity that manages NPC movement, seating, and cutscene sequencing.

**Table of Contents:**
- [Quick Start](#quick-start)
- [Architecture](#architecture)
- [Components](#components)
- [Common Tasks](#common-tasks)
- [Conditional Branching](#conditional-branching)
- [Migration from Legacy System](#migration-from-legacy-system)
- [Common Patterns](#common-patterns)
- [Debugging](#debugging)
- [Troubleshooting](#troubleshooting)
- [File Structure](#file-structure)

---

## Quick Start

### 1. Create Configuration
```
Right-click in Project > Create > Game > Level Director Config
Place in Resources folder or assign to components
```

### 2. Create Scene Data
```
Right-click in Project > Create > Game > Level Director > Scene Data
Configure seat assignments, movements, events, and branches
```

### 3. Setup SceneSequencer
```
1. Add SceneSequencer component to a GameObject
2. Assign SceneDataSO assets to the scene data list
3. Add NPCMovementController and SeatManagerBridge components
4. Assign LevelDirectorConfig (optional - will load from Resources)
```

### 4. Execute Scenes
```csharp
// By index
sceneSequencer.ExecuteScene(0);

// By name
sceneSequencer.ExecuteSceneByName("BusArrival");

// Execute active scene
sceneSequencer.ExecuteActiveScene();

// Execute next/previous
sceneSequencer.ExecuteNextScene();
sceneSequencer.ExecutePreviousScene();
```

### Developer Tools

**Migration Helper Window** (`Tools > Level Director > Migration Helper`):
- Project analysis (finds legacy components)
- Step-by-step migration guidance
- Quick asset creation buttons
- Links to documentation

**Custom Editors**:
- **SceneDataSO Editor**: Organized inspector with validation, quick actions, and duplicate functionality
- **SceneSequencer Editor**: Runtime debugging, component auto-setup, and execution controls

**Example Configurations**: See `SceneDataExamples.cs` for 8 detailed example configurations

---

## Architecture

```
SceneSequencer (Main Execution Engine)
├── NPCMovementController (Movement Logic)
├── SeatManagerBridge (Seating Logic)
├── LevelDirectorConfig (Global Configuration)
└── SceneDataSO[] (Scene Data)
    ├── SeatAssignmentData[]
    ├── MovementAssignmentData[]
    ├── SceneEventData[]
    ├── SceneBranch[] (Conditional Branching)
    └── SeatCheckData[]
```

---

## Components

### SceneSequencer
The main execution engine that coordinates all scene operations.

**Key Features:**
- Execute scenes by index, name, or direct reference
- Sequential and parallel event execution
- Conditional branching based on game state
- Auto-execution of next scenes
- Scene validation and debugging tools

**Inspector Context Menu Actions:**
- `Test Active Scene` - Run the active scene in Play Mode
- `Validate Scene Data` - Check for null references and configuration errors
- `Log Scene List` - Print all configured scenes with indices

### NPCMovementController
Handles NPC movement using NavMesh or direct interpolation.

**Movement Options:**
- NavMesh pathfinding (preferred)
- Direct linear interpolation (simple cutscenes)
- Snap-to-position (instant placement)
- Configurable arrival distance
- Y-axis preservation

### SeatManagerBridge
Manages NPC seating and physics component handling.

**Seating Workflow:**
1. Pathfind to seat position
2. Disable NavMeshAgent, Rigidbody, CharacterController
3. Apply seated rotation and scale
4. On exit: re-enable components and unparent

### LevelDirectorConfig
Centralized configuration ScriptableObject.

**Settings:**
- Character scale and rotation
- Movement speeds and timeouts
- NavMesh registration timeout
- Event completion delays
- Debug logging verbosity

### SceneDataSO
Data container for scene configuration (ScriptableObject).

**Inspector Context Menu Actions:**
- `Validate` - Check scene data for errors
- `Log Summary` - Print scene configuration summary

---

## Common Tasks

### Creating a New Scene

1. **Create SceneDataSO:**
   - Right-click in Project > Create > Game > Level Director > Scene Data
   - Name it (e.g., `BusArrivalScene`)

2. **Configure in Inspector:**
   - Set `sceneName`
   - Add seat assignments (if NPCs need to sit)
   - Add movement assignments (if NPCs need to move)
   - Add scene events (for custom logic)
   - Configure branches (for conditional flow)

3. **Add to SceneSequencer:**
   - Select SceneSequencer GameObject
   - Add SceneDataSO to `sceneDataList`
   - Set `activeSceneIndex` if needed

### Adding a Seat Assignment

In SceneDataSO inspector:
1. Expand "Seat Assignments"
2. Click "Add Seat Assignment"
3. Configure:
   - `npcCharacter`: The NPC GameObject
   - `seatObject`: The seat GameObject
   - `seatOffset`: Y offset is most important (usually 0.1)
   - `activateOnSceneStart`: Enable to spawn NPC
   - `exitAfterInteraction`: Enable to make NPC stand up after

### Adding a Movement Assignment

In SceneDataSO inspector:
1. Expand "Movement Assignments"
2. Click "Add Movement Assignment"
3. Configure:
   - `npcCharacter`: The NPC GameObject
   - `targetTransform`: Destination Transform
   - `targetRotation`: Optional rotation (0,0,0 = keep current)
   - `useNavMesh`: Enable for pathfinding
   - `waitForPreviousMovement`: Enable for sequential execution
   - `arrivalDistance`: Precision threshold (default 0.25)
   - `snapToPosition`: Enable for instant placement

### Adding a Scene Event

In SceneDataSO inspector:
1. Expand "Scene Events"
2. Click "Add Scene Event"
3. Configure:
   - `onExecute`: Drag in methods to invoke (like starting dialogue)
   - `waitForPrevious`: true = sequential, false = parallel
   - `completionWait`: Delay after event completes

### Setting Up Auto-Execution

In SceneDataSO inspector:
1. Expand "Auto-Execute Settings"
2. Enable `autoExecuteNext`
3. Set `autoExecuteDelay` (optional delay before next scene)

### Testing a Scene

**In Play Mode:**
1. Select SceneSequencer GameObject
2. In inspector, expand "Runtime Info"
3. Click "Execute Active Scene" or use execution controls

**From Inspector Context Menu:**
1. Right-click on SceneSequencer component
2. Select "Test Active Scene"

### Validating Configuration

**SceneDataSO:**
1. Select SceneDataSO asset in Project window
2. In inspector, click "Validate"
3. Check Console for warnings/errors

**SceneSequencer:**
1. Select SceneSequencer GameObject
2. In inspector, click "Validate Scene Data"
3. Check Console for validation results

---

## Conditional Branching

Use the `SceneBranch` system to create conditional scene flow based on game state.

### Setting Up Branching

In SceneDataSO inspector:
1. Expand "Branching"
2. Click "+" to add a branch
3. Configure branch:
   - `branchName`: Description (e.g., "Elderly On Left")
   - `conditions`: Add conditions
     - `flagName`: BoolTracker flag (e.g., "BusStation_elderlySatOnLeftSeats")
     - `expectedValue`: true or false
     - `op`: Equals or NotEquals
   - `targetScene`: The SceneDataSO to execute
   - `requireAllConditions`: true = all must match, false = any can match

4. Add multiple branches for different scenarios
5. The system automatically evaluates and executes the first matching branch

### Example

```csharp
// In SceneDataSO inspector:
// Branch 1: "Elderly On Left"
//   Conditions: BusStation_elderlySatOnLeftSeats == true
//   Target Scene: ElderlyLeftScene

// Branch 2: "Elderly On Right"
//   Conditions: BusStation_elderlySatOnRightSeats == true
//   Target Scene: ElderlyRightScene
```

The system automatically evaluates branches after a scene completes and executes the first matching branch.

---

## Migration from Legacy System

### Overview

| Legacy System | V2 System | Status |
|--------------|-----------|--------|
| LevelDirector.cs | SceneSequencer + Components | **Migrate** |
| LevelDirectors.cs | SceneEvents / Utility class | **Deprecate** |
| Level1Director.cs | SceneBranch + CutsceneDirector | **Migrate** |

### Step 1: Create LevelDirectorConfig

1. Right-click in Project window
2. Create > Game > Level Director Config
3. Name it `LevelDirectorConfig`
4. Place in `Resources/` folder (for auto-loading) or assign manually

**Configure defaults:**
- Default Character Scale: 0.3636f (or your project's value)
- Seated Rotation: (0, 90, 0)
- Movement speeds and timeouts as needed

### Step 2: Create SceneDataSO Assets

For each scene in your old LevelDirector, create a SceneDataSO:
1. Right-click in Project window
2. Create > Game > Level Director > Scene Data
3. Name it appropriately (e.g., `BusArrivalScene`)

**Migrating Data:**
- **Seat Assignments**: Structure is identical, just copy values to SeatAssignmentData
- **Movement Assignments**: Structure is identical, just copy values to MovementAssignmentData
- **Scene Events**: Structure is identical, just copy values to SceneEventData
- **Seat Checks**: V2 still uses original SeatCheckData, assign to `seatChecks` array

### Step 3: Migrating Branching Logic (Level1Director → SceneBranch)

The most significant change is replacing hardcoded branching with data-driven conditions.

**Old Approach (Level1Director.cs):**
```csharp
bool elderlyOnLeft = boolTracker.BusStation_elderlySatOnLeftSeats;
bool elderlyOnRight = boolTracker.BusStation_elderlySatOnRightSeats;

if (elderlyOnLeft && !kidsStopped)
{
    // Scene A logic
}
else if (elderlyOnRight && !kidsStopped)
{
    // Scene B logic
}
// ... more scenarios ...
```

**New Approach (SceneBranch):**
1. Create separate SceneDataSO for each scenario (e.g., `BusScene_ElderlyLeft.scenedata`)
2. Configure branches in your main SceneDataSO:
   - Branch: "Elderly On Left"
     - Conditions: BusStation_elderlySatOnLeftSeats == true
     - Target Scene: BusScene_ElderlyLeft
3. The SceneSequencer automatically evaluates and executes the first matching branch

### Step 4: Setup SceneSequencer

1. Create a GameObject in your scene (e.g., "LevelDirector")
2. Add `SceneSequencer` component
3. Add `NPCMovementController` component
4. Add `SeatManagerBridge` component
5. Assign your SceneDataSO assets to the `sceneDataList`
6. Assign LevelDirectorConfig (optional - will auto-load from Resources)

### Step 5: Update References

**Old Code:**
```csharp
LevelDirector levelDirector = FindObjectOfType<LevelDirector>();
levelDirector.ExecuteScene(0);
```

**New Code:**
```csharp
SceneSequencer sequencer = FindObjectOfType<SceneSequencer>();
sequencer.ExecuteScene(0);
sequencer.ExecuteSceneByName("BusArrival");
```

### Step 6: Level1Director Cleanup

**What to Keep in CutsceneDirector:**
- Cutscene-specific logic (dolly camera animation)
- Animation waiting logic
- Bus boarding logic (if specific to Level 1)
- Actor ordering (using ActorOrderingConfiguration)

**What to Remove:**
- Hardcoded branching logic (replaced by SceneBranch)
- Redundant utility methods (already in SceneSequencer)

**Consider Renaming:**
If the cutscene logic is reusable across levels, rename `CutsceneDirector` to `CutsceneDirector` or `CinematicDirector`.

### Step 7: Deprecate Old Files

After migration is complete and tested:
1. **LevelDirector.cs** - Mark as `[Obsolete]` or move to `Legacy/` folder
2. **LevelDirectors.cs** - Move utility methods to a shared location, then deprecate
3. **Level1Director.cs** - Can be deleted if fully replaced by V2

### Common Migration Issues

| Issue | Solution |
|-------|----------|
| NPCs not moving | Check that NPCMovementController component is added to the SceneSequencer GameObject |
| Seat assignments failing | Verify SeatManagerBridge component is added and LevelDirectorConfig has correct scale/rotation values |
| Branching not working | Verify BoolTracker flag names match exactly (case-sensitive) and targetScene is assigned |
| Null reference errors | Use the validation context menus to identify missing references |

---

## Common Patterns

### Sequential Movement (Queue)
```
Movement 0: waitForPrevious = false (starts immediately)
Movement 1: waitForPrevious = true (waits for 0)
Movement 2: waitForPrevious = true (waits for 1)
Movement 3: waitForPrevious = true (waits for 2)
```

### Parallel Movement (Crowd)
```
Movement 0: waitForPrevious = false
Movement 1: waitForPrevious = false
Movement 2: waitForPrevious = false
All execute simultaneously
```

### Sequential Events
```
Event 0: waitForPrevious = true
Event 1: waitForPrevious = true
Event 2: waitForPrevious = true
Execute one at a time
```

### Parallel Events
```
Event 0: waitForPrevious = false
Event 1: waitForPrevious = false
Event 2: waitForPrevious = false
All execute simultaneously
```

### Branching Hierarchy
```
Main Scene
├── Branch 1: Condition A → Scene A
├── Branch 2: Condition B → Scene B
└── Branch 3: (no conditions) → Scene C (default)
```

---

## Debugging

### Enable Logging
In LevelDirectorConfig:
- `logExecutionSteps` - Log scene execution flow
- `enableVerboseLogging` - Detailed coroutine logging
- `logSeatChecks` - Log seat occupancy changes

### View Gizmos
SceneSequencer draws gizmos in the editor for:
- **Cyan spheres**: Seat assignment targets
- **Orange lines**: Movement paths
- **Transparent spheres**: Arrival distance thresholds

### Check Runtime State
In Play Mode, SceneSequencer inspector shows:
- Is Scene Executing
- Active Scene Index
- Total Scenes
- Active Scene Name

---

## Troubleshooting

| Problem | Solution |
|---------|----------|
| NPCs not moving to seats | Check if NavMeshAgent is enabled and on NavMesh. Verify seat object is assigned. Check NavMesh registration timeout in config. |
| Scene not executing | Verify sceneDataList is not empty. Check if another scene is already executing. Look for error logs in console. |
| Branching not working | Verify BoolTracker flags are set correctly. Check condition flag names match exactly. Ensure targetScene is assigned in branch. |
| NPCs wrong scale/rotation | Check LevelDirectorConfig seatedRotation and defaultCharacterScale. Verify seatOffset is appropriate for your seats. |
| Config not loading | Place LevelDirectorConfig in Resources folder. |

---

## File Structure

```
Assets/Scripts/V2LevelDirectorSystem/
├── SceneSequencer.cs              (Main execution engine)
├── NPCMovementController.cs       (Movement logic)
├── SeatManagerBridge.cs           (Seating logic)
├── LevelDirectorConfig.cs         (Configuration)
├── SceneDataSO.cs                 (Scene data container)
├── SeatCheckDataSO.cs             (Seat check extensions)
├── CutsceneDirector.cs            (Level 1 cutscene specifics)
├── Examples/
│   └── SceneDataExamples.cs       (8 example configurations)
├── Editor/
│   ├── SceneDataSOEditor.cs       (SceneData inspector)
│   ├── SceneSequencerEditor.cs    (Sequencer inspector)
│   └── MigrationHelper.cs         (Migration window)
└── README.md                      (This file)
```

---

## Best Practices

1. **Use ScriptableObjects for Data** - SceneDataSO assets are reusable and easy to version control
2. **Configure LevelDirectorConfig** - Centralize your project's movement/character settings
3. **Validate Frequently** - Use the context menu validation to catch errors early
4. **Use Branching for Story Variations** - Replace hardcoded if-else with SceneBranch
5. **Test in Play Mode** - Use the "Test Active Scene" context menu for quick iteration
6. **Enable Logging During Development** - Disable in production for performance

---

## Getting Help

- **Migration Helper Window**: `Tools > Level Director > Migration Helper`
- **Example Configurations**: See `SceneDataExamples.cs` for 8 detailed examples
- **Validation Tools**: Use context menu actions on SceneSequencer and SceneDataSO
