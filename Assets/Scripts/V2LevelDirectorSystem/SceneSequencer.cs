using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using LevelDirectorSystem;
using TypewriterDialoguePackage.VisualEditor;

/// <summary>
/// Core sequencer for executing SceneDataSO scenes.
///
/// ARCHITECTURE:
/// - SceneSequencer: Main execution engine, handles scene flow and coordination
/// - NPCMovementController: Handles NPC movement (NavMesh and direct)
/// - SeatManagerBridge: Handles seat assignment and physics management
/// - LevelDirectorConfig: Centralized configuration for all system settings
/// - SceneDataSO: Data container for scene information (ScriptableObject)
///
/// USAGE:
/// 1. Add SceneSequencer to a GameObject
/// 2. Configure scene data list with SceneDataSO assets
/// 3. Add required components (NPCMovementController, SeatManagerBridge)
/// 4. Call ExecuteScene() methods to trigger scenes
///
/// The system supports:
/// - Sequential and parallel event execution
/// - Conditional branching based on game state
/// - Seat assignments with pathfinding
/// - Movement assignments with NavMesh/direct options
/// - Auto-execution of next scenes
/// </summary>
public class SceneSequencer : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private LevelDirectorConfig config;

    [Header("References")]
    [SerializeField] private DialogueGraphRunner dialogueGraphRunner;
    [SerializeField] private GameObject player;

    [Header("Components")]
    [SerializeField] private NPCMovementController movementController;
    [SerializeField] private SeatManagerBridge seatManagerBridge;

    [Header("Scene Data")]
    [SerializeField] private List<SceneDataSO> sceneDataList = new List<SceneDataSO>();
    [SerializeField] private int activeSceneIndex = 0;
    [SerializeField] private bool playFirstSceneOnStart = false;

    private bool isSceneExecuting = false;

    public event System.Action<SceneDataSO> OnSceneStarted;
    public event System.Action<SceneDataSO> OnSceneCompleted;
    public event System.Action<SceneDataSO> OnSceneBranch;

    private void Awake()
    {
        // Load default config if not assigned
        if (config == null)
        {
            config = Resources.Load<LevelDirectorConfig>("LevelDirectorConfig");
        }

        // Get components if not assigned
        if (movementController == null)
            movementController = GetComponent<NPCMovementController>();
        if (seatManagerBridge == null)
            seatManagerBridge = GetComponent<SeatManagerBridge>();
    }

    void Start()
    {
        if (playFirstSceneOnStart && sceneDataList != null && sceneDataList.Count > 0)
        {
            activeSceneIndex = 0;
            ExecuteScene(sceneDataList[activeSceneIndex]);
        }
    }

    /// <summary>
    /// Execute a specific scene by index.
    /// </summary>
    public void ExecuteScene(int sceneIndex)
    {
        if (isSceneExecuting)
        {
            Debug.LogWarning($"[SceneSequencer] Scene already executing, ignoring request to execute scene {sceneIndex}");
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
        ExecuteScene(sceneDataList[activeSceneIndex]);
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
                ExecuteScene(sceneDataList[activeSceneIndex]);
                return;
            }
        }

        Debug.LogError($"Scene with name '{sceneName}' not found!");
    }

    /// <summary>
    /// Execute a SceneDataSO directly.
    /// </summary>
    public void ExecuteScene(SceneDataSO sceneData)
    {
        if (isSceneExecuting)
        {
            Debug.LogWarning($"[SceneSequencer] Scene already executing, ignoring request");
            return;
        }

        if (sceneData == null)
        {
            Debug.LogError("Scene data is null!");
            return;
        }

        StartCoroutine(ExecuteSceneCoroutine(sceneData));
    }

    /// <summary>
    /// Execute the currently active scene.
    /// </summary>
    public void ExecuteActiveScene()
    {
        if (isSceneExecuting)
        {
            Debug.LogWarning($"[SceneSequencer] Scene already executing, ignoring ExecuteActiveScene");
            return;
        }

        if (activeSceneIndex < 0 || activeSceneIndex >= sceneDataList.Count)
        {
            Debug.LogError($"No valid active scene (index: {activeSceneIndex}).");
            return;
        }

        ExecuteScene(sceneDataList[activeSceneIndex]);
    }

    /// <summary>
    /// Execute the next scene in the data list.
    /// </summary>
    public void ExecuteNextScene()
    {
        if (isSceneExecuting)
        {
            Debug.LogWarning($"[SceneSequencer] Scene already executing, ignoring ExecuteNextScene");
            return;
        }

        int nextIndex = activeSceneIndex + 1;

        if (nextIndex >= sceneDataList.Count)
        {
            Debug.LogWarning($"No next scene available (current index: {activeSceneIndex}, total scenes: {sceneDataList.Count}).");
            return;
        }

        activeSceneIndex = nextIndex;
        ExecuteScene(sceneDataList[activeSceneIndex]);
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
        ExecuteScene(sceneDataList[activeSceneIndex]);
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
        ExecuteScene(sceneDataList[activeSceneIndex]);
    }

    /// <summary>
    /// Wrapper method for Unity Events to execute scene by index.
    /// </summary>
    public void ExecuteSceneInt(int sceneIndex)
    {
        ExecuteScene(sceneIndex);
    }

    private IEnumerator ExecuteSceneCoroutine(SceneDataSO sceneData)
    {
        isSceneExecuting = true;
        OnSceneStarted?.Invoke(sceneData);

        if (config != null && config.logExecutionSteps)
            Debug.Log($"[SceneSequencer] Executing scene: {sceneData.sceneName} (Index: {activeSceneIndex})");

        // Reset seat checks for this scene
        if (sceneData.seatChecks != null)
        {
            foreach (var check in sceneData.seatChecks)
            {
                if (check is SeatCheckData seatCheck)
                {
                    seatCheck.ResetRuntimeState();
                }
            }
        }

        // Execute scene events FIRST (immediately when scene starts)
        List<Coroutine> eventCoroutines = new List<Coroutine>();
        if (sceneData.sceneEvents != null && sceneData.sceneEvents.Length > 0)
        {
            if (config != null && config.logExecutionSteps)
                Debug.Log($"[SceneSequencer] Executing {sceneData.sceneEvents.Length} scene events at scene start");

            for (int i = 0; i < sceneData.sceneEvents.Length; i++)
            {
                var sceneEvent = sceneData.sceneEvents[i];

                if (sceneEvent == null)
                {
                    Debug.LogWarning($"[SceneSequencer] Scene event at index {i} is null, skipping");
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
                    if (config != null && config.logExecutionSteps)
                        Debug.Log($"[SceneSequencer] Executing event {i} sequentially");
                    yield return ExecuteEventCoroutine(sceneEvent);
                }
                else
                {
                    // Execute this event in parallel
                    if (config != null && config.logExecutionSteps)
                        Debug.Log($"[SceneSequencer] Executing event {i} in parallel");
                    var coroutine = StartCoroutine(ExecuteEventCoroutine(sceneEvent));
                    eventCoroutines.Add(coroutine);
                }
            }

            // Wait for any remaining parallel coroutines
            if (config != null && config.logExecutionSteps)
                Debug.Log($"[SceneSequencer] Waiting for {eventCoroutines.Count} parallel events to complete");
            foreach (var coroutine in eventCoroutines)
            {
                yield return coroutine;
            }
            if (config != null && config.logExecutionSteps)
                Debug.Log($"[SceneSequencer] All scene events completed");
        }

        // Activate characters marked for scene start
        if (sceneData.seatAssignments != null)
        {
            foreach (SeatAssignmentData seatAssignment in sceneData.seatAssignments)
            {
                if (seatAssignment != null && seatAssignment.activateOnSceneStart && seatAssignment.npcCharacter != null)
                {
                    if (config != null && config.logExecutionSteps)
                        Debug.Log($"[SceneSequencer] Activating NPC: {seatAssignment.npcCharacter.name}");
                    seatAssignment.npcCharacter.SetActive(true);
                }
            }
        }

        if (sceneData.movementAssignments != null)
        {
            foreach (MovementAssignmentData movementAssignment in sceneData.movementAssignments)
            {
                if (movementAssignment != null && movementAssignment.activateOnSceneStart && movementAssignment.npcCharacter != null)
                {
                    if (config != null && config.logExecutionSteps)
                        Debug.Log($"[SceneSequencer] Activating NPC for movement: {movementAssignment.npcCharacter.name}");
                    movementAssignment.npcCharacter.SetActive(true);
                }
            }
        }

        // Execute seat assignments
        List<Coroutine> seatCoroutines = new List<Coroutine>();
        if (seatManagerBridge != null && sceneData.seatAssignments != null)
        {
            foreach (SeatAssignmentData seatAssignment in sceneData.seatAssignments)
            {
                if (seatAssignment != null && seatAssignment.npcCharacter != null && seatAssignment.seatObject != null)
                {
                    if (config != null && config.logExecutionSteps)
                        Debug.Log($"[SceneSequencer] Starting seat assignment for NPC: {seatAssignment.npcCharacter.name}");
                    var coroutine = StartCoroutine(seatManagerBridge.AssignToSeat(seatAssignment));
                    seatCoroutines.Add(coroutine);
                }
            }
        }

        // Execute movement assignments
        List<Coroutine> movementCoroutines = new List<Coroutine>();
        if (movementController != null && sceneData.movementAssignments != null)
        {
            foreach (MovementAssignmentData movementAssignment in sceneData.movementAssignments)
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
                        if (config != null && config.logExecutionSteps)
                            Debug.Log($"[SceneSequencer] Starting movement assignment sequentially for NPC: {movementAssignment.npcCharacter.name}");
                        movementCoroutine = StartCoroutine(movementController.MoveToPosition(movementAssignment));
                        movementCoroutines.Add(movementCoroutine);
                    }
                    else
                    {
                        // Execute this movement in parallel
                        if (config != null && config.logExecutionSteps)
                            Debug.Log($"[SceneSequencer] Starting movement assignment in parallel for NPC: {movementAssignment.npcCharacter.name}");
                        movementCoroutine = StartCoroutine(movementController.MoveToPosition(movementAssignment));
                        movementCoroutines.Add(movementCoroutine);
                    }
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

        if (config != null && config.logExecutionSteps)
            Debug.Log($"[SceneSequencer] All seat and movement assignments completed for scene: {sceneData.sceneName}");

        // Handle NPCs exiting seats after interaction
        if (seatManagerBridge != null && sceneData.seatAssignments != null)
        {
            foreach (SeatAssignmentData seatAssignment in sceneData.seatAssignments)
            {
                if (seatAssignment != null && seatAssignment.exitAfterInteraction && seatAssignment.npcCharacter != null)
                {
                    if (config != null && config.logExecutionSteps)
                        Debug.Log($"[SceneSequencer] NPC exiting seat: {seatAssignment.npcCharacter.name}");
                    StartCoroutine(seatManagerBridge.ExitSeat(seatAssignment));
                }
            }
        }

        if (config != null && config.logExecutionSteps)
            Debug.Log($"[SceneSequencer] Scene '{sceneData.sceneName}' completed.");

        OnSceneCompleted?.Invoke(sceneData);

        // Check for branching
        SceneBranch branch = sceneData.GetFirstValidBranch();
        if (branch != null)
        {
            if (config != null && config.logExecutionSteps)
                Debug.Log($"[SceneSequencer] Branching to: {branch.branchName}");

            OnSceneBranch?.Invoke(sceneData);

            if (branch.targetScene != null)
            {
                isSceneExecuting = false;
                yield return null;
                ExecuteScene(branch.targetScene);
                yield break;
            }
        }

        // Auto-execute next scene if enabled
        if (sceneData.autoExecuteNext)
        {
            int nextIndex = activeSceneIndex + 1;
            if (nextIndex < sceneDataList.Count)
            {
                float delay = sceneData.autoExecuteDelay > 0 ? sceneData.autoExecuteDelay :
                    (config != null ? config.defaultAutoExecuteDelay : 0f);

                if (delay > 0)
                {
                    if (config != null && config.logExecutionSteps)
                        Debug.Log($"[SceneSequencer] Waiting {delay} seconds before auto-executing next scene");
                    yield return new WaitForSeconds(delay);
                }

                if (config != null && config.logExecutionSteps)
                    Debug.Log($"[SceneSequencer] Auto-executing next scene (index {nextIndex})");
                isSceneExecuting = false;
                yield return null;
                ExecuteNextScene();
                yield break;
            }
            else
            {
                Debug.LogWarning($"[SceneSequencer] No next scene available for auto-execution (current index: {activeSceneIndex})");
            }
        }

        isSceneExecuting = false;
    }

    private IEnumerator ExecuteEventCoroutine(SceneEventData sceneEvent)
    {
        if (sceneEvent == null)
        {
            Debug.LogWarning("[SceneSequencer] SceneEvent is null in ExecuteEventCoroutine");
            yield break;
        }

        if (config != null && config.logExecutionSteps)
            Debug.Log($"[SceneSequencer] Executing UnityEvent with {sceneEvent.onExecute.GetPersistentEventCount()} listeners");

        // Invoke the UnityEvent
        sceneEvent.onExecute.Invoke();

        if (config != null && config.logExecutionSteps)
            Debug.Log($"[SceneSequencer] UnityEvent invoked");

        // Small delay to allow the method to execute
        float waitTime = sceneEvent.completionWait > 0 ? sceneEvent.completionWait :
            (config != null ? config.eventCompletionWait : 0.1f);
        yield return new WaitForSeconds(waitTime);

        if (config != null && config.logExecutionSteps)
            Debug.Log($"[SceneSequencer] Event coroutine completed");
    }

    #region Configuration Methods

    public void SetConfig(LevelDirectorConfig newConfig)
    {
        config = newConfig;
    }

    public void SetPlayer(GameObject newPlayer)
    {
        player = newPlayer;
    }

    #endregion

    #region Public Utility Methods

    public void AddSceneData(SceneDataSO sceneData)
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

    public SceneDataSO GetSceneData(int index)
    {
        if (index >= 0 && index < sceneDataList.Count)
        {
            return sceneDataList[index];
        }
        return null;
    }

    public int SceneCount => sceneDataList.Count;
    public int ActiveSceneIndex => activeSceneIndex;
    public bool IsSceneExecuting => isSceneExecuting;

    #endregion

    #region Editor Debug Methods

