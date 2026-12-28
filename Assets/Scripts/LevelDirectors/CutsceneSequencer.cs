using UnityEngine;
using UnityEngine.Events;
using Unity.Cinemachine;
using System.Collections;
using System.Collections.Generic;

namespace LevelDirectors
{
    /// <summary>
    /// Cutscene step type - determines what action this step performs
    /// </summary>
    public enum CutsceneStepType
    {
        /// <summary>Switch to a specific camera</summary>
        SwitchCamera,
        /// <summary>Show specific actor objects</summary>
        ShowActors,
        /// <summary>Hide specific actor objects</summary>
        HideActors,
        /// <summary>Move character to position</summary>
        MoveCharacter,
        /// <summary>Show cutscene props/objects</summary>
        ShowCutsceneObjects,
        /// <summary>Hide cutscene props/objects</summary>
        HideCutsceneObjects,
        /// <summary>Execute custom UnityEvent</summary>
        CustomEvent,
        /// <summary>Wait for specified duration</summary>
        Wait,
        /// <summary>Move camera along dolly path</summary>
        CameraDolly,
        /// <summary>Invoke ending event</summary>
        TriggerEnding,
        /// <summary>Wait for animator to finish playing</summary>
        WaitForAnimation,
        /// <summary>Board character to vehicle via PassengerManager</summary>
        BoardCharacter,
        /// <summary>Set object active state</summary>
        SetObjectActive
    }

    /// <summary>
    /// Camera reference for cutscene steps
    /// </summary>
    public enum CameraReference
    {
        /// <reference>Use camera index from CinemachineCameraManager</reference>
        ByIndex,
        /// <reference>Use camera name from CinemachineCameraManager</reference>
        ByName,
        /// <reference>Use direct camera reference</reference>
        ByReference
    }

    [System.Serializable]
    public class CutsceneStep
    {
        [Header("Step Configuration")]
        [Tooltip("Type of cutscene action to perform")]
        public CutsceneStepType stepType;

        [Tooltip("Description of this step for clarity")]
        public string description = "";

        [Header("Timing")]
        [Tooltip("Wait for previous step to complete before executing this one")]
        public bool waitForPrevious = true;

        [Tooltip("How long to wait after executing this step before moving to next")]
        public float completionWait = 0.5f;

        [Header("Camera Settings (for SwitchCamera step)")]
        [Tooltip("How to reference the camera")]
        public CameraReference cameraReference = CameraReference.ByIndex;

        [Tooltip("Camera index in CinemachineCameraManager")]
        public int cameraIndex = 0;

        [Tooltip("Camera name in CinemachineCameraManager")]
        public string cameraName = "";

        [Tooltip("Direct camera reference")]
        public CinemachineCamera cameraRef;

        [Header("Object Settings (for Show/Hide steps)")]
        [Tooltip("Objects to show/hide")]
        public GameObject[] targetObjects;

        [Header("Movement Settings (for MoveCharacter step)")]
        [Tooltip("Character to move")]
        public GameObject character;

        [Tooltip("Target position to move to")]
        public Transform targetPosition;

        [Tooltip("Use NavMesh for movement if available")]
        public bool useNavMesh = true;

        [Tooltip("Distance threshold to consider movement complete")]
        public float arrivalDistance = 0.5f;

        [Tooltip("Snap instantly to position instead of animating")]
        public bool snapToPosition = false;

        [Tooltip("Override Y axis (if false, keeps current Y)")]
        public bool overrideY = false;

        [Tooltip("Target rotation (leave zero to keep current)")]
        public Vector3 targetRotation = Vector3.zero;

        [Header("Wait Settings (for Wait step)")]
        [Tooltip("Duration to wait in seconds")]
        public float waitDuration = 1f;

        [Header("Camera Dolly Settings (for CameraDolly step)")]
        [Tooltip("Duration of dolly movement")]
        public float dollyDuration = 5f;

        [Tooltip("Delay before starting dolly")]
        public float dollyDelay = 1f;

        [Header("Custom Event Settings (for CustomEvent step)")]
        [Tooltip("UnityEvent to invoke")]
        public UnityEvent onExecute = new UnityEvent();

