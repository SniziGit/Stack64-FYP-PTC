using System;
using System.Linq;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine.AI;
using UnityEngine.Events;
using TypewriterDialoguePackage.VisualEditor;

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

public class LevelDirector : MonoBehaviour
{
    [Header("Scene Data")]
    [SerializeField] private List<SceneData> sceneDataList = new List<SceneData>();
    [SerializeField] private int activeSceneIndex = 0;
    [SerializeField] private bool playFirstSceneOnStart = false;

    private bool isSceneExecuting = false;

    [Header("Global References")]
    [SerializeField] private DialogueGraphRunner dialogueGraphRunner;
    [SerializeField] private GameObject Player;

    [Header("Follow on Start")]
    [Tooltip("NPC follow the player from scene start")]
    [SerializeField] private NPC uncleNPC;

    private void Update()
    {
        CheckSeatConditions();
    }

    void Start()
    {
        if (uncleNPC != null)
        {
            uncleNPC.StartFollowingPlayer();
        }
        else
        {
            Debug.LogWarning("LevelDirector: uncle NPC not assigned");
        }

        if (playFirstSceneOnStart && sceneDataList != null && sceneDataList.Count > 0)
        {
            activeSceneIndex = 0;
            StartCoroutine(ExecuteSceneCoroutine(sceneDataList[activeSceneIndex]));
        }
    }

    /// <summary>
    /// Execute a specific scene by index.
    /// </summary>
    public void ExecuteScene(int sceneIndex)
    {
        if (isSceneExecuting)
        {
            Debug.LogWarning($"[LevelDirector] Scene already executing, ignoring request to execute scene {sceneIndex}");
            return;
        }

        if (sceneDataList == null || sceneDataList.Count == 0)
        {
            Debug.LogError("Scene data list is empty or null!");
            return;
        }

        if (sceneIndex < 0 || sceneIndex >= sceneDataList.Count)
        {
            Debug.LogError($"Invalid scene index: {sceneIndex}. Must be between 0 and {sceneDataList.Count - 1}.");
            return;
        }

        activeSceneIndex = sceneIndex;
        StartCoroutine(ExecuteSceneCoroutine(sceneDataList[activeSceneIndex]));
    }

    /// <summary>
    /// Execute a specific scene by name.
    /// </summary>
    public void ExecuteSceneByName(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("Scene name is null or empty!");
            return;
        }

        if (sceneDataList == null || sceneDataList.Count == 0)
        {
            Debug.LogError("Scene data list is empty or null!");
            return;
        }

        for (int i = 0; i < sceneDataList.Count; i++)
        {
            if (sceneDataList[i] != null && sceneDataList[i].sceneName == sceneName)
            {
                activeSceneIndex = i;
                StartCoroutine(ExecuteSceneCoroutine(sceneDataList[activeSceneIndex]));
                return;
            }
        }