#if UNITY_EDITOR
    /// <summary>
    /// Test the currently active scene from the inspector.
    /// </summary>
    [ContextMenu("Test Active Scene")]
    private void TestActiveScene()
    {
        if (Application.isPlaying)
        {
            ExecuteActiveScene();
        }
        else
        {
            Debug.LogWarning("[SceneSequencer] Test Scene only works in Play Mode");
        }
    }

    /// <summary>
    /// Validate scene data configuration.
    /// </summary>
    [ContextMenu("Validate Scene Data")]
    private void ValidateSceneData()
    {
        if (sceneDataList == null || sceneDataList.Count == 0)
        {
            Debug.Log("[SceneSequencer] No scene data to validate");
            return;
        }

        int errorCount = 0;
        int warningCount = 0;

        for (int i = 0; i < sceneDataList.Count; i++)
        {
            SceneDataSO scene = sceneDataList[i];
            if (scene == null)
            {
                Debug.LogError($"[SceneSequencer] Scene at index {i} is null");
                errorCount++;
                continue;
            }

            if (string.IsNullOrEmpty(scene.sceneName))
            {
                Debug.LogWarning($"[SceneSequencer] Scene at index {i} has no name");
                warningCount++;
            }

            // Validate seat assignments
            if (scene.seatAssignments != null)
            {
                for (int j = 0; j < scene.seatAssignments.Length; j++)
                {
                    var assignment = scene.seatAssignments[j];
                    if (assignment == null)
                    {
                        Debug.LogWarning($"[SceneSequencer] Scene '{scene.sceneName}': Seat assignment at index {j} is null");
                        warningCount++;
                        continue;
                    }

                    if (assignment.npcCharacter == null)
                    {
                        Debug.LogWarning($"[SceneSequencer] Scene '{scene.sceneName}': Seat assignment at index {j} has no NPC character");
                        warningCount++;
                    }

                    if (assignment.seatObject == null)
                    {
                        Debug.LogWarning($"[SceneSequencer] Scene '{scene.sceneName}': Seat assignment at index {j} has no seat object");
                        warningCount++;
                    }
                }
            }

            // Validate movement assignments
            if (scene.movementAssignments != null)
            {
                for (int j = 0; j < scene.movementAssignments.Length; j++)
                {
                    var assignment = scene.movementAssignments[j];
                    if (assignment == null)
                    {
                        Debug.LogWarning($"[SceneSequencer] Scene '{scene.sceneName}': Movement assignment at index {j} is null");
                        warningCount++;
                        continue;
                    }

                    if (assignment.npcCharacter == null)
                    {
                        Debug.LogWarning($"[SceneSequencer] Scene '{scene.sceneName}': Movement assignment at index {j} has no NPC character");
                        warningCount++;
                    }

                    if (assignment.targetTransform == null)
                    {
                        Debug.LogWarning($"[SceneSequencer] Scene '{scene.sceneName}': Movement assignment at index {j} has no target transform");
                        warningCount++;
                    }
                    else if (assignment.useNavMesh)
                    {
                        // Check if NPC has NavMeshAgent
                        if (assignment.npcCharacter != null)
                        {
                            var agent = assignment.npcCharacter.GetComponent<UnityEngine.AI.NavMeshAgent>();
                            if (agent == null)
                            {
                                Debug.LogWarning($"[SceneSequencer] Scene '{scene.sceneName}': Movement assignment at index {j} uses NavMesh but NPC '{assignment.npcCharacter.name}' has no NavMeshAgent");
                                warningCount++;
                            }
                        }
                    }
                }
            }

            // Validate branches
            if (scene.branches != null)
            {
                for (int j = 0; j < scene.branches.Length; j++)
                {
                    var branch = scene.branches[j];
                    if (branch == null)
                    {
                        Debug.LogWarning($"[SceneSequencer] Scene '{scene.sceneName}': Branch at index {j} is null");
                        warningCount++;
                        continue;
                    }

                    if (branch.targetScene == null)
                    {
                        Debug.LogWarning($"[SceneSequencer] Scene '{scene.sceneName}': Branch '{branch.branchName}' has no target scene");
                        warningCount++;
                    }
                }
            }
        }

        Debug.Log($"[SceneSequencer] Validation complete: {errorCount} errors, {warningCount} warnings");
    }

    /// <summary>
    /// Log all scene names and indices for quick reference.
    /// </summary>
    [ContextMenu("Log Scene List")]
    private void LogSceneList()
    {
        if (sceneDataList == null || sceneDataList.Count == 0)
        {
            Debug.Log("[SceneSequencer] No scenes configured");
            return;
        }

        Debug.Log($"[SceneSequencer] Scene List ({sceneDataList.Count} scenes):");
        for (int i = 0; i < sceneDataList.Count; i++)
        {
            string name = sceneDataList[i] != null ? sceneDataList[i].sceneName : "NULL";
            string activeMarker = i == activeSceneIndex ? " [ACTIVE]" : "";
            Debug.Log($"  [{i}] {name}{activeMarker}");
        }
    }
