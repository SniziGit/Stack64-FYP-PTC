using UnityEngine;
using System.Collections;
using Unity.Cinemachine;
using LevelDirectorSystem;

/// <summary>
/// CutsceneDirector - Handles level-specific cutscenes using the new data-driven system.
///
/// This component manages cinematic sequences that are unique to specific levels:
/// - Camera dolly animations
/// - Special character boarding/exit sequences
/// - Actor ordering based on game state
/// - Animation-driven cutscene timing
///
/// The actor ordering system uses data-driven ActorOrderingConfiguration to determine
/// character sequences based on BoolTracker flags, replacing hardcoded if-else chains.
///
/// USAGE:
/// 1. Add this component to a GameObject in your scene
/// 2. Configure level-specific settings (camera index, dolly timing, etc.)
/// 3. Set up ActorOrderingConfiguration for different scenarios
/// 4. Call PlayEndingCutscene() or SetupCutscene() from other systems
/// </summary>
public class CutsceneDirector : MonoBehaviour
{
    [Header("Cutscene Settings")]
    [Tooltip("Index of the ending cutscene camera in CinemachineCameraManager")]
    [SerializeField] private int endingCameraIndex = 0;
    public Transform busBoardingPoint;
    [Tooltip("Delay before starting the dolly camera movement in seconds")]
    [SerializeField] private float dollyCamDelay = 1f;
    [Tooltip("Duration of the dolly camera movement in seconds")]
    [SerializeField] private float dollyDuration = 5f;
    [Tooltip("Force end cutscene after this timeout (seconds)")]
    [SerializeField] private float cutsceneTimeout = 30f;

    [Header("References")]
    [SerializeField] private BoolTracker boolTracker;
    [SerializeField] private PassengerManager busPassengerManager;

    [Header("Cutscene Configuration")]
    [Tooltip("Array of possible actor orderings based on player choices")]
    [SerializeField] private ActorOrderingConfiguration[] actorOrderings;

    [Header("References (Legacy Support)")]
    [SerializeField] protected GameObject busObject;
    [SerializeField] protected Transform[] actorPositions;
    [SerializeField] protected GameObject[] cutsceneActors;
    [SerializeField] protected GameObject[] cutsceneProps;
    [SerializeField] protected GameObject[] objectsToHideCameraClip;

    [Header("Events")]
    [SerializeField] protected UnityEngine.Events.UnityEvent onEndingCutsceneEnd;

    private bool cutsceneCompleted = false;
    private NPCMovementController movementController;

    /// <summary>
    /// Configuration for actor ordering based on specific conditions.
    /// Replaces the hardcoded if-else branching in the original Level1Director.
    /// </summary>
    [System.Serializable]
    public class ActorOrderingConfiguration
    {
        [Tooltip("Name/description of this scenario")]
        public string scenarioName;

        [Tooltip("Conditions that must be met for this ordering")]
        public Condition[] conditions;

        [Tooltip("Actor order for this scenario (indices correspond to cutsceneActors array)")]
        public int[] actorOrder;

        [Tooltip("If true, all conditions must be met. If false, any condition can be met.")]
        public bool requireAllConditions = true;

        /// <summary>
        /// Evaluates whether this configuration should be used.
        /// </summary>
        public bool Evaluate()
        {
            if (conditions == null || conditions.Length == 0)
                return true;

            if (requireAllConditions)
            {
                foreach (var condition in conditions)
                {
                    if (!condition.Evaluate())
                        return false;
                }
                return true;
            }
            else
            {
                foreach (var condition in conditions)
                {
                    if (condition.Evaluate())
                        return true;
                }
                return false;
            }
        }
    }

    private void Awake()
    {
        movementController = GetComponent<NPCMovementController>();
        if (movementController == null)
        {
            movementController = gameObject.AddComponent<NPCMovementController>();
        }
    }

    public void PlayEndingCutscene()
    {
        cutsceneCompleted = false;

        // Switch to the ending cutscene camera
        SwitchToCamera(endingCameraIndex);

        // Move the bus into the scene
        if (busObject != null)
        {
            busObject.SetActive(true);
        }

        StartCoroutine(WaitForAnimation(busObject.GetComponent<Animator>()));
        StartCoroutine(StartCameraDolly());
        StartCoroutine(CutsceneTimeoutCoroutine());
    }