        Debug.LogError($"Scene with name '{sceneName}' not found!");
    }

    /// <summary>
    /// Execute the currently active scene.
    /// </summary>
    public void ExecuteActiveScene()
    {
        if (isSceneExecuting)
        {
            Debug.LogWarning($"[LevelDirector] Scene already executing, ignoring ExecuteActiveScene");
            return;
        }

        if (activeSceneIndex < 0 || activeSceneIndex >= sceneDataList.Count)
        {
            Debug.LogError($"No valid active scene (index: {activeSceneIndex}).");
            return;
        }

        StartCoroutine(ExecuteSceneCoroutine(sceneDataList[activeSceneIndex]));
    }

    /// <summary>
    /// Execute the next scene in the data list.
    /// </summary>
    public void ExecuteNextScene()
    {
        if (isSceneExecuting)
        {
            Debug.LogWarning($"[LevelDirector] Scene already executing, ignoring ExecuteNextScene");
            return;
        }

        int nextIndex = activeSceneIndex + 1;

        if (nextIndex >= sceneDataList.Count)
        {
            Debug.LogWarning($"No next scene available (current index: {activeSceneIndex}, total scenes: {sceneDataList.Count}).");
            return;
        }

        activeSceneIndex = nextIndex;
        StartCoroutine(ExecuteSceneCoroutine(sceneDataList[activeSceneIndex]));
    }

    /// <summary>
    /// Execute the previous scene in the data list.
    /// </summary>
    public void ExecutePreviousScene()
    {
        int prevIndex = activeSceneIndex - 1;

        if (prevIndex < 0)
        {
            Debug.LogWarning($"No previous scene available (current index: {activeSceneIndex}).");
            return;
        }

        activeSceneIndex = prevIndex;
        StartCoroutine(ExecuteSceneCoroutine(sceneDataList[activeSceneIndex]));
    }

    /// <summary>
    /// Reset to the first scene and execute it.
    /// </summary>
    public void ExecuteFirstScene()
    {
        if (sceneDataList.Count == 0)
        {
            Debug.LogWarning("No scenes available in the data list.");
            return;
        }

        activeSceneIndex = 0;
        StartCoroutine(ExecuteSceneCoroutine(sceneDataList[activeSceneIndex]));
    }

    /// <summary>
    /// Wrapper method for Unity Events to execute scene by index.
    /// </summary>
    public void ExecuteSceneInt(int sceneIndex)
    {
        ExecuteScene(sceneIndex);
    }

    private IEnumerator ExecuteSceneCoroutine(SceneData sceneData)
    {
        isSceneExecuting = true;

        if (sceneData == null)
        {
            Debug.LogError("Scene data is null!");
            isSceneExecuting = false;
            yield break;
        }

        Debug.Log($"[LevelDirector] Executing scene: {sceneData.sceneName} (Index: {activeSceneIndex})");

        // Reset seat checks for this scene
        if (sceneData.seatChecks != null)
        {
            foreach (SeatCheckData check in sceneData.seatChecks)
            {
                if (check != null)
                {
                    check.hasTriggered = false;
                    check.wasSeated = false;
                    check.wasSeatedInitialized = false;
                }
            }
        }

        // Execute scene events FIRST (immediately when scene starts)
        List<Coroutine> eventCoroutines = new List<Coroutine>();
        if (sceneData.sceneEvents != null && sceneData.sceneEvents.Length > 0)
        {
            Debug.Log($"[LevelDirector] Executing {sceneData.sceneEvents.Length} scene events at scene start");

            for (int i = 0; i < sceneData.sceneEvents.Length; i++)
            {
                var sceneEvent = sceneData.sceneEvents[i];

                if (sceneEvent == null)
                {
                    Debug.LogWarning($"[LevelDirector] Scene event at index {i} is null, skipping");
                    continue;
                }

                if (sceneEvent.waitForPrevious)
                {
                    // Wait for all previous coroutines to complete
                    foreach (var coroutine in eventCoroutines)
                    {
                        yield return coroutine;
                    }
                    eventCoroutines.Clear();

                    // Execute this event sequentially
                    Debug.Log($"[LevelDirector] Executing event {i} sequentially");
                    yield return ExecuteEventCoroutine(sceneEvent);
                }
                else
                {
                    // Execute this event in parallel
                    Debug.Log($"[LevelDirector] Executing event {i} in parallel, sceneEvent is null: {sceneEvent == null}");
                    var coroutine = StartCoroutine(ExecuteEventCoroutine(sceneEvent));
                    eventCoroutines.Add(coroutine);
                    Debug.Log($"[LevelDirector] Event {i} coroutine started: {coroutine != null}");
                }
            }

            // Wait for any remaining parallel coroutines
            Debug.Log($"[LevelDirector] Waiting for {eventCoroutines.Count} parallel events to complete");
            foreach (var coroutine in eventCoroutines)
            {
                yield return coroutine;
            }
            Debug.Log($"[LevelDirector] All scene events completed");
        }
        else
        {
            Debug.Log($"[LevelDirector] No scene events to execute");
        }

        // Activate characters marked for scene start
        if (sceneData.seatAssignments != null)
        {
            foreach (SeatAssignment seatAssignment in sceneData.seatAssignments)
            {
                if (seatAssignment != null && seatAssignment.activateOnSceneStart && seatAssignment.npcCharacter != null)
                {
                    Debug.Log($"[LevelDirector] Activating NPC: {seatAssignment.npcCharacter.name}");
                    seatAssignment.npcCharacter.SetActive(true);
                }
            }
        }

        if (sceneData.movementAssignments != null)
        {
            foreach (MovementAssignment movementAssignment in sceneData.movementAssignments)
            {
                if (movementAssignment != null && movementAssignment.activateOnSceneStart && movementAssignment.npcCharacter != null)
                {
                    Debug.Log($"[LevelDirector] Activating NPC for movement: {movementAssignment.npcCharacter.name}");
                    movementAssignment.npcCharacter.SetActive(true);
                }
            }
        }

        // Execute seat assignments using the old manual logic
        List<Coroutine> seatCoroutines = new List<Coroutine>();
        if (sceneData.seatAssignments != null)
        {
            foreach (SeatAssignment seatAssignment in sceneData.seatAssignments)
            {
                if (seatAssignment != null && seatAssignment.npcCharacter != null && seatAssignment.seatObject != null)
                {
                    Debug.Log($"[LevelDirector] Starting seat assignment for NPC: {seatAssignment.npcCharacter.name}");
                    var coroutine = StartCoroutine(SnatchSeatRoutine(seatAssignment));
                    seatCoroutines.Add(coroutine);
                }
                else if (seatAssignment != null)
                {
                    Debug.LogWarning($"[LevelDirector] Skipping seat assignment - NPC: {seatAssignment.npcCharacter?.name ?? "null"}, Seat: {seatAssignment.seatObject?.name ?? "null"}");
                }
            }
        }

        // Execute movement assignments
        List<Coroutine> movementCoroutines = new List<Coroutine>();
        if (sceneData.movementAssignments != null)
        {
            foreach (MovementAssignment movementAssignment in sceneData.movementAssignments)
            {
                if (movementAssignment != null && movementAssignment.npcCharacter != null)
                {
                    Coroutine movementCoroutine;

                    if (!sceneData.forceParallelMovements && movementAssignment.waitForPreviousMovement)
                    {
                        // Wait for all previous movement coroutines to complete
                        foreach (var prevCoroutine in movementCoroutines)
                        {
                            yield return prevCoroutine;
                        }
                        movementCoroutines.Clear();

                        // Execute this movement sequentially
                        Debug.Log($"[LevelDirector] Starting movement assignment sequentially for NPC: {movementAssignment.npcCharacter.name}");
                        movementCoroutine = StartCoroutine(MovementRoutine(movementAssignment));
                        movementCoroutines.Add(movementCoroutine);
                    }
                    else
                    {
                        // Execute this movement in parallel
                        Debug.Log($"[LevelDirector] Starting movement assignment in parallel for NPC: {movementAssignment.npcCharacter.name}");
                        movementCoroutine = StartCoroutine(MovementRoutine(movementAssignment));
                        movementCoroutines.Add(movementCoroutine);
                    }
                }
                else if (movementAssignment != null)
                {
                    Debug.LogWarning($"[LevelDirector] Skipping movement assignment - NPC: {movementAssignment.npcCharacter?.name ?? "null"}");
                }
            }
        }

        // Wait for all seat assignments to complete
        foreach (var coroutine in seatCoroutines)
        {
            yield return coroutine;
        }

        // Wait for all movement assignments to complete
        foreach (var coroutine in movementCoroutines)
        {
            yield return coroutine;
        }

        Debug.Log($"[LevelDirector] All seat and movement assignments completed for scene: {sceneData.sceneName}");

        // Handle NPCs exiting seats after interaction
        if (sceneData.seatAssignments != null)
        {
            foreach (SeatAssignment seatAssignment in sceneData.seatAssignments)
            {
                if (seatAssignment != null && seatAssignment.exitAfterInteraction && seatAssignment.npcCharacter != null)
                {
                    Debug.Log($"[LevelDirector] NPC exiting seat: {seatAssignment.npcCharacter.name}");
                    StartCoroutine(ExitSeatRoutine(seatAssignment));
                }
            }
        }

        Debug.Log($"[LevelDirector] Scene '{sceneData.sceneName}' completed.");

        // Auto-execute next scene if enabled
        if (sceneData.autoExecuteNextScene)
        {
            int nextIndex = activeSceneIndex + 1;
            if (nextIndex < sceneDataList.Count)
            {
                if (sceneData.autoExecuteDelay > 0)
                {
                    Debug.Log($"[LevelDirector] Waiting {sceneData.autoExecuteDelay} seconds before auto-executing next scene");
                    yield return new WaitForSeconds(sceneData.autoExecuteDelay);
                }

                Debug.Log($"[LevelDirector] Auto-executing next scene (index {nextIndex})");
                isSceneExecuting = false; // Reset to allow next scene to start
                yield return null; // Wait one frame to ensure clean state
                ExecuteNextScene(); // This will increment activeSceneIndex and start the next scene
                yield break; // Exit this coroutine without setting isSceneExecuting to false again
            }
            else
            {
                Debug.LogWarning($"[LevelDirector] No next scene available for auto-execution (current index: {activeSceneIndex})");
            }
        }

        isSceneExecuting = false;
    }

    private IEnumerator ExecuteEventCoroutine(SceneEvent sceneEvent)
    {
        if (sceneEvent == null)
        {
            Debug.LogWarning("[LevelDirector] SceneEvent is null in ExecuteEventCoroutine");
            yield break;
        }

        Debug.Log($"[LevelDirector] Executing UnityEvent with {sceneEvent.onExecute.GetPersistentEventCount()} listeners");

        // Invoke the UnityEvent
        sceneEvent.onExecute.Invoke();

        Debug.Log($"[LevelDirector] UnityEvent invoked");

        // Small delay to allow the method to execute
        yield return new WaitForSeconds(0.1f);

        // Wait for completion time
        yield return new WaitForSeconds(sceneEvent.completionWait);

        Debug.Log($"[LevelDirector] Event coroutine completed");
    }

    private IEnumerator SnatchSeatRoutine(SeatAssignment seatAssignment)
    {
        if (seatAssignment == null)
        {
            Debug.LogWarning("[LevelDirector] SeatAssignment is null");
            yield break;
        }

        if (seatAssignment.npcCharacter == null)
        {
            Debug.LogWarning("[LevelDirector] NPC character is null in SeatAssignment");
            yield break;
        }

        if (seatAssignment.seatObject == null)
        {
            Debug.LogWarning("[LevelDirector] Seat object is null in SeatAssignment");
            yield break;
        }

        GameObject npc = seatAssignment.npcCharacter;
        GameObject seat = seatAssignment.seatObject;
        Vector3 offset = seatAssignment.seatOffset;

        Vector3 targetPosition = GetSeatSnapPosition(seat) + offset;
        NavMeshAgent agent = npc.GetComponent<NavMeshAgent>();

        Debug.Log($"[LevelDirector] NPC '{npc.name}' pathfinding to seat at {targetPosition}");

        // Wait for a freshly-activated agent to register on the NavMesh
        float navmeshWait = 0f;
        while (agent != null && agent.enabled && !agent.isOnNavMesh && navmeshWait < 1f)
        {
            navmeshWait += Time.deltaTime;
            yield return null;
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.SetDestination(targetPosition);

            while (agent.pathPending || agent.remainingDistance > 0.25f)
            {
                yield return null;
            }

            agent.ResetPath();
            Debug.Log($"[LevelDirector] NPC '{npc.name}' arrived at seat");
        }

        // Position at the seat position with offset
        npc.transform.position = targetPosition;

        // Keep Y 90 rotation
        npc.transform.rotation = Quaternion.Euler(0, 90, 0);

        // Reset scale to original
        npc.transform.localScale = new Vector3(0.3636f, 0.3636f, 0.3636f);

        // Disable the agent since it's now seated
        if (agent != null)
            agent.enabled = false;

        // Disable Rigidbody gravity if present
        Rigidbody rb = npc.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
        }

        // Disable CharacterController if present
        CharacterController cc = npc.GetComponent<CharacterController>();
        if (cc != null)
        {
            cc.enabled = false;
        }

        Debug.Log($"[LevelDirector] NPC '{npc.name}' successfully seated on '{seat.name}'");
    }

    private IEnumerator ExitSeatRoutine(SeatAssignment seatAssignment)
    {
        if (seatAssignment == null)
        {
            Debug.LogWarning("[LevelDirector] SeatAssignment is null");
            yield break;
        }

        if (seatAssignment.npcCharacter == null)
        {
            Debug.LogWarning("[LevelDirector] NPC character is null in SeatAssignment");
            yield break;
        }

        if (seatAssignment.seatObject == null)
        {
            Debug.LogWarning("[LevelDirector] Seat object is null in SeatAssignment");
            yield break;
        }

        GameObject npc = seatAssignment.npcCharacter;
        GameObject seat = seatAssignment.seatObject;

        // Re-enable physics components
        NavMeshAgent agent = npc.GetComponent<NavMeshAgent>();
        Rigidbody rb = npc.GetComponent<Rigidbody>();
        CharacterController cc = npc.GetComponent<CharacterController>();

        if (agent != null)
            agent.enabled = true;

        if (rb != null)
            rb.isKinematic = false;

        if (cc != null)
            cc.enabled = true;

        // Unparent from seat
        npc.transform.SetParent(null, worldPositionStays: true);

        // Reset scale to original
        npc.transform.localScale = new Vector3(0.3636f, 0.3636f, 0.3636f);

        Debug.Log($"[LevelDirector] NPC '{npc.name}' exited seat '{seat.name}'");

        yield return null;
    }

    private IEnumerator MovementRoutine(MovementAssignment movementAssignment)
    {
        if (movementAssignment == null)
        {
            Debug.LogWarning("[LevelDirector] MovementAssignment is null");
            yield break;
        }

        if (movementAssignment.npcCharacter == null)
        {
            Debug.LogWarning("[LevelDirector] NPC character is null in MovementAssignment");
            yield break;
        }

        if (movementAssignment.targetTransform == null)
        {
            Debug.LogWarning("[LevelDirector] Target Transform is null in MovementAssignment");
            yield break;
        }

        GameObject npc = movementAssignment.npcCharacter;
        Vector3 targetPos = movementAssignment.targetTransform.position;

        // Preserve Y axis if not overriding
        if (!movementAssignment.overrideY)
        {
            targetPos.y = npc.transform.position.y;
        }

        // Snap to position if enabled
        if (movementAssignment.snapToPosition)
        {
            Debug.Log($"[LevelDirector] NPC '{npc.name}' snapping to {movementAssignment.targetTransform.name} at {targetPos}");
            npc.transform.position = targetPos;

            // Set target rotation if specified
            if (movementAssignment.targetRotation != Vector3.zero)
            {
                npc.transform.rotation = Quaternion.Euler(movementAssignment.targetRotation);
                Debug.Log($"[LevelDirector] NPC '{npc.name}' rotation set to {movementAssignment.targetRotation}");
            }

            Debug.Log($"[LevelDirector] NPC '{npc.name}' snap completed");
            yield break;
        }

        Debug.Log($"[LevelDirector] NPC '{npc.name}' moving to {movementAssignment.targetTransform.name} at {targetPos} (Y override: {movementAssignment.overrideY})");

        // Use NavMesh if available and enabled
        if (movementAssignment.useNavMesh)
        {
            NavMeshAgent agent = npc.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled)
            {
                // Wait for NavMesh registration
                float navmeshWait = 0f;
                while (!agent.isOnNavMesh && navmeshWait < 1f)
                {
                    navmeshWait += Time.deltaTime;
                    yield return null;
                }

                if (agent.isOnNavMesh)
                {
                    agent.SetDestination(targetPos);

                    while (agent.pathPending || agent.remainingDistance > movementAssignment.arrivalDistance)
                    {
                        yield return null;
                    }

                    agent.ResetPath();
                    Debug.Log($"[LevelDirector] NPC '{npc.name}' arrived at target (NavMesh)");
                }
                else
                {
                    Debug.LogWarning($"[LevelDirector] NPC '{npc.name}' could not register on NavMesh, falling back to direct movement");
                    yield return DirectMovementRoutine(npc, targetPos, movementAssignment);
                }
            }
            else
            {
                Debug.LogWarning($"[LevelDirector] NPC '{npc.name}' has no NavMeshAgent, using direct movement");
                yield return DirectMovementRoutine(npc, targetPos, movementAssignment);
            }
        }
        else
        {
            // Direct movement (no NavMesh)
            yield return DirectMovementRoutine(npc, targetPos, movementAssignment);
        }

        // Set target rotation if specified
        if (movementAssignment.targetRotation != Vector3.zero)
        {
            npc.transform.rotation = Quaternion.Euler(movementAssignment.targetRotation);
            Debug.Log($"[LevelDirector] NPC '{npc.name}' rotation set to {movementAssignment.targetRotation}");
        }

        Debug.Log($"[LevelDirector] NPC '{npc.name}' movement completed");
    }

    private IEnumerator DirectMovementRoutine(GameObject npc, Vector3 targetPos, MovementAssignment movementAssignment)
    {
        float moveSpeed = 3f; // Default speed for direct movement
        float startTime = Time.time;
        float timeout = 2f; // Timeout after 2 seconds

        while (Vector3.Distance(npc.transform.position, targetPos) > movementAssignment.arrivalDistance)
        {
            if (Time.time - startTime > timeout)
            {
                Debug.LogWarning($"[LevelDirector] Direct movement timeout for NPC '{npc.name}' to {targetPos}");
                break;
            }

            Vector3 direction = (targetPos - npc.transform.position).normalized;
            npc.transform.position += direction * moveSpeed * Time.deltaTime;
            yield return null;
        }

        npc.transform.position = targetPos;
        Debug.Log($"[LevelDirector] Direct movement completed for NPC '{npc.name}'");
    }

    /// <summary>
    /// Seat snap position: the center of the BoxCollider in world space.
    /// </summary>
    private Vector3 GetSeatSnapPosition(GameObject seat)
    {
        Vector3 position = seat.transform.position;

        BoxCollider collider = seat.GetComponent<BoxCollider>();
        if (collider != null)
        {
            position = seat.transform.TransformPoint(collider.center);
        }

        return position;
    }

    #region Public Utility Methods

    public void AddSceneData(SceneData sceneData)
    {
        sceneDataList.Add(sceneData);
    }

    public void RemoveSceneData(int index)
    {
        if (index >= 0 && index < sceneDataList.Count)
        {
            sceneDataList.RemoveAt(index);
        }
    }

    public void ClearSceneData()
    {
        sceneDataList.Clear();
    }

    public SceneData GetSceneData(int index)
    {
        if (index >= 0 && index < sceneDataList.Count)
        {
            return sceneDataList[index];
        }
        return null;
    }

    public int SceneCount => sceneDataList.Count;
    public int ActiveSceneIndex => activeSceneIndex;

    #endregion

    #region Seat Check System

    /// <summary>
    /// Checks all seat conditions for the active scene and triggers UnityEvents when conditions are met.
    /// </summary>
    private void CheckSeatConditions()
    {
        if (sceneDataList == null || sceneDataList.Count == 0)
            return;

        // Check all scenes for seat checks (allows checks to work even before scene execution)
        foreach (SceneData sceneData in sceneDataList)
        {
            if (sceneData?.seatChecks == null)
                continue;

            foreach (SeatCheckData check in sceneData.seatChecks)
            {
                if (check == null)
                    continue;

                // Skip if already triggered and triggerOnce is enabled
                if (check.triggerOnce && check.hasTriggered)
                    continue;

                bool isCurrentlySeated = IsCharacterSeated(check);

                // Initialize wasSeated on first check to prevent false triggers
                if (!check.wasSeatedInitialized)
                {
                    check.wasSeated = isCurrentlySeated;
                    check.wasSeatedInitialized = true;
                    continue; // Skip triggering on initialization
                }

                bool wasSeated = check.wasSeated;
                check.wasSeated = isCurrentlySeated;

                // Debug logging for player seat checks
                if (check.trigger == SeatCheckTrigger.PlayerSits || check.trigger == SeatCheckTrigger.PlayerStands)
                {
                    if (isCurrentlySeated != wasSeated)
                    {
                        Debug.Log($"[LevelDirector] Seat state changed for '{check.description}': wasSeated={wasSeated}, isCurrentlySeated={isCurrentlySeated}");
                    }
                }

                // Detect state changes
                if (!wasSeated && isCurrentlySeated)
                {
                    // Character just sat down
                    HandleCharacterSat(check);
                }
                else if (wasSeated && !isCurrentlySeated)
                {
                    // Character just stood up
                    HandleCharacterStood(check);
                }
            }
        }
    }

    /// <summary>
    /// Determines if the character specified in the check is currently seated.
    /// </summary>
    private bool IsCharacterSeated(SeatCheckData check)
    {
        GameObject characterToCheck = null;

        switch (check.trigger)
        {
            case SeatCheckTrigger.PlayerSits:
            case SeatCheckTrigger.PlayerStands:
                // Use serialized Player field, but fall back to tag search if null
                characterToCheck = Player;
                if (characterToCheck == null)
                    characterToCheck = GameObject.FindGameObjectWithTag("Player");
                break;

            case SeatCheckTrigger.SpecificCharacterSits:
            case SeatCheckTrigger.SpecificCharacterStands:
                characterToCheck = check.character;
                break;

            case SeatCheckTrigger.AnyCharacterSits:
            case SeatCheckTrigger.AnyCharacterStands:
                // For "any" checks, we need to check all characters in the scene
                return IsAnyCharacterSeated(check.seatObject);
        }

        if (characterToCheck == null)
            return false;

        return IsSpecificCharacterSeated(characterToCheck, check.seatObject);
    }

    /// <summary>
    /// Checks if any character is seated on the specified seat (or any seat if seatObject is null).
    /// </summary>
    private bool IsAnyCharacterSeated(GameObject seatObject)
    {
        SeatManager seatManager = SeatManager.Instance;
        if (seatManager == null)
            return false;

        foreach (SeatManager.Seat seat in seatManager.Seats)
        {
            if (seat == null || !seat.IsOccupied)
                continue;

            // If specific seat object is provided, only check that seat
            if (seatObject != null)
            {
                SitInteraction bench = seat.Bench;
                if (bench == null)
                    continue;

                // Check if this seat belongs to the specified seat object
                Transform seatTransform = bench.GetSeatPosition(seat.SeatIndex);
                if (seatTransform != null && seatTransform.gameObject == seatObject)
                {
                    return true;
                }
            }
            else
            {
                // No specific seat - any occupied seat counts
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Checks if a specific character is seated on the specified seat (or any seat if seatObject is null).
    /// </summary>
    private bool IsSpecificCharacterSeated(GameObject character, GameObject seatObject)
    {
        if (character == null)
        {
            Debug.LogWarning("[LevelDirector] IsSpecificCharacterSeated: character is null");
            return false;
        }

        SeatManager seatManager = SeatManager.Instance;
        if (seatManager == null)
        {
            Debug.LogWarning("[LevelDirector] IsSpecificCharacterSeated: SeatManager.Instance is null");
            return false;
        }

        foreach (SeatManager.Seat seat in seatManager.Seats)
        {
            if (seat == null || seat.Occupant != character)
                continue;

            // If specific seat object is provided, verify it's the correct seat
            if (seatObject != null)
            {
                SitInteraction bench = seat.Bench;
                if (bench == null)
                    continue;

                Transform seatTransform = bench.GetSeatPosition(seat.SeatIndex);
                if (seatTransform != null && seatTransform.gameObject == seatObject)
                {
                    return true;
                }
            }
            else
            {
                // No specific seat - character is seated on any seat
                Debug.Log($"[LevelDirector] Character '{character.name}' is seated on seat index {seat.SeatIndex}");
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Handles when a character sits down.
    /// </summary>
    private void HandleCharacterSat(SeatCheckData check)
    {
        if (check == null)
            return;

        // Check if this trigger type matches
        bool shouldTrigger = false;
        switch (check.trigger)
        {
            case SeatCheckTrigger.PlayerSits:
            case SeatCheckTrigger.AnyCharacterSits:
                shouldTrigger = true;
                break;
            case SeatCheckTrigger.SpecificCharacterSits:
                shouldTrigger = check.character != null;
                break;
        }

        if (!shouldTrigger)
            return;

        Debug.Log($"[LevelDirector] Seat check triggered: {check.description}");
        check.hasTriggered = true;

        // Invoke UnityEvent
        check.onSeated?.Invoke();

        // Handle scene transitions
        HandleSceneTransition(check);
    }

    /// <summary>
    /// Handles when a character stands up.
    /// </summary>
    private void HandleCharacterStood(SeatCheckData check)
    {
        if (check == null)
            return;

        // Check if this trigger type matches
        bool shouldTrigger = false;
        switch (check.trigger)
        {
            case SeatCheckTrigger.PlayerStands:
            case SeatCheckTrigger.AnyCharacterStands:
                shouldTrigger = true;
                break;
            case SeatCheckTrigger.SpecificCharacterStands:
                shouldTrigger = check.character != null;
                break;
        }

        if (!shouldTrigger)
            return;

        Debug.Log($"[LevelDirector] Seat check triggered (stand): {check.description}");

        // Invoke UnityEvent
        check.onVacated?.Invoke();

        // Note: We don't set hasTriggered for stand events as they can happen multiple times
        // unless triggerOnce is explicitly set
        if (check.triggerOnce)
        {
            check.hasTriggered = true;
        }
    }

    /// <summary>
    /// Handles scene transitions after a seat check is satisfied.
    /// </summary>
    private void HandleSceneTransition(SeatCheckData check)
    {
        if (check == null)
            return;

        if (check.transitionDelay > 0)
        {
            StartCoroutine(DelayedSceneTransition(check));
        }
        else
        {
            ExecuteTransition(check);
        }
    }

    private IEnumerator DelayedSceneTransition(SeatCheckData check)
    {
        yield return new WaitForSeconds(check.transitionDelay);
        ExecuteTransition(check);
    }

    private void ExecuteTransition(SeatCheckData check)
    {
        if (check.executeNextSceneOnComplete)
        {
            Debug.Log($"[LevelDirector] Executing next scene after seat check: {check.description}");
            ExecuteNextScene();
        }
    }

    /// <summary>
    /// Resets all seat check states (useful for scene reloads or debugging).
    /// </summary>
    public void ResetSeatChecks()
    {
        if (sceneDataList == null)
            return;

        foreach (SceneData sceneData in sceneDataList)
        {
            if (sceneData?.seatChecks == null)
                continue;

            foreach (SeatCheckData check in sceneData.seatChecks)
            {
                if (check != null)
                {
                    check.hasTriggered = false;
                    check.wasSeated = false;
                    check.wasSeatedInitialized = false;
                }
            }
        }

        Debug.Log("[LevelDirector] All seat checks reset");
    }

    #endregion
}