        [Header("Animation Settings (for WaitForAnimation step)")]
        [Tooltip("Animator to wait for")]
        public Animator targetAnimator;

        [Header("Boarding Settings (for BoardCharacter step)")]
        [Tooltip("PassengerManager to use for boarding")]
        public PassengerManager passengerManager;

        [Header("Object Active Settings (for SetObjectActive step)")]
        [Tooltip("Target object to set active")]
        public GameObject targetObject;

        [Tooltip("Whether to set object active or inactive")]
        public bool setActive = true;
    }

    [System.Serializable]
    public class CutsceneSequence
    {
        [Header("Sequence Configuration")]
        [Tooltip("Name/Identifier for this cutscene sequence")]
        public string sequenceName;

        [Tooltip("Description of what this cutscene does")]
        public string description = "";

        [Header("Cutscene Steps")]
        [Tooltip("Ordered list of steps to execute for this cutscene")]
        public CutsceneStep[] cutsceneSteps;

        [Header("Auto-Execute")]
        [Tooltip("Automatically execute the next sequence after this one completes")]
        public bool autoExecuteNextSequence = false;

        [Tooltip("Delay in seconds before auto-executing the next sequence")]
        public float autoExecuteDelay = 0f;
    }

    /// <summary>
    /// Data-driven cutscene sequencer that handles level-specific cutscenes without requiring inheritance.
    /// Configurable entirely through the inspector - no need to create Level-specific director classes.
    /// </summary>
    public class CutsceneSequencer : MonoBehaviour
    {
        [Header("Cutscene Sequences")]
        [Tooltip("List of cutscene sequences available in this level")]
        [SerializeField] private List<CutsceneSequence> cutsceneSequences = new List<CutsceneSequence>();

        [SerializeField] private int activeSequenceIndex = 0;

        [Header("Global References")]
        [Tooltip("Optional: Prefab references for commonly used objects")]
        [SerializeField] private GameObject[] actorPrefabs;

        [Header("Events")]
        [Tooltip("Invoked when a cutscene sequence completes")]
        [SerializeField] private UnityEvent onSequenceComplete;

        [Tooltip("Invoked when all sequences are complete")]
        [SerializeField] private UnityEvent onAllSequencesComplete;

        private bool isSequenceExecuting = false;

        /// <summary>
        /// Get the number of configured sequences
        /// </summary>
        public int SequenceCount => cutsceneSequences.Count;

        /// <summary>
        /// Get the currently active sequence index
        /// </summary>
        public int ActiveSequenceIndex => activeSequenceIndex;

        #region Public API

        /// <summary>
        /// Execute a specific cutscene sequence by index
        /// </summary>
        /// <param name="sequenceIndex">Index of the sequence to execute</param>
        public void ExecuteSequence(int sequenceIndex)
        {
            if (isSequenceExecuting)
            {
                Debug.LogWarning($"[CutsceneSequencer] Sequence already executing, ignoring request to execute sequence {sequenceIndex}");
                return;
            }

            if (cutsceneSequences == null || cutsceneSequences.Count == 0)
            {
                Debug.LogError("Cutscene sequence list is empty or null!");
                return;
            }

            if (sequenceIndex < 0 || sequenceIndex >= cutsceneSequences.Count)
            {
                Debug.LogError($"Invalid sequence index: {sequenceIndex}. Must be between 0 and {cutsceneSequences.Count - 1}.");
                return;
            }

            activeSequenceIndex = sequenceIndex;
            StartCoroutine(ExecuteSequenceCoroutine(cutsceneSequences[activeSequenceIndex]));
        }

        /// <summary>
        /// Execute a specific cutscene sequence by name
        /// </summary>
        /// <param name="sequenceName">Name of the sequence to execute</param>
        public void ExecuteSequenceByName(string sequenceName)
        {
            if (string.IsNullOrEmpty(sequenceName))
            {
                Debug.LogError("Sequence name is null or empty!");
                return;
            }

            if (cutsceneSequences == null || cutsceneSequences.Count == 0)
            {
                Debug.LogError("Cutscene sequence list is empty or null!");
                return;
            }

            for (int i = 0; i < cutsceneSequences.Count; i++)
            {
                if (cutsceneSequences[i] != null && cutsceneSequences[i].sequenceName == sequenceName)
                {
                    activeSequenceIndex = i;
                    StartCoroutine(ExecuteSequenceCoroutine(cutsceneSequences[activeSequenceIndex]));
                    return;
                }
            }

            Debug.LogError($"Sequence with name '{sequenceName}' not found!");
        }

