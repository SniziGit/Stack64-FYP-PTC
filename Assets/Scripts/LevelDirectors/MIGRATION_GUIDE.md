# CutsceneSequencer Migration Guide

## Overview

The `LevelDirectors` base class has been replaced with a new data-driven `CutsceneSequencer` system. This eliminates the need to create inherited classes like `Level1Director` for each level. All cutscene logic can now be configured entirely through the Unity Inspector.

## What Changed

### Before (Old System)
```csharp
// Had to create a new class for each level
public class Level1Director : LevelDirectors
{
    // Hardcoded cutscene logic
    public override void PlayEndingCutscene() { ... }
    public override void SetupCutscene() { ... }
}
```

### After (New System)
```csharp
// Single CutsceneSequencer component for all levels
// Configure everything in the Inspector
public class CutsceneSequencer : MonoBehaviour
{
    // Data-driven sequences - no coding required
    public List<CutsceneSequence> cutsceneSequences;
}
```

## Migration Steps

### Step 1: Replace LevelDirectors with CutsceneSequencer

1. Open your scene
2. Find the GameObject with `Level1Director` (or other level-specific director)
3. Remove the `Level1Director` component
4. Add the `CutsceneSequencer` component
5. Re-assign any shared references (passenger manager, etc.)

### Step 2: Convert Hardcoded Logic to Data-Driven Steps

The new system uses `CutsceneStep` types to replicate what was previously hardcoded:

| Old Code Pattern | New CutsceneStep Type |
|-----------------|----------------------|
| `SwitchToCamera(index)` | `SwitchCamera` step |
| `actor.SetActive(true)` | `ShowActors` or `SetObjectActive` step |
| `actor.SetActive(false)` | `HideActors` or `SetObjectActive` step |
| `MoveCharacterToPosition()` | `MoveCharacter` step |
| `onExecute.Invoke()` | `CustomEvent` step |
| `WaitForSeconds()` | `Wait` step |
| Camera dolly animation | `CameraDolly` step |
| `WaitForAnimator()` | `WaitForAnimation` step |
| `passengerManager.BoardCharacter()` | `BoardCharacter` step |

### Step 3: Re-create Level1Director Logic in Inspector

Here's how to migrate the Level1Director ending cutscene:

#### Old Level1Director.PlayEndingCutscene():
```csharp
SwitchToCamera(endingCameraIndex);
busObject.SetActive(true);
StartCoroutine(WaitForAnimation(busObject.GetComponent<Animator>()));
StartCoroutine(StartCameraDolly());
```

#### New CutsceneSequencer Configuration:

**Sequence Name:** "Ending Cutscene"

**Step 1: Switch Camera**
- Step Type: `SwitchCamera`
- Camera Reference: `ByIndex`
- Camera Index: `0` (or your ending camera index)
- Wait For Previous: `true`
- Completion Wait: `0.5`

**Step 2: Show Bus**
- Step Type: `SetObjectActive`
- Target Object: `busObject`
- Set Active: `true`
- Wait For Previous: `true`
- Completion Wait: `0.1`

**Step 3: Wait for Animation**
- Step Type: `WaitForAnimation`
- Target Animator: `busObject.GetComponent<Animator>()`
- Wait For Previous: `true`
- Completion Wait: `0.5`

**Step 4: Camera Dolly**
- Step Type: `CameraDolly`
- Dolly Duration: `5`
- Dolly Delay: `1`
- Wait For Previous: `true`
- Completion Wait: `0.5`

**Step 5: Trigger Ending**
- Step Type: `TriggerEnding`
- Wait For Previous: `true`
- Completion Wait: `0`

### Step 4: Handle Conditional Logic (Advanced)

Level1Director had conditional actor ordering based on `BoolTracker` (now removed). Use `GameStateTracker` for conditional logic:

**Option A: Use CustomEvent steps**
- Create a step with `CustomEvent` type
- In the UnityEvent, call a method that implements your conditional logic
- This keeps the inspector clean while allowing complex logic

**Option B: Multiple sequences**
- Create separate sequences for each scenario
- Use UnityEvents or code to decide which sequence to execute based on conditions