    private IEnumerator StartCameraDolly()
    {
        var cameraManager = CinemachineCameraManager.Find();
        var camera = cameraManager?.GetCamera(endingCameraIndex);
        if (camera == null)
        {
            Debug.LogWarning("CutsceneDirector: Ending camera not found or CinemachineCameraManager not available");
            yield break;
        }

        var cutsceneDolly = camera.gameObject.GetComponent<CinemachineSplineDolly>();

        if (cutsceneDolly == null)
        {
            Debug.LogWarning("CutsceneDirector: CinemachineSplineDolly component not found on ending camera");
            yield break;
        }

        yield return new WaitForSeconds(dollyCamDelay);

        float elapsedTime = 0f;
        while (elapsedTime < dollyDuration)
        {
            elapsedTime += Time.deltaTime;
            cutsceneDolly.CameraPosition = elapsedTime / dollyDuration;
            yield return null;
        }

        cutsceneDolly.CameraPosition = 1f;
    }

    private IEnumerator WaitForAnimation(Animator animator)
    {
        yield return CoroutineUtils.WaitForAnimator(animator);

        Debug.Log("Animation has finished playing!");
        OnAnimationComplete();
    }

    public void OnAnimationComplete()
    {
        StartCoroutine(BoardActorsToBus());
    }

    private IEnumerator BoardActorsToBus()
    {
        // Get ordered actors based on data-driven configuration
        GameObject[] orderedActors = GetOrderedActors();

        if (orderedActors == null || orderedActors.Length == 0)
        {
            Debug.LogWarning("CutsceneDirector: No actors to board");
            yield break;
        }

        if (busBoardingPoint == null)
        {
            Debug.LogWarning("CutsceneDirector: Boarding point not assigned");
            yield break;
        }

        // For each actor, navigate through actor positions in reverse order, then to bus
        for (int i = 0; i < orderedActors.Length; i++)
        {
            GameObject actor = orderedActors[i];
            if (actor == null) continue;

            // Find which actor position this actor is currently at
            int currentPositionIndex = FindActorPositionIndex(actor);

            if (currentPositionIndex >= 0)
            {
                // Navigate through positions in reverse order (pos 4 -> 3 -> 2 -> 1 -> bus)
                for (int pos = currentPositionIndex - 1; pos >= 0; pos--)
                {
                    if (actorPositions != null && pos < actorPositions.Length && actorPositions[pos] != null)
                    {
                        yield return StartCoroutine(movementController.MoveCharacterToPosition(actor, actorPositions[pos].position));
                    }
                }

                // Finally navigate to bus boarding point
                yield return StartCoroutine(movementController.MoveCharacterToPosition(actor, busBoardingPoint.position));
            }
            else
            {
                // Actor not at a known position, go directly to bus
                yield return StartCoroutine(movementController.MoveCharacterToPosition(actor, busBoardingPoint.position));
            }

            // Parent the character to the bus
            busPassengerManager?.BoardCharacter(actor);
        }

        // Invoke the ending cutscene event when all actors have boarded
        cutsceneCompleted = true;
        onEndingCutsceneEnd?.Invoke();
    }

    // Timeout coroutine to force cutscene end if it hangs
    private IEnumerator CutsceneTimeoutCoroutine()
    {
        yield return new WaitForSeconds(cutsceneTimeout);

        if (!cutsceneCompleted)
        {
            Debug.LogWarning($"CutsceneDirector: Cutscene timeout ({cutsceneTimeout}s) reached, forcing end");
            cutsceneCompleted = true;
            onEndingCutsceneEnd?.Invoke();
        }
    }

    private int FindActorPositionIndex(GameObject actor)
    {
        if (actorPositions == null || actor == null)
            return -1;

        for (int i = 0; i < actorPositions.Length; i++)
        {
            if (actorPositions[i] != null)
            {
                float distance = Vector3.Distance(actor.transform.position, actorPositions[i].position);
                if (distance < 1f) // Tolerance for position matching
                {
                    return i;
                }
            }
        }

        return -1;
    }