        /// <summary>
        /// Execute the currently active sequence
        /// </summary>
        public void ExecuteActiveSequence()
        {
            if (isSequenceExecuting)
            {
                Debug.LogWarning($"[CutsceneSequencer] Sequence already executing, ignoring ExecuteActiveSequence");
                return;
            }

            if (activeSequenceIndex < 0 || activeSequenceIndex >= cutsceneSequences.Count)
            {
                Debug.LogError($"No valid active sequence (index: {activeSequenceIndex}).");
                return;
            }

            StartCoroutine(ExecuteSequenceCoroutine(cutsceneSequences[activeSequenceIndex]));
        }

        /// <summary>
        /// Execute the next sequence in the list
        /// </summary>
        public void ExecuteNextSequence()
        {
            if (isSequenceExecuting)
            {
                Debug.LogWarning($"[CutsceneSequencer] Sequence already executing, ignoring ExecuteNextSequence");
                return;
            }

            int nextIndex = activeSequenceIndex + 1;

            if (nextIndex >= cutsceneSequences.Count)
            {
                Debug.LogWarning($"No next sequence available (current index: {activeSequenceIndex}, total sequences: {cutsceneSequences.Count}).");
                return;
            }

            activeSequenceIndex = nextIndex;
            StartCoroutine(ExecuteSequenceCoroutine(cutsceneSequences[activeSequenceIndex]));
        }

        /// <summary>
        /// Execute the previous sequence in the list
        /// </summary>
        public void ExecutePreviousSequence()
        {
            int prevIndex = activeSequenceIndex - 1;

            if (prevIndex < 0)
            {
                Debug.LogWarning($"No previous sequence available (current index: {activeSequenceIndex}).");
                return;
            }

            activeSequenceIndex = prevIndex;
            StartCoroutine(ExecuteSequenceCoroutine(cutsceneSequences[activeSequenceIndex]));
        }

        /// <summary>
        /// Reset to the first sequence and execute it
        /// </summary>
        public void ExecuteFirstSequence()
        {
            if (cutsceneSequences.Count == 0)
            {
                Debug.LogWarning("No sequences available in the list.");
                return;
            }

            activeSequenceIndex = 0;
            StartCoroutine(ExecuteSequenceCoroutine(cutsceneSequences[activeSequenceIndex]));
        }

        /// <summary>
        /// Wrapper method for Unity Events to execute sequence by index
        /// </summary>
        public void ExecuteSequenceInt(int sequenceIndex)
        {
            ExecuteSequence(sequenceIndex);
        }

        #endregion

        #region Sequence Execution