Example:
```csharp
// In your level setup code
if (boolTracker.BusStation_elderlySatOnLeftSeats)
{
    cutsceneSequencer.ExecuteSequenceByName("ElderlyLeftScenario");
}
else if (boolTracker.BusStation_elderlySatOnRightSeats)
{
    cutsceneSequencer.ExecuteSequenceByName("ElderlyRightScenario");
}
```

### Step 5: Update LevelManager Reference

The `LevelManager` component has a `levelDirector` field. Update it:

```csharp
// Old
[SerializeField] private LevelDirectors levelDirector;

// New
[SerializeField] private CutsceneSequencer cutsceneSequencer;
```

And update the code:
```csharp
// Old
levelDirector?.SetupCutscene();
levelDirector?.PlayEndingCutscene();

// New
cutsceneSequencer?.ExecuteSequenceByName("SetupCutscene");
cutsceneSequencer?.ExecuteSequenceByName("EndingCutscene");
```

## CutsceneStep Types Reference

### SwitchCamera
Switch to a specific camera
- **Camera Reference:** ByIndex, ByName, or ByReference
- **Camera Index:** Index in CinemachineCameraManager
- **Camera Name:** Name in CinemachineCameraManager
- **Camera Ref:** Direct camera reference

### ShowActors / HideActors
Show or hide actor objects
- **Target Objects:** Array of GameObjects to show/hide

### MoveCharacter
Move a character to a position
- **Character:** GameObject to move
- **Target Position:** Transform to move to
- **Use NavMesh:** Use NavMesh if available
- **Arrival Distance:** Threshold to consider movement complete
- **Snap To Position:** Instant teleport instead of animation
- **Override Y:** Override Y axis position
- **Target Rotation:** Target rotation (zero = keep current)

### ShowCutsceneObjects / HideCutsceneObjects
Show or hide cutscene props/objects
- **Target Objects:** Array of GameObjects to show/hide

### CustomEvent
Execute a custom UnityEvent
- **On Execute:** UnityEvent to invoke

### Wait
Wait for a specified duration
- **Wait Duration:** Duration in seconds

### CameraDolly
Move camera along a dolly path
- **Dolly Duration:** Duration of dolly movement
- **Dolly Delay:** Delay before starting dolly

### TriggerEnding
Invoke the ending event
- No additional settings

### WaitForAnimation
Wait for an animator to finish
- **Target Animator:** Animator to wait for

### BoardCharacter
Board a character to a vehicle
- **Character:** Character to board
- **Passenger Manager:** PassengerManager to use

### SetObjectActive
Set a single object's active state
- **Target Object:** Object to set active
- **Set Active:** true to activate, false to deactivate

## Common Patterns

### Sequential Steps
Set `Wait For Previous: true` to execute steps one after another.

### Parallel Steps
Set `Wait For Previous: false` to execute steps simultaneously.

### Auto-Execute Next Sequence
Enable `Auto Execute Next Sequence` on a sequence to automatically chain sequences together.

## Benefits of the New System

1. **No Inheritance Required:** Single component for all levels
2. **Inspector-Driven:** Game designers can configure cutscenes without coding
3. **Reusability:** Sequences can be copied between levels
4. **Debugging:** Each step is logged for easier debugging
5. **Flexibility:** Easy to add new step types without changing code
6. **Visual Editor:** Custom editor makes configuration intuitive

## Troubleshooting

### "CinemachineCameraManager not found"
Ensure you have a CinemachineCameraManager in your scene.

### "Animator is null in WaitForAnimation step"
Make sure you've assigned the Animator field in the step.

### Steps not executing in order
Check the `Wait For Previous` setting on each step.

### Sequence not auto-executing
Ensure `Auto Execute Next Sequence` is enabled and there is a next sequence available.

## Deleting Old Files

After migration is complete and tested:

1. Delete `LevelDirectors.cs` (already done)
2. Delete `Level1Director.cs` (or keep as reference until migration is complete)
3. Delete `Level1DirectorEditor.cs` (no longer needed)

## Support

If you encounter issues during migration:
1. Check the console for detailed error messages
2. Each step logs its execution with descriptive messages
3. Use the "Execute Active Sequence" button in the editor to test sequences in play mode