    public void SetupCutscene()
    {
        ShowActorObjects();
        HideCutsceneObjects();
        HideCameraClipObjects();

        // Determine actor order based on data-driven configuration
        GameObject[] orderedActors = GetOrderedActors();

        // Move characters to actor positions
        if (actorPositions != null && actorPositions.Length > 0 && orderedActors != null)
        {
            for (int i = 0; i < orderedActors.Length && i < actorPositions.Length; i++)
            {
                if (orderedActors[i] != null && actorPositions[i] != null)
                {
                    StartCoroutine(movementController.MoveCharacterToPosition(orderedActors[i], actorPositions[i].position));
                }
            }
        }
    }

    /// <summary>
    /// Gets the ordered actors based on the first matching ActorOrderingConfiguration.
    /// This replaces the hardcoded branching logic from the original Level1Director.
    /// </summary>
    private GameObject[] GetOrderedActors()
    {
        if (cutsceneActors == null || cutsceneActors.Length == 0)
        {
            Debug.LogWarning("CutsceneDirector: No cutscene actors configured");
            return cutsceneActors;
        }

        if (actorOrderings == null || actorOrderings.Length == 0)
        {
            Debug.LogWarning("CutsceneDirector: No actor orderings configured, using default order");
            return cutsceneActors;
        }

        // Find the first matching configuration
        foreach (var config in actorOrderings)
        {
            if (config != null && config.Evaluate())
            {
                Debug.Log($"CutsceneDirector: Using actor ordering '{config.scenarioName}'");
                return ReorderActors(config.actorOrder);
            }
        }

        // Default: use original order
        Debug.Log("CutsceneDirector: No matching configuration, using default order");
        return cutsceneActors;
    }

    /// <summary>
    /// Reorders the cutsceneActors array based on the provided index order.
    /// </summary>
    private GameObject[] ReorderActors(int[] order)
    {
        if (order == null || order.Length == 0)
            return cutsceneActors;

        GameObject[] reordered = new GameObject[cutsceneActors.Length];
        for (int i = 0; i < order.Length && i < cutsceneActors.Length; i++)
        {
            int index = order[i];
            if (index >= 0 && index < cutsceneActors.Length)
            {
                reordered[i] = cutsceneActors[index];
            }
        }
        return reordered;
    }

    #region Utility Methods (Inherited from LevelDirectors)

    protected void SwitchToCamera(int cameraIndex)
    {
        var cameraManager = CinemachineCameraManager.Find();
        if (cameraManager != null)
        {
            cameraManager.SwitchToCamera(cameraIndex);
        }
        else
        {
            Debug.LogWarning("CutsceneDirector: CinemachineCameraManager not found");
        }
    }

    protected void SwitchToCamera(string cameraName)
    {
        var cameraManager = CinemachineCameraManager.Find();
        if (cameraManager != null)
        {
            cameraManager.SwitchToCamera(cameraName);
        }
        else
        {
            Debug.LogWarning("CutsceneDirector: CinemachineCameraManager not found");
        }
    }

    protected void SwitchToCamera(CinemachineCamera camera)
    {
        var cameraManager = CinemachineCameraManager.Find();
        if (cameraManager != null)
        {
            cameraManager.SwitchToCamera(camera);
        }
        else
        {
            Debug.LogWarning("CutsceneDirector: CinemachineCameraManager not found");
        }
    }

    public virtual void PlayStartingCutscene()
    {
        // Optional: Initialization logic for the level director
    }

    public virtual void HideCameraClipObjects()
    {
        SetObjectsActive(objectsToHideCameraClip, false);
    }

    public virtual void HideCutsceneObjects()
    {
        SetObjectsActive(cutsceneProps, false);
    }

    public virtual void ShowCutsceneObjects()
    {
        SetObjectsActive(cutsceneProps, true);
    }

    protected void SetObjectsActive(GameObject[] objects, bool active)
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

    public virtual void ShowActorObjects()
    {
        foreach (var actor in cutsceneActors)
        {
            if (actor != null)
            {
                actor.SetActive(true);
            }
        }
    }

    #endregion
}