        private IEnumerator ExecuteSequenceCoroutine(CutsceneSequence sequence)
        {
            isSequenceExecuting = true;

            if (sequence == null)
            {
                Debug.LogError("Cutscene sequence is null!");
                isSequenceExecuting = false;
                yield break;
            }

            Debug.Log($"[CutsceneSequencer] Executing sequence: {sequence.sequenceName} (Index: {activeSequenceIndex})");

            // Execute all steps in the sequence
            List<Coroutine> stepCoroutines = new List<Coroutine>();
            if (sequence.cutsceneSteps != null && sequence.cutsceneSteps.Length > 0)
            {
                Debug.Log($"[CutsceneSequencer] Executing {sequence.cutsceneSteps.Length} cutscene steps");

                for (int i = 0; i < sequence.cutsceneSteps.Length; i++)
                {
                    var step = sequence.cutsceneSteps[i];

                    if (step == null)
                    {
                        Debug.LogWarning($"[CutsceneSequencer] Cutscene step at index {i} is null, skipping");
                        continue;
                    }

                    if (step.waitForPrevious)
                    {
                        // Wait for all previous coroutines to complete
                        foreach (var coroutine in stepCoroutines)
                        {
                            yield return coroutine;
                        }
                        stepCoroutines.Clear();

                        // Execute this step sequentially
                        Debug.Log($"[CutsceneSequencer] Executing step {i} ({step.stepType}) sequentially");
                        yield return ExecuteStepCoroutine(step);
                    }
                    else
                    {
                        // Execute this step in parallel
                        Debug.Log($"[CutsceneSequencer] Executing step {i} ({step.stepType}) in parallel");
                        var coroutine = StartCoroutine(ExecuteStepCoroutine(step));
                        stepCoroutines.Add(coroutine);
                    }
                }

                // Wait for any remaining parallel coroutines
                Debug.Log($"[CutsceneSequencer] Waiting for {stepCoroutines.Count} parallel steps to complete");
                foreach (var coroutine in stepCoroutines)
                {
                    yield return coroutine;
                }
                Debug.Log($"[CutsceneSequencer] All cutscene steps completed");
            }
            else
            {
                Debug.Log($"[CutsceneSequencer] No cutscene steps to execute");
            }

            Debug.Log($"[CutsceneSequencer] Sequence '{sequence.sequenceName}' completed.");
            onSequenceComplete?.Invoke();

            // Auto-execute next sequence if enabled
            if (sequence.autoExecuteNextSequence)
            {
                int nextIndex = activeSequenceIndex + 1;
                if (nextIndex < cutsceneSequences.Count)
                {
                    if (sequence.autoExecuteDelay > 0)
                    {
                        Debug.Log($"[CutsceneSequencer] Waiting {sequence.autoExecuteDelay} seconds before auto-executing next sequence");
                        yield return new WaitForSeconds(sequence.autoExecuteDelay);
                    }

                    Debug.Log($"[CutsceneSequencer] Auto-executing next sequence (index {nextIndex})");
                    isSequenceExecuting = false;
                    yield return null;
                    ExecuteNextSequence();
                    yield break;
                }
                else
                {
                    Debug.LogWarning($"[CutsceneSequencer] No next sequence available for auto-execution (current index: {activeSequenceIndex})");
                    onAllSequencesComplete?.Invoke();
                }
            }

            isSequenceExecuting = false;
        }

        private IEnumerator ExecuteStepCoroutine(CutsceneStep step)
        {
            if (step == null)
            {
                Debug.LogWarning("[CutsceneSequencer] CutsceneStep is null in ExecuteStepCoroutine");
                yield break;
            }

            Debug.Log($"[CutsceneSequencer] Executing step: {step.stepType}");

            switch (step.stepType)
            {
                case CutsceneStepType.SwitchCamera:
                    yield return StartCoroutine(SwitchCameraCoroutine(step));
                    break;

                case CutsceneStepType.ShowActors:
                    SetObjectsActive(step.targetObjects, true);
                    break;

                case CutsceneStepType.HideActors:
                    SetObjectsActive(step.targetObjects, false);
                    break;

                case CutsceneStepType.MoveCharacter:
                    yield return StartCoroutine(MoveCharacterCoroutine(step));
                    break;

                case CutsceneStepType.ShowCutsceneObjects:
                    SetObjectsActive(step.targetObjects, true);
                    break;

                case CutsceneStepType.HideCutsceneObjects:
                    SetObjectsActive(step.targetObjects, false);
                    break;

                case CutsceneStepType.CustomEvent:
                    step.onExecute?.Invoke();
                    break;

                case CutsceneStepType.Wait:
                    yield return new WaitForSeconds(step.waitDuration);
                    break;

                case CutsceneStepType.CameraDolly:
                    yield return StartCoroutine(CameraDollyCoroutine(step));
                    break;

                case CutsceneStepType.TriggerEnding:
                    onAllSequencesComplete?.Invoke();
                    break;

                case CutsceneStepType.WaitForAnimation:
                    yield return StartCoroutine(WaitForAnimationCoroutine(step));
                    break;

                case CutsceneStepType.BoardCharacter:
                    BoardCharacterToVehicle(step);
                    break;

                case CutsceneStepType.SetObjectActive:
                    if (step.targetObject != null)
                    {
                        step.targetObject.SetActive(step.setActive);
                    }
                    break;

                default:
                    Debug.LogWarning($"[CutsceneSequencer] Unknown step type: {step.stepType}");
                    break;
            }

            // Wait for completion time
            if (step.completionWait > 0)
            {
                yield return new WaitForSeconds(step.completionWait);
            }

            Debug.Log($"[CutsceneSequencer] Step {step.stepType} completed");
        }

