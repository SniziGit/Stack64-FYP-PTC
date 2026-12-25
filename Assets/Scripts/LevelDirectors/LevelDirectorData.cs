using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Serialized data types for LevelDirector. These are plain data containers -
/// all behaviour lives in LevelDirector and its internal runners.
/// </summary>

[Serializable]
public class SeatAssignment
{
    [Tooltip("NPC GameObject to assign to this seat")]
    public GameObject npcCharacter;

    [Tooltip("The seat GameObject to move to")]
    public GameObject seatObject;

    [Tooltip("Offset from seat transform position (Y is usually the important one)")]
    public Vector3 seatOffset = Vector3.zero;

    [Tooltip("Should this NPC be activated when this scene starts?")]
    public bool activateOnSceneStart = true;

    [Tooltip("Should this NPC get off the seat after the interaction?")]
    public bool exitAfterInteraction = false;
}

[Serializable]
public class MovementAssignment
{
    [Tooltip("NPC GameObject to move")]
    public GameObject npcCharacter;

    [Tooltip("Target Transform to move to (uses its position)")]
    public Transform targetTransform;

    [Tooltip("Target rotation (leave zero to keep current rotation)")]
    public Vector3 targetRotation = Vector3.zero;

    [Tooltip("Should this NPC be activated when this scene starts?")]
    public bool activateOnSceneStart = true;

    [Tooltip("Should this NPC use NavMesh for movement?")]
    public bool useNavMesh = true;

    [Tooltip("Override Y axis (if false, keeps current Y)")]
    public bool overrideY = false;

    [Tooltip("Distance threshold to consider movement complete")]
    public float arrivalDistance = 0.25f;

    [Tooltip("Wait for all previous movements to complete before executing this one")]
    public bool waitForPreviousMovement = false;

    [Tooltip("Snap instantly to position instead of animating movement")]
    public bool snapToPosition = false;
}

[Serializable]
public class SceneEvent
{
    [Tooltip("UnityEvent for this scene step")]
    public UnityEvent onExecute = new UnityEvent();

    [Tooltip("Wait for previous event to complete before executing this one")]
    public bool waitForPrevious = true;

    [Tooltip("How long to wait after executing this event")]
    public float completionWait = 1f;
}

public enum SeatCheckTrigger
{
    PlayerSits,
    PlayerStands,
    SpecificCharacterSits,
    SpecificCharacterStands,
    AnyCharacterSits,
    AnyCharacterStands
}

[Serializable]
public class SeatCheckData
{
    [Tooltip("What condition triggers this check")]
    public SeatCheckTrigger trigger = SeatCheckTrigger.PlayerSits;

    [Tooltip("Specific character to check (only used for SpecificCharacter triggers)")]
    public GameObject character;

    [Tooltip("Specific seat object to check (optional - if null, checks any seat)")]
    public GameObject seatObject;

    [Tooltip("UnityEvent to invoke when the character sits")]
    public UnityEvent onSeated = new UnityEvent();

    [Tooltip("UnityEvent to invoke when the character stands up")]
    public UnityEvent onVacated = new UnityEvent();

    [Tooltip("Execute next scene after this check is satisfied")]
    public bool executeNextSceneOnComplete = false;

    [Tooltip("Delay before executing scene transition")]
    public float transitionDelay = 0f;

    [Tooltip("Only trigger once (won't trigger again after first activation)")]
    public bool triggerOnce = true;

    [Tooltip("Description of this check for reference")]
    public string description = "";

    // Runtime state
    [HideInInspector] public bool hasTriggered = false;
    [HideInInspector] public bool wasSeated = false;
    [HideInInspector] public bool wasSeatedInitialized = false;
}

/// <summary>
/// A data-driven rule that reorders cutscene actors at runtime based on
/// BoolTracker/GameStateTracker flag names. The first rule whose conditions
/// match wins; if none match, cutsceneActors order is used.
/// </summary>
[Serializable]
public class BoardingOrderRule
{
    [Tooltip("Description of this rule for reference")]
    public string description = "";

    [Tooltip("All of these flags must be TRUE for the rule to apply (e.g. BusStation_stoppedBoys)")]
    public string[] requiredFlags = new string[0];

    [Tooltip("All of these flags must be FALSE for the rule to apply")]
    public string[] forbiddenFlags = new string[0];

    [Tooltip("Actors in boarding order when this rule matches")]
    public GameObject[] orderedActors;
}

/// <summary>
/// A reusable set of boarding order rules. Create assets of this type
/// (e.g. in Assets/Resources/LevelDirector/) to share rules across levels.
/// Level1Director can use either inline rules or a shared rule set.
/// </summary>
[CreateAssetMenu(fileName = "BoardingOrderRuleSet", menuName = "Game/Level Director/Boarding Order Rule Set")]
public class BoardingOrderRuleSet : ScriptableObject
{
    [Tooltip("Rules evaluated in order; first match wins")]
    public BoardingOrderRule[] rules = new BoardingOrderRule[0];
}

[Serializable]
public class SceneData
{
    [Tooltip("Name/Identifier for this scene")]
    public string sceneName;

    [Header("Character References")]
    [Tooltip("Array of character GameObjects involved in this scene")]
    public GameObject[] characterReferences;

    [Header("Seat Assignments")]
    [Tooltip("NPCs that need to take seats in this scene")]
    public SeatAssignment[] seatAssignments;

    [Header("Movement Assignments")]
    [Tooltip("NPCs that need to move to specific positions in this scene")]
    public MovementAssignment[] movementAssignments;

    [Tooltip("Force all movements to execute in parallel, ignoring individual waitForPreviousMovement settings")]
    public bool forceParallelMovements = false;

    [Tooltip("Automatically execute the next scene after this one completes")]
    public bool autoExecuteNextScene = false;

    [Tooltip("Delay in seconds before auto-executing the next scene")]
    public float autoExecuteDelay = 0f;

    [Header("Scene Events")]
    [Tooltip("UnityEvents to execute for this scene")]
    public SceneEvent[] sceneEvents;

    [Header("Seat Checks")]
    [Tooltip("Checks to monitor for seat occupancy changes")]
    public SeatCheckData[] seatChecks;
}
