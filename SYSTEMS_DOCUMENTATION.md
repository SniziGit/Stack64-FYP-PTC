# The Journey Between Us - Game Systems Documentation

**Version:** 0.0.5-prealpha  
**Project:** Stack64 Studios  
**Last Updated:** November 26, 2026

---

## Table of Contents

1. [Overview](#overview)
2. [Player System](#player-system)
3. [Interaction System](#interaction-system)
4. [Dialogue System](#dialogue-system)
5. [NPC System](#npc-system)
6. [Seat System](#seat-system)
7. [Storyline System](#storyline-system)
8. [Level Management](#level-management)
9. [Mini Game System](#mini-game-system)
10. [Game State Management](#game-state-management)
11. [Scene Transitions](#scene-transitions)
12. [Camera System](#camera-system)

---

## Overview

"The Journey Between Us" is an adventure/puzzle game with minigames and life simulation elements. The game is built on Unity and uses a component-based architecture with singleton managers for core systems.

### Core Architecture

- **Game Engine:** Unity with C# scripting
- **Navigation:** Unity NavMesh for character movement
- **State Management:** Singleton pattern for managers
- **Event-Driven:** UnityEvents for system communication
- **Visual Editor:** Custom dialogue graph system with node-based editing

### Key Design Patterns

- **Singleton Pattern:** Used for GameManager, LevelManager, StorylineManager, SeatManager, etc.
- **State Machine:** NPCStorylineController uses StoryState enum for NPC behavior
- **Task System:** Behavior tree-like system for NPC AI (Utility AI)
- **Event-Based:** Dialogue, storyline progression, and level events use UnityEvents

---

## Player System

### Overview

The Player system handles player movement, input, and interaction capabilities. It uses NavMeshAgent for navigation and joystick controls for movement.

### Core Components

#### Player.cs
**Location:** `Assets/Scripts/Player.cs`

**Responsibilities:**
- Manages player movement via NavMeshAgent
- Handles joystick input for directional movement
- Controls movement permissions (canMove flag)
- Supports external control by minigames/cutscenes
- Manages sprite animation through SpriteAnimator

**Key Properties:**
- `canMove`: Controls whether player can move (set by minigames/interactions)
- `externalControl`: When true, Player.Update skips joystick input and path resets (used by minigames that drive NavMeshAgent directly)
- `Instance`: Singleton reference for easy access

**Movement Blocking Conditions:**
Player movement is blocked when:
- Dialogue is running (`DialogueGraphRunner.AnyDialogueRunning`)
- `canMove` is false
- NavMeshAgent is disabled or not on NavMesh
- `externalControl` is true (minigame/cutscene control)

**Integration:**
- Uses `SpriteAnimator` for bounce animation
- Integrates with `UncleWalkingMiniGame` for camera effects
- References joystick component for input

---

## Interaction System

### Overview

The interaction system centralizes all player interaction logic, using proximity detection to determine which interactable objects are available. It handles both NPC dialogue and seat interactions.

### Core Components

#### PlayerProximityScanner.cs
**Location:** `Assets/Scripts/Components/PlayerProximityScanner.cs`

**Responsibilities:**
- Scans for interactable targets within a configurable radius
- Tracks the closest target to the player
- Displays interaction popup above closest interactable
- Provides query methods for other systems

**Key Features:**
- Uses `Physics.OverlapSphere` for detection
- Configurable detection radius and target layers
- Interval-based scanning (configurable, default 0.1s)
- Shared interaction popup for NPC/seat targets
- XZ-plane distance calculation (ignores height differences)

**Public API:**
- `GetClosest<T>()`: Returns closest in-range component of type T
- `GetAll<T>()`: Returns all in-range components of type T
- `IsInRangeOf(Transform)`: Checks if transform is in detection radius
- `IsClosestTargetOf(Transform)`: Checks if transform is the closest target

**Integration:**
- Singleton pattern (one scanner on player)
- Used by DialogueNPCTrigger, SeatManager, PlayerInteractionManager

#### PlayerInteractionManager.cs
**Location:** `Assets/Scripts/Components/PlayerInteractionManager.cs`

**Responsibilities:**
- Central interaction key dispatcher (E key by default)
- Routes interaction to appropriate target (NPC or seat)
- Handles seated player stand-up logic
- Suppresses NPC interaction when seat is nearer

**Interaction Priority:**
1. If player is seated → Stand up (E key)
2. Compare distances to nearest NPC and nearest seat
3. If NPC is closer → Start dialogue
4. If seat is closer → Seat interaction

**Special Rules:**
- NPC interaction is suppressed when an NPC is following AND a seat is nearer
- Dialogue running blocks all interactions
- Movement locked blocks NPC interaction

**Public API:**
- `IsNPCInteractionBlocked(Transform)`: Checks if NPC interaction should be suppressed

---

## Dialogue System

### Overview

The dialogue system is a custom node-based visual editor with typewriter text effects, speaker portraits, and choice support. It supports multiple dialogue graphs per NPC and can swap dialogues dynamically.

### Core Components

#### DialogueGraphRunner.cs
**Location:** `Assets/Scripts/TypewriterDialoguePackage/VisualEditor/DialogueGraphRunner.cs`

**Responsibilities:**
- Executes dialogue graphs at runtime
- Handles node execution (Text, Choice, Condition, Event, etc.)
- Manages UI (dialogue panel, speaker text, portraits, choices)
- Provides typewriter text effect
- Supports variable system and function bindings
- Handles camera switching for different speakers

**Key Features:**
- Multiple dialogue graphs support
- Variable system with overrides
- Function binding for UnityEvents
- Speaker transform/camera bindings
- World space UI support
- Typewriter effect with skip functionality
- Static `AnyDialogueRunning` property for blocking other systems

**Node Types:**
- StartNode: Entry point
- TextNode: Display dialogue text
- ChoiceNode: Present player choices
- ConditionNode: Branch based on conditions
- SetVariableNode: Modify dialogue variables
- WaitNode: Pause execution
- EventNode: Invoke UnityEvents
- EndNode: Terminate dialogue

**Public API:**
- `StartDialogue()`: Start the active dialogue graph
- `StartDialogue(int)`: Start specific graph by index
- `StopDialogue()`: Stop current dialogue
- `SetDialogueGraph(DialogueGraph)`: Set active graph
- `AddDialogueGraph(DialogueGraph)`: Add graph to array

#### DialogueNPCTrigger.cs
**Location:** `Assets/Scripts/DialogueNPCTrigger.cs`

**Responsibilities:**
- Self-contained NPC dialogue interaction
- Manages multiple dialogue graphs per NPC (e.g., greeting, after quest)
- Validates interaction conditions (range, closest target, movement state)
- Manages player movement during dialogue
- Tracks dialogue history via GameStateTracker

**Inspector Setup:**
- Assign `DialogueGraphRunner` (shared or per-NPC)
- Assign `DialogueGraph[]` array with all dialogue states for this NPC
- Set `npcId` for dialogue history tracking (auto-generated from GameObject name if empty)
- Set `currentDialogueIndex` to swap dialogues from scripts or Unity events
- Set `triggerOnEnter=true` to auto-start dialogue when player enters trigger bounds
- Set `triggerOnce=true` to prevent re-triggering after first interaction
- Add a trigger collider (SphereCollider or BoxCollider) if using triggerOnEnter

**Public API:**
- `SetDialogueIndex(int)`: Swap to a different dialogue graph
- `SetDialogueGraph(DialogueGraph)`: Set dialogue directly
- `SetInteractable(bool)`: Enable/disable interaction
- `HasPlayedDialogue(int)`: Check if specific dialogue was played
- `GetTimesTalkedTo()`: Get total interaction count
- `ResetTrigger()`: Reset trigger state so it can be triggered again
- `IsInteractable`: Property to check/set interactability
- `CurrentDialogueIndex`: Get current dialogue index
- `CurrentDialogueGraph`: Get current dialogue graph

**Interaction Modes:**
- **Scanner-based (default):** NPC only accepts interaction while inside the player's scanner radius AND is the closest detected target
- **Trigger-based (optional):** Set `triggerOnEnter=true` to auto-start dialogue when player enters the NPC's trigger collider

**Interaction Conditions (Scanner-based):**
- NPC must be in scanner radius
- NPC must be the closest target
- Player must be able to move
- NPC must be interactable
- Interaction not blocked by seat priority

**Trigger Behavior:**
- When `triggerOnEnter=true`: Dialogue starts automatically when player enters trigger collider
- When `triggerOnce=true`: NPC becomes uninteractable after being triggered once (prevents re-triggering)
- Call `ResetTrigger()` to allow triggering again

**Movement Management:**
- Captures player's `canMove` state before dialogue
- Sets `canMove = false` during dialogue
- Restores original state after dialogue ends

---

## NPC System

### Overview

The NPC system manages non-player character behavior using a state machine for storyline progression and a task-based AI system for general behavior. NPCs can follow the player, move to destinations, and interact with obstacles.

### Core Components

#### NPCStorylineController.cs
**Location:** `Assets/Scripts/NPC Systems/NPCStorylineController.cs`

**Responsibilities:**
- Manages NPC storyline progression using state machine
- Handles movement to destinations
- Manages following behavior
- Detects obstacles during following
- Coordinates with NPCFollow component

**State Machine:**
```csharp
public enum StoryState
{
    Idle,
    MovingToDestination,
    AtDestination,
    WaitingForPlayer,
    FollowingPlayer,
    Obstructed
}
```

**State Behaviors:**
- **Idle:** Waiting for start trigger
- **MovingToDestination:** NavMesh pathing to destination point
- **AtDestination:** Arrived, waiting for external trigger
- **WaitingForPlayer:** Waiting for player to choose to help
- **FollowingPlayer:** Following player via NPCFollow component
- **Obstructed:** Blocked by obstacle, waiting for clearance

**Obstacle Detection:**
- Raycasts in movement direction and angled directions
- Configurable detection range and angle
- Checks against obstacle layer mask
- Pauses following when obstacle detected

**Public API:**
- `StartStoryline()`: Begin storyline (move to destination)
- `OnPlayerChooseToHelp()`: Player chooses to help (start following)
- `ClearObstruction()`: Resume following after obstacle cleared
- `StopFollowingPlayer()`: Stop following (e.g., when seated)
- `SetPlayerTransform(Transform)`: Set player target dynamically

#### NPCFollow.cs
**Location:** `Assets/Scripts/NPC Systems/NPCFollow.cs`

**Responsibilities:**
- Handles actual following movement logic
- Maintains follow distance
- Registers/unregisters with SeatManager

**Integration:**
- Used by NPCStorylineController during FollowingPlayer state
- Registers followers with SeatManager for seat offering logic

#### AIController.cs (New System)
**Location:** `Assets/Scripts/NPC Systems/NEW/AIController.cs`

**Responsibilities:**
- Base controller for new task-based AI system
- Manages NavMeshAgent integration
- Runs UtilitySelector for task evaluation
- Handles velocity and movement state

**Task System:**
The new NPC system uses a behavior tree-like task system:
- **Task**: Base class with OnEntry, OnUpdate, OnExit, GetUtility
- **UtilitySelector**: Selects task with highest utility score
- **Sequence**: Executes tasks in order
- **Repeater**: Repeats a task indefinitely
- **Actions**: Log, Wait, FollowGroup, Wander

**Task Status:**
```csharp
public enum TaskStatus
{
    Success,
    Failure,
    Running
}
```

**Public API:**
- `SetNonPC(NonPC)`: Configure NPC reference
- `CreateTasks()`: Override to build task tree (derived classes)

#### NonPC.cs / NonPCController.cs
**Location:** `Assets/Scripts/NPC Systems/NEW/`

**Responsibilities:**
- Data model for NPCs in new system
- Base component for NPC behavior
- Provides walk speed, destination, and movement state

---

## Seat System

### Overview

The seat system manages bench seating interactions, tracking occupancy and offering seats to either the player or following NPCs. It integrates with the interaction system and NPC following system.

### Core Components

#### SeatManager.cs
**Location:** `Assets/Scripts/SeatManager.cs`

**Responsibilities:**
- Registry for all seats (SitInteraction benches)
- Tracks seat occupancy
- Handles sit/stand interactions
- Manages NPC follow registry
- Offers seat choice (player vs NPC)

**Data Structure:**
```csharp
public class Seat
{
    public SitInteraction Bench;
    public int SeatIndex;
    public Transform Position;
    public GameObject Occupant;
    public bool IsOccupied;
}
```

**Registration:**
- Benches register themselves via `RegisterSeat()`
- Each bench's seat positions are flattened into individual Seat records
- Supports multi-seat benches

**Interaction Flow:**
1. PlayerProximityScanner detects nearest seat
2. PlayerInteractionManager calls `TryInteract()`
3. SeatManager checks if NPC is following
4. If following → Show choice (1: sit yourself, 2: offer to NPC)
5. If not following → Player sits directly

**NPC Seating:**
- When NPC sits, following is stopped
- NPC facade's wantsToFollow flag is cleared
- NPCStorylineController transitions out of FollowingPlayer state
- NPCFollow component is stopped

**Public API:**
- `TryInteract(SitInteraction)`: Handle seat interaction
- `TryStandPlayer()`: Stand up if seated
- `OfferSeatToPlayer(SitInteraction)`: Make player sit
- `OfferSeatToNPC(SitInteraction)`: Make following NPC sit
- `StandUpAll()`: Stand up all seated characters
- `DisableAllBenches()`: Disable all bench interactions

**NPC Follow Registry:**
- `RegisterFollower(GameObject)`: NPC starts following
- `UnregisterFollower(GameObject)`: NPC stops following
- Used by PlayerInteractionManager to suppress NPC interaction when seat is nearer

#### SitInteraction.cs
**Location:** `Assets/Scripts/SitInteraction.cs`

**Responsibilities:**
- Bench-level interaction component
- Performs hop animation
- Manages seat positions
- BenchRoot property for registry identification

---

## Storyline System

### Overview

The storyline system coordinates multiple NPC storylines, tracks completion, and manages scene transitions based on story progression. It integrates with the ending system to determine the final outcome.

### Core Components

#### StorylineManager.cs
**Location:** `Assets/Scripts/Storyline/StorylineManager.cs`

**Responsibilities:**
- Central coordinator for NPC storylines
- Tracks NPC completion status
- Triggers scene transitions
- Manages storyline events

**Configuration:**
- `npcControllers`: List of NPCStorylineController references
- `nextSceneName`: Scene to load on completion
- `requiredNpcsToComplete`: Number of NPCs needed to advance
- `autoLoadNextScene`: Auto-transition when complete
- `autoLoadEndingOnComplete`: Load ending scene on completion

**Events:**
- `onAllNpcsCompleted`: Fired when required NPCs complete
- `onStoryProgressChanged`: Fired when any NPC completes
- `onNPCFailed`: Fired when NPC fails storyline

**Public API:**
- `RegisterNPC(NPCStorylineController)`: Register NPC dynamically
- `OnNPCCompleted(NPCStorylineController)`: Mark NPC as completed
- `OnNPCFailed(NPCStorylineController)`: Mark NPC as failed
- `StartAllStorylines()`: Start all registered NPC storylines
- `StartNPCStoryline(int/NPCStorylineController)`: Start specific NPC
- `LoadNextScene()`: Transition to configured next scene
- `LoadEndingScene()`: Load ending based on game state
- `GetCompletedNPCCount()`: Get number of completed NPCs
- `IsNPCCompleted(NPCStorylineController)`: Check specific NPC status

#### NPCStorylineController Integration
NPCs call `StorylineManager.Instance.OnNPCCompleted(this)` when they reach their final destination/state, triggering storyline progression checks.

---

## Level Management

### Overview

The level management system handles level-specific settings, timer management, and level conclusion logic. It coordinates between GameManager and LevelManager to provide a cohesive level experience.

### Core Components

#### GameManager.cs
**Location:** `Assets/Scripts/SYSTEMS/GameManager.cs`

**Responsibilities:**
- Singleton manager for overall game state
- Manages game timer
- Initializes storyline system
- Provides timer events for other systems

**Timer System:**
- Total time configured by LevelManager (in minutes)
- Converts to seconds internally
- Tracks elapsed time
- Fires events on percentage changes and completion

**Events:**
- `OnTimePercentageChanged(float)`: Fired when timer percentage updates
- `OnTimerComplete`: Fired when timer reaches zero

**Initialization:**
- Creates GameStateTracker if missing
- Creates StorylineManager if missing
- Registers NPC controllers from LevelManager
- Auto-starts storylines if configured

**Public API:**
- `AddTime(float minutes)`: Add time to timer
- `SetTime(float minutes)`: Set total time
- `PauseTimer()`: Pause timer
- `ResumeTimer()`: Resume timer
- `GetRemainingMinutes()`: Get remaining time
- `GetTimePercentage()`: Get percentage remaining

#### LevelManager.cs
**Location:** `Assets/Scripts/LevelManager.cs`

**Responsibilities:**
- Level-specific configuration
- Timer UI updates
- NPC controller registration
- Level conclusion logic
- Color-based timer warnings

**Configuration:**
- `totalMinutes`: Level duration
- `timerText`: UI text reference
- `timerBar`: UI slider reference
- Color settings (full, warning, critical)
- `autoStartStorylines`: Auto-start NPC storylines
- `storylineStartDelay`: Delay before starting storylines
- `npcControllers`: Array of NPC controllers
- `levelDirector`: Level conclusion cutscene handler
- `endLevelMessage`: UI message on level end
- `benches`: Array of SitInteraction to disable on end

**Timer UI:**
- Updates text and slider based on percentage from GameManager
- Changes color based on thresholds:
  - ≤10%: Critical (red)
  - ≤40%: Warning (yellow)
  - >40%: Full time (green)

**Level Conclusion Sequence:**
1. Stop all active minigames
2. Disable player input
3. Stop all NPCs from following
4. Stop all patrolling NPCs
5. Make all characters stand up
6. Stop active dialogues/storylines
7. Disable seat interactions
8. Show end level message
9. Use LevelDirector for ending cutscene
10. Mark level as completed
11. Hide UI message

**Public API:**
- `ConcludeLevel()`: Trigger level conclusion
- `TotalMinutes`: Property for duration
- `AutoStartStorylines`: Property for auto-start setting
- `StorylineStartDelay`: Property for delay
- `NPCControllers`: Property for NPC array
- `IsLevelConcluded`: Property for completion status

#### LevelDirectors.cs
**Location:** `Assets/Scripts/LevelDirectors.cs`

**Responsibilities:**
- Manages level-specific directors (Level1Director, Level2Director, etc.)
- Handles level-specific cutscenes and endings

**Level-Specific Directors:**
- Level1Director: Metro level cutscenes
- Level2Director: Street level cutscenes
- (Extend for Level3 and beyond)

---

## Mini Game System

### Overview

The mini game system provides a base framework for implementing various mini games with common functionality like timer management, player control disabling, and VFX spawning.

### Core Components

#### MiniGameBase.cs
**Location:** `Assets/Scripts/Components/MiniGameBase.cs`

**Responsibilities:**
- Base class for all mini games
- Provides common mini game lifecycle
- Manages timer UI
- Handles player state during mini game

**Lifecycle Methods:**
- `OnMinigameStart()`: Override for start logic
- `OnMinigameEnd()`: Override for cleanup
- `OnMinigameUpdate()`: Override for per-frame logic

**Common Features:**
- Timer display and management
- Player reference
- Mini game-specific state management

#### UncleWalkingMiniGame.cs
**Location:** `Assets/Scripts/Mini Games/UncleWalkingMiniGame.cs`

**Responsibilities:**
- Walking mini game with tap controls
- Player movement control via NavMeshAgent
- Camera effects on NPC collision
- Fail state with rotation limits
- Win state with end trigger

**Gameplay:**
- Tap left/right icons to move player
- Cannot tap same direction twice (fail condition)
- Rotation must stay within ±50 degrees (fail condition)
- Reach end trigger to win

**Camera Effect:**
- Triggered when player collides with NPC children
- Rotates camera X to 90 degrees quickly
- Sets Cinemachine Follow offset Y to -0.15
- Waits for tunable duration
- Reverts to original rotation and offset

**Player Control:**
- Uses `externalControl = true` to bypass Player.Update
- Directly drives NavMeshAgent
- Disables SpriteAnimator rotation during mini game
- Handles bounce animation independently

**Win/Fail VFX:**
- Spawns fail VFX on fail state
- Spawns win VFX on end trigger
- Uses CoroutineUtils.SpawnVFX helper

#### Other Mini Games
- **BalancingMiniGameManager:** Balancing mini game
- **CatchChildrenMiniGame:** Catch children mini game
- **EmojiReactMiniGame:** Emoji reaction mini game
- **WordMatchMiniGame:** Word matching mini game

---

## Game State Management

### Overview

The game state management system tracks persistent game data across scenes, including minigame results, POV unlocks, and ending determination. It persists across scenes using singleton with DontDestroyOnLoad.

### Core Components

#### GameStateTracker.cs
**Location:** `Assets/Scripts/Storyline/GameStateTracker.cs`

**Responsibilities:**
- Central story state manager for branching narratives
- Tracks minigame results (Won, Lost, Skipped)
- Manages POV unlocks
- Determines ending type based on performance
- Manages per-level flags (cleared each level)
- Manages persistent flags (story decisions across levels)
- Tracks dialogue history and NPC interaction counts
- Manages relationship values with NPCs
- Supports int/float/string variables for custom state
- Persists across scenes

**Minigame Tracking:**
```csharp
public enum MinigameResult
{
    Won,
    Lost,
    Skipped
}
```

**Public API (Minigames):**
- `RecordMinigameResult(string, MinigameResult)`: Record result
- `GetMinigameResult(string)`: Get specific result
- `IsMinigameWon(string)`: Check if won
- `IsMinigameLost(string)`: Check if lost
- `GetTotalMinigamesWon()`: Get win count
- `GetTotalMinigamesCompleted()`: Get completion count

**POV System:**
```csharp
public enum POVType
{
    Player,
    NPC1,
    NPC2,
    // etc.
}
```

**Public API (POVs):**
- `UnlockPOV(POVType)`: Unlock a POV
- `IsPOVUnlocked(POVType)`: Check if unlocked
- `GetUnlockedPOVs()`: Get all unlocked POVs
- `UnlockPOVByName(string)`: UnityEvent-friendly unlock

**Ending System:**
```csharp
public enum EndingType
{
    Good,
    Bad,
    Neutral
}
```

**Ending Determination:**
- Win rate ≥70%: Good ending
- Win rate ≤30%: Bad ending
- Otherwise: Neutral ending

**Public API (Endings):**
- `SetEnding(EndingType)`: Set ending type
- `GetEnding()`: Get current ending
- `LoadEndingScene()`: Load appropriate ending scene
- `CheckEndingConditions()`: Auto-determine from results
- `SetEndingByName(string)`: UnityEvent-friendly set

**Level Flags (Cleared per level):**
- Per-level boolean flags (e.g., "BusStation_stoppedBoys")
- Cleared by LevelManager at each level start
- Used for conditional logic within levels

**Public API (Level Flags):**
- `SetLevelFlag(string, bool)`: Set flag value
- `GetLevelFlag(string)`: Get flag value (returns false if never set)
- `ClearLevelFlags()`: Clear all level flags

**Persistent Flags (Story decisions):**
- Flags that persist across level changes
- Used for branching story decisions

**Public API (Persistent Flags):**
- `SetPersistentFlag(string, bool)`: Set flag value
- `GetPersistentFlag(string)`: Get flag value

**Variable System (Int/Float/String):**
- Custom variables for tracking numeric or text state

**Public API (Variables):**
- `SetInt(string, int)`: Set integer value
- `GetInt(string, int)`: Get integer value (with default)
- `IncrementInt(string, int)`: Increment by amount (default 1)
- `SetFloat(string, float)`: Set float value
- `GetFloat(string, float)`: Get float value (with default)
- `SetString(string, string)`: Set string value
- `GetString(string, string)`: Get string value (with default)

**Dialogue History:**
- Track which dialogues have been played
- Count interactions with NPCs

**Public API (Dialogue):**
- `RecordDialoguePlayed(string npcId, int dialogueIndex)`: Mark dialogue as played
- `HasPlayedDialogue(string npcId, int dialogueIndex)`: Check if dialogue was played
- `GetTimesTalkedTo(string npcId)`: Get interaction count with NPC

**Relationship System:**
- Track relationship values with NPCs

**Public API (Relationships):**
- `SetRelationship(string npcId, int value)`: Set relationship value
- `GetRelationship(string npcId, int)`: Get relationship value (with default)
- `ModifyRelationship(string npcId, int delta)`: Add/subtract from relationship

**Backward Compatibility:**
- `BusStation_*` properties kept for existing code (BusStation_helpedElderly, BusStation_stoppedBoys, etc.)
- `GetFlagValue(string)`: Alias for GetLevelFlag (used by Condition system)
- `ClearFlags()`: Clear all flags

**Persistence:**
- Singleton with `PersistAcrossScenes = true`
- Survives scene transitions
- Reset via `ResetGameState()`

---

## Scene Transitions

### Overview

The scene transition system handles loading between game levels and ending scenes with fade effects.

### Core Components

#### SceneSwitching.cs
**Location:** `Assets/Scripts/SceneTransitions/SceneSwitching.cs`

**Responsibilities:**
- Handles scene loading
- Manages scene index configuration
- Provides UnityEvent-friendly methods

#### FadeOutLoading.cs
**Location:** `Assets/Scripts/SceneTransitions/FadeOutLoading.cs`

**Responsibilities:**
- Provides fade out effect during scene transitions
- Manages loading screen overlay

---

## Camera System

### Overview

The camera system manages multiple cameras for different game states (gameplay, mini games, cutscenes) using Cinemachine.

### Core Components

#### CinemachineCameraManager.cs
**Location:** `Assets/Scripts/CinemachineCameraManager.cs`

**Responsibilities:**
- Manages array of Cinemachine cameras
- Provides camera switching functionality
- Supports camera indexing for mini games

**Public API:**
- `GetCamera(int)`: Get camera by index
- Switch between cameras based on game state

**Integration:**
- Used by UncleWalkingMiniGame for minigame camera
- DialogueGraphRunner uses speaker camera bindings
- LevelDirectors use camera for cutscenes

---

## System Integration Diagram

```
GameManager (Timer, Storyline Init)
    ↓
LevelManager (Level Config, Timer UI, NPC Reg)
    ↓
StorylineManager (NPC Coordination, Scene Transitions)
    ↓
NPCStorylineController (Individual NPC State Machines)
    ↓
NPCFollow (Following Logic) → SeatManager (Seat Registry)

Player (Movement, Input)
    ↓
PlayerProximityScanner (Detection)
    ↓
PlayerInteractionManager (Interaction Dispatch)
    ↓
DialogueNPCTrigger OR SitInteraction

DialogueGraphRunner (Dialogue Execution)
    ↓
DialogueBrain (Dialogue Bank)

GameStateTracker (Persistent State)
    ↓
Minigame Results, POV Unlocks, Ending Type
```

---

## Key Interactions

### Starting an NPC Dialogue

1. Player moves near NPC
2. PlayerProximityScanner detects NPC in range
3. PlayerProximityScanner marks NPC as closest target
4. Interaction popup appears above NPC
5. Player presses E key
6. PlayerInteractionManager routes to DialogueNPCTrigger
7. DialogueNPCTrigger validates conditions
8. DialogueNPCTrigger calls DialogueGraphRunner.StartDialogue()
9. Player.canMove set to false
10. Dialogue executes
11. On dialogue end, player.canMove restored

### NPC Following and Seating

1. NPC reaches destination in storyline
2. Player chooses to help (OnPlayerChooseToHelp)
3. NPCStorylineController transitions to FollowingPlayer
4. NPCFollow starts following player
5. NPCFollow registers with SeatManager
6. Player approaches bench
7. PlayerProximityScanner detects bench
8. Player presses E key
9. SeatManager detects NPC is following
10. SeatManager shows choice (1: sit yourself, 2: offer to NPC)
11. Player chooses option 2
12. SeatManager.OfferSeatToNPC() called
13. NPC sits on bench
14. NPC following stopped (NPCFollow.StopFollowing())
15. NPCStorylineController.StopFollowingPlayer() called
16. NPC unregistered from SeatManager

### Level Conclusion

1. Timer reaches zero OR player completes level
2. LevelManager.ConcludeLevel() called
3. LevelCleanup.StopAllMinigames()
4. Player.DisableMovement()
5. LevelCleanup.StopAllFollowers()
6. LevelCleanup.StopAllPatrols()
7. LevelCleanup.StandUpAll(benches)
8. LevelCleanup.DisableAllStorylines()
9. LevelCleanup.DisableBenches(benches)
10. End level message shown
11. LevelDirector.SetupCutscene()
12. LevelDirector.PlayEndingCutscene()
13. Scene transition triggered

---

## Configuration and Setup

### Adding a New NPC

1. Create NPC GameObject with NavMeshAgent
2. Add NPCStorylineController component
3. Configure start/destination points
4. Add DialogueNPCTrigger component
5. Assign DialogueGraphRunner and DialogueGraph
6. Add to LevelManager's NPCControllers array
7. Configure dialogue in DialogueBrain if multiple dialogues needed

### Adding a New Mini Game

1. Create script extending MiniGameBase
2. Override OnMinigameStart, OnMinigameEnd, OnMinigameUpdate
3. Implement mini game-specific logic
4. Configure timer if needed (or disable in base)
5. Add to scene with appropriate triggers
6. Configure VFX references
7. Call EndMinigame() on win/lose

### Adding a New Level

1. Create new scene
2. Add LevelManager (configure duration, NPCs, director)
3. Add GameManager (auto-created if missing)
4. Add StorylineManager (auto-created if missing)
5. Add GameStateTracker (auto-created if missing)
6. Add SeatManager if benches present
7. Add Player with PlayerProximityScanner and PlayerInteractionManager
8. Configure LevelDirector for ending cutscene
9. Add NPCs with NPCStorylineController
10. Configure dialogue graphs

---

## Troubleshooting

### Common Issues

**NPC not moving:**
- Check NavMeshAgent is enabled and on NavMesh
- Verify destination point is assigned
- Check if storyline has been started
- Look for NavMesh path status warnings

**Dialogue not starting:**
- Verify DialogueGraphRunner and DialogueGraph assigned
- Check if NPC is in scanner radius
- Verify NPC is closest target
- Check if player.canMove is true
- Verify interaction key is pressed

**Seat interaction not working:**
- Check if bench is registered with SeatManager
- Verify SitInteraction component is enabled
- Check if seat is already occupied
- Verify player is not already seated

**NPC not following:**
- Verify OnPlayerChooseToHelp has been called
- Check if NPCStorylineController is in FollowingPlayer state
- Verify NPCFollow component is active
- Check if player transform is assigned

**Level not concluding:**
- Verify LevelManager.ConcludeLevel() is called
- Check if LevelDirector is assigned
- Verify LevelDirector.SetupCutscene() and PlayEndingCutscene() work
- Check for errors in LevelCleanup methods

---

## Future Enhancements

### Planned Features

- **Save/Load System:** Persist game state to disk
- **Additional Task System Actions:** Expand NPC AI capabilities
- **More Mini Games:** Implement remaining mini games
- **Dynamic Ending Scenes:** Context-aware ending variations
- **POV System Implementation:** Actual POV switching in gameplay
- **Advanced Dialogue Features:** More node types, conditional text
- **NPC Formation System:** Circle, Column, Convoy formations
- **Pathfinding Improvements:** Dijkstra's algorithm implementation (as per GDD)

### Technical Debt

- Minigame timer management could be more flexible
- Dialogue variable system could be more robust
- NPC AI task system needs more testing
- Error handling in some managers could be improved
- Some singleton dependencies could be refactored to dependency injection

---

## References

### Key Files

- **Player System:** `Assets/Scripts/Player.cs`
- **Interaction:** `Assets/Scripts/Components/PlayerInteractionManager.cs`, `PlayerProximityScanner.cs`
- **Dialogue:** `Assets/Scripts/TypewriterDialoguePackage/VisualEditor/DialogueGraphRunner.cs`
- **NPC:** `Assets/Scripts/NPC Systems/NPCStorylineController.cs`
- **AI:** `Assets/Scripts/NPC Systems/NEW/AIController.cs`
- **Seat:** `Assets/Scripts/SeatManager.cs`
- **Storyline:** `Assets/Scripts/Storyline/StorylineManager.cs`
- **Level:** `Assets/Scripts/SYSTEMS/GameManager.cs`, `LevelManager.cs`
- **State:** `Assets/Scripts/Storyline/GameStateTracker.cs`
- **Mini Games:** `Assets/Scripts/Components/MiniGameBase.cs`

### External Dependencies

- Unity (Game Engine)
- Cinemachine (Camera System)
- TextMeshPro (UI Text)
- Unity.AI (NavMesh)

---

## Contact

For questions or issues regarding the game systems, contact the development team:

- **Team Lead:** Aliyah Nabilah Binte Suhaimi (P2433862)
- **Lead Programmer:** Mohamad Daniel Bin Norazman (P2434058)
- **Programmer:** Gabriel Wong Chong Kwan (P2440332)
- **Lead Artist:** Chia Zi Min, Jenell (P2406880)
- **3D Artist:** Markus Oh Kai Yang (P2442772)
- **Storyboard Artist:** Lau Mei Jek Erin (P2435187)
- **Level Designer:** Chong Xuan Yu (P2406202)

---

*Documentation generated for Stack64 Studios - The Journey Between Us*