        #endregion

        #region Step Implementations

        private IEnumerator SwitchCameraCoroutine(CutsceneStep step)
        {
            var cameraManager = CinemachineCameraManager.Find();
            if (cameraManager == null)
            {
                Debug.LogWarning("CutsceneSequencer: CinemachineCameraManager not found");
                yield break;
            }

            switch (step.cameraReference)
            {
                case CameraReference.ByIndex:
                    cameraManager.SwitchToCamera(step.cameraIndex);
                    Debug.Log($"[CutsceneSequencer] Switched to camera index {step.cameraIndex}");
                    break;

                case CameraReference.ByName:
                    cameraManager.SwitchToCamera(step.cameraName);
                    Debug.Log($"[CutsceneSequencer] Switched to camera '{step.cameraName}'");
                    break;

                case CameraReference.ByReference:
                    cameraManager.SwitchToCamera(step.cameraRef);
                    Debug.Log($"[CutsceneSequencer] Switched to camera '{step.cameraRef?.name}'");
                    break;
            }

            yield return null;
        }

        private IEnumerator MoveCharacterCoroutine(CutsceneStep step)
        {
            if (step.character == null)
            {
                Debug.LogWarning("[CutsceneSequencer] Character is null in MoveCharacter step");
                yield break;
            }

            if (step.targetPosition == null)
            {
                Debug.LogWarning("[CutsceneSequencer] Target position is null in MoveCharacter step");
                yield break;
            }

            GameObject character = step.character;
            Vector3 targetPos = step.targetPosition.position;

            // Preserve Y axis if not overriding
            if (!step.overrideY)
            {
                targetPos.y = character.transform.position.y;
            }

            // Snap to position if enabled
            if (step.snapToPosition)
            {
                Debug.Log($"[CutsceneSequencer] Character '{character.name}' snapping to {targetPos}");
                character.transform.position = targetPos;

                if (step.targetRotation != Vector3.zero)
                {
                    character.transform.rotation = Quaternion.Euler(step.targetRotation);
                }

                yield break;
            }

            Debug.Log($"[CutsceneSequencer] Character '{character.name}' moving to {targetPos}");

            // Use NavMesh if available and enabled
            if (step.useNavMesh)
            {
                UnityEngine.AI.NavMeshAgent agent = character.GetComponent<UnityEngine.AI.NavMeshAgent>();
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

                        while (agent.pathPending || agent.remainingDistance > step.arrivalDistance)
                        {
                            yield return null;
                        }

                        agent.ResetPath();
                        Debug.Log($"[CutsceneSequencer] Character '{character.name}' arrived at target (NavMesh)");
                    }
                    else
                    {
                        Debug.LogWarning($"[CutsceneSequencer] Character '{character.name}' could not register on NavMesh, falling back to direct movement");
                        yield return DirectMovementCoroutine(character, targetPos, step);
                    }
                }
                else
                {
                    Debug.LogWarning($"[CutsceneSequencer] Character '{character.name}' has no NavMeshAgent, using direct movement");
                    yield return DirectMovementCoroutine(character, targetPos, step);
                }
            }
            else
            {
                // Direct movement (no NavMesh)
                yield return DirectMovementCoroutine(character, targetPos, step);
            }

            // Set target rotation if specified
            if (step.targetRotation != Vector3.zero)
            {
                character.transform.rotation = Quaternion.Euler(step.targetRotation);
            }