#endif

    #endregion

    #region Gizmos

    private void OnDrawGizmos()
    {
        if (sceneDataList == null || sceneDataList.Count == 0)
            return;

        // Only draw gizmos for the active scene
        if (activeSceneIndex >= 0 && activeSceneIndex < sceneDataList.Count)
        {
            SceneDataSO activeScene = sceneDataList[activeSceneIndex];
            if (activeScene != null)
            {
                DrawSceneGizmos(activeScene);
            }
        }
    }

    private void DrawSceneGizmos(SceneDataSO scene)
    {
        // Draw seat assignment targets
        if (scene.seatAssignments != null)
        {
            foreach (var assignment in scene.seatAssignments)
            {
                if (assignment != null && assignment.seatObject != null)
                {
                    Gizmos.color = Color.cyan;
                    Gizmos.DrawWireSphere(assignment.seatObject.transform.position, 0.5f);
                    Gizmos.color = Color.blue;
                    Gizmos.DrawLine(assignment.seatObject.transform.position, assignment.seatObject.transform.position + Vector3.up * 2f);

                    if (assignment.npcCharacter != null)
                    {
                        Gizmos.color = Color.green;
                        Gizmos.DrawLine(assignment.npcCharacter.transform.position, assignment.seatObject.transform.position);
                    }
                }
            }
        }

        // Draw movement paths
        if (scene.movementAssignments != null)
        {
            foreach (var assignment in scene.movementAssignments)
            {
                if (assignment != null && assignment.npcCharacter != null && assignment.targetTransform != null)
                {
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawWireSphere(assignment.targetTransform.position, 0.3f);
                    Gizmos.color = Color.orange;
                    Gizmos.DrawLine(assignment.npcCharacter.transform.position, assignment.targetTransform.position);

                    // Draw arrival distance
                    Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f);
                    Gizmos.DrawWireSphere(assignment.targetTransform.position, assignment.arrivalDistance);
                }
            }
        }
    }

    #endregion
}
