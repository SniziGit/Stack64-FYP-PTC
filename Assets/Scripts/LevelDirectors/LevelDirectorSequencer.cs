using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Internal scene execution engine for LevelDirector. Runs SceneData entries:
/// UnityEvents, NPC seat assignments, and movement assignments.
/// Not a MonoBehaviour - coroutines are hosted by the owning LevelDirector.
/// </summary>
internal class SceneSequenceRunner
{
    private readonly LevelDirector director;
    private readonly MonoBehaviour host;
    private bool isSceneExecuting = false;

    public SceneSequenceRunner(LevelDirector director)
    {
        this.director = director;
        host = director;
    }

    public void PlayFirstScene()
    {
        director.activeSceneIndex = 0;
        host.StartCoroutine(ExecuteSceneCoroutine(director.sceneDataList[director.activeSceneIndex]));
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

        if (director.sceneDataList == null || director.sceneDataList.Count == 0)
        {
            Debug.LogError("Scene data list is empty or null!");
            return;
        }

        if (sceneIndex < 0 || sceneIndex >= director.sceneDataList.Count)
        {
            Debug.LogError($"Invalid scene index: {sceneIndex}. Must be between 0 and {director.sceneDataList.Count - 1}.");
            return;
        }

        director.activeSceneIndex = sceneIndex;
        host.StartCoroutine(ExecuteSceneCoroutine(director.sceneDataList[director.activeSceneIndex]));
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

        if (director.sceneDataList == null || director.sceneDataList.Count == 0)
        {
            Debug.LogError("Scene data list is empty or null!");
            return;
        }

        for (int i = 0; i < director.sceneDataList.Count; i++)
        {
            if (director.sceneDataList[i] != null && director.sceneDataList[i].sceneName == sceneName)
            {
                director.activeSceneIndex = i;
                host.StartCoroutine(ExecuteSceneCoroutine(director.sceneDataList[director.activeSceneIndex]));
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

        if (director.activeSceneIndex < 0 || director.activeSceneIndex >= director.sceneDataList.Count)
        {
            Debug.LogError($"No valid active scene (index: {director.activeSceneIndex}).");
            return;
        }

        host.StartCoroutine(ExecuteSceneCoroutine(director.sceneDataList[director.activeSceneIndex]));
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

        int nextIndex = director.activeSceneIndex + 1;

        if (nextIndex >= director.sceneDataList.Count)
        {
            Debug.LogWarning($"No next scene available (current index: {director.activeSceneIndex}, total scenes: {director.sceneDataList.Count}).");
            return;
        }

        director.activeSceneIndex = nextIndex;
        host.StartCoroutine(ExecuteSceneCoroutine(director.sceneDataList[director.activeSceneIndex]));
    }

    /// <summary>
    /// Execute the previous scene in the data list.
    /// </summary>
    public void ExecutePreviousScene()
    {
        int prevIndex = director.activeSceneIndex - 1;

        if (prevIndex < 0)
        {
            Debug.LogWarning($"No previous scene available (current index: {director.activeSceneIndex}).");
            return;
        }

        director.activeSceneIndex = prevIndex;
        host.StartCoroutine(ExecuteSceneCoroutine(director.sceneDataList[director.activeSceneIndex]));
    }

    /// <summary>
    /// Reset to the first scene and execute it.
    /// </summary>
    public void ExecuteFirstScene()
    {
        if (director.sceneDataList.Count == 0)
        {
            Debug.LogWarning("No scenes available in the data list.");
            return;
        }

        director.activeSceneIndex = 0;
        host.StartCoroutine(ExecuteSceneCoroutine(director.sceneDataList[director.activeSceneIndex]));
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

        Debug.Log($"[LevelDirector] Executing scene: {sceneData.sceneName} (Index: {director.activeSceneIndex})");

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
                    var coroutine = host.StartCoroutine(ExecuteEventCoroutine(sceneEvent));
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

        // Execute seat assignments
        List<Coroutine> seatCoroutines = new List<Coroutine>();
        if (sceneData.seatAssignments != null)
        {
            foreach (SeatAssignment seatAssignment in sceneData.seatAssignments)
            {
                if (seatAssignment != null && seatAssignment.npcCharacter != null && seatAssignment.seatObject != null)
                {
                    Debug.Log($"[LevelDirector] Starting seat assignment for NPC: {seatAssignment.npcCharacter.name}");
                    var coroutine = host.StartCoroutine(SnatchSeatRoutine(seatAssignment));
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
                        movementCoroutine = host.StartCoroutine(MovementRoutine(movementAssignment));
                        movementCoroutines.Add(movementCoroutine);
                    }
                    else
                    {
                        // Execute this movement in parallel
                        Debug.Log($"[LevelDirector] Starting movement assignment in parallel for NPC: {movementAssignment.npcCharacter.name}");
                        movementCoroutine = host.StartCoroutine(MovementRoutine(movementAssignment));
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
                    host.StartCoroutine(ExitSeatRoutine(seatAssignment));
                }
            }
        }

        Debug.Log($"[LevelDirector] Scene '{sceneData.sceneName}' completed.");

        // Auto-execute next scene if enabled
        if (sceneData.autoExecuteNextScene)
        {
            int nextIndex = director.activeSceneIndex + 1;
            if (nextIndex < director.sceneDataList.Count)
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
                Debug.LogWarning($"[LevelDirector] No next scene available for auto-execution (current index: {director.activeSceneIndex})");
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
}