            Debug.Log($"[CutsceneSequencer] Character '{character.name}' movement completed");
        }

        private IEnumerator DirectMovementCoroutine(GameObject character, Vector3 targetPos, CutsceneStep step)
        {
            float moveSpeed = 3f;
            float startTime = Time.time;
            float timeout = 2f;

            while (Vector3.Distance(character.transform.position, targetPos) > step.arrivalDistance)
            {
                if (Time.time - startTime > timeout)
                {
                    Debug.LogWarning($"[CutsceneSequencer] Direct movement timeout for character '{character.name}' to {targetPos}");
                    break;
                }

                Vector3 direction = (targetPos - character.transform.position).normalized;
                character.transform.position += direction * moveSpeed * Time.deltaTime;
                yield return null;
            }

            character.transform.position = targetPos;
            Debug.Log($"[CutsceneSequencer] Direct movement completed for character '{character.name}'");
        }

        private IEnumerator CameraDollyCoroutine(CutsceneStep step)
        {
            var cameraManager = CinemachineCameraManager.Find();
            if (cameraManager == null)
            {
                Debug.LogWarning("CutsceneSequencer: CinemachineCameraManager not found");
                yield break;
            }

            // Get the currently active camera
            var camera = cameraManager.GetCurrentCamera();
            if (camera == null)
            {
                Debug.LogWarning("CutsceneSequencer: No active camera found for dolly");
                yield break;
            }

            var cutsceneDolly = camera.gameObject.GetComponent<CinemachineSplineDolly>();

            if (cutsceneDolly == null)
            {
                Debug.LogWarning("CutsceneSequencer: CinemachineSplineDolly component not found on active camera");
                yield break;
            }

            yield return new WaitForSeconds(step.dollyDelay);

            float elapsedTime = 0f;
            while (elapsedTime < step.dollyDuration)
            {
                elapsedTime += Time.deltaTime;
                cutsceneDolly.CameraPosition = elapsedTime / step.dollyDuration;
                yield return null;
            }

            cutsceneDolly.CameraPosition = 1f;
            Debug.Log("[CutsceneSequencer] Camera dolly completed");
        }

        private void SetObjectsActive(GameObject[] objects, bool active)
        {
            if (objects == null)
                return;

            foreach (var obj in objects)
            {
                if (obj != null)
                {
                    obj.SetActive(active);
                }
            }
        }

        private IEnumerator WaitForAnimationCoroutine(CutsceneStep step)
        {
            if (step.targetAnimator == null)
            {
                Debug.LogWarning("[CutsceneSequencer] Animator is null in WaitForAnimation step");
                yield break;
            }

            yield return CoroutineUtils.WaitForAnimator(step.targetAnimator);
            Debug.Log($"[CutsceneSequencer] Animation completed for {step.targetAnimator.name}");
        }

        private void BoardCharacterToVehicle(CutsceneStep step)
        {
            if (step.character == null)
            {
                Debug.LogWarning("[CutsceneSequencer] Character is null in BoardCharacter step");
                return;
            }

            if (step.passengerManager == null)
            {
                Debug.LogWarning("[CutsceneSequencer] PassengerManager is null in BoardCharacter step");
                return;
            }

            step.passengerManager.BoardCharacter(step.character);
            Debug.Log($"[CutsceneSequencer] Character '{step.character.name}' boarded vehicle");
        }

        #endregion

        #region Utility Methods

        /// <summary>
        /// Add a cutscene sequence to the list
        /// </summary>
        public void AddSequence(CutsceneSequence sequence)
        {
            cutsceneSequences.Add(sequence);
        }

        /// <summary>
        /// Remove a cutscene sequence by index
        /// </summary>
        public void RemoveSequence(int index)
        {
            if (index >= 0 && index < cutsceneSequences.Count)
            {
                cutsceneSequences.RemoveAt(index);
            }
        }

        /// <summary>
        /// Clear all cutscene sequences
        /// </summary>
        public void ClearSequences()
        {
            cutsceneSequences.Clear();
        }

        /// <summary>
        /// Get a cutscene sequence by index
        /// </summary>
        public CutsceneSequence GetSequence(int index)
        {
            if (index >= 0 && index < cutsceneSequences.Count)
            {
                return cutsceneSequences[index];
            }
            return null;
        }

        #endregion
    }
}
