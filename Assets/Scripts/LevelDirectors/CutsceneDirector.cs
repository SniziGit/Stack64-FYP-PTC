using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// Base class for level-specific ending cutscenes. Handles camera switching,
/// actor placement, vehicle boarding, and completion events. Subclass per level
/// to customize actor boarding order or other level-specific logic.
///
/// The implementation is self-contained for simplicity.
///
/// The implementation is self-contained (no internal runner split needed).
/// </summary>
public class CutsceneDirector : MonoBehaviour
{
    [Header("Scene Setup")]
    [Tooltip("Object to activate when the ending cutscene starts (e.g. the bus)")]
    [SerializeField] protected GameObject busObject;
    [Tooltip("Positions actors walk to during cutscene setup, in order")]
    [SerializeField] protected Transform[] actorPositions;
    [Tooltip("Actors that take part in the ending cutscene, in default boarding order")]
    [SerializeField] protected GameObject[] cutsceneActors;
    [Tooltip("Props shown/hidden with the cutscene actors")]
    [SerializeField] protected GameObject[] cutsceneProps;
    [Tooltip("Objects hidden while camera clip objects are shown")]
    [SerializeField] protected GameObject[] objectsToHideCameraClip;
    [Tooltip("Invoked when the ending cutscene completes")]
    [SerializeField] protected UnityEvent onEndingCutsceneEnd;

    [Header("Camera & Vehicle")]
    [Tooltip("Index of the ending cutscene camera in CinemachineCameraManager")]
    [SerializeField] protected int endingCameraIndex = 0;
    [Tooltip("Point actors walk to before boarding")]
    [SerializeField] protected Transform busBoardingPoint;
    [Tooltip("Delay before starting the dolly camera movement in seconds")]
    [SerializeField] protected float dollyCamDelay = 1f;
    [Tooltip("Duration of the dolly camera movement in seconds")]
    [SerializeField] protected float dollyDuration = 5f;
    [Tooltip("Force end cutscene after this timeout (seconds)")]
    [SerializeField] protected float cutsceneTimeout = 1f;
    [Tooltip("Manages boarding actors onto the vehicle")]
    [SerializeField] protected PassengerManager busPassengerManager;

    private bool cutsceneCompleted = false;
    private bool boardingStarted = false;

    /// <summary>
    /// Optional setup run before the ending cutscene: shows actors, hides props,
    /// and moves actors to their configured actorPositions.
    /// </summary>
    public virtual void SetupCutscene()
    {
        ShowActorObjects();
        HideCutsceneObjects();
        HideCameraClipObjects();

        // Move characters to actor positions in boarding order
        GameObject[] orderedActors = GetActorBoardingOrder();
        if (actorPositions != null && actorPositions.Length > 0 && orderedActors != null)
        {
            for (int i = 0; i < orderedActors.Length && i < actorPositions.Length; i++)
            {
                if (orderedActors[i] != null && actorPositions[i] != null)
                {
                    StartCoroutine(MoveCharacterToPosition(orderedActors[i], actorPositions[i].position));
                }
            }
        }
    }

    /// <summary>
    /// Plays the level-ending cutscene: switches camera, activates the vehicle,
    /// boards actors, and invokes onEndingCutsceneEnd. Called by LevelManager.
    /// </summary>
    public virtual void PlayEndingCutscene()
    {
        cutsceneCompleted = false;
        boardingStarted = false;

        // Switch to the ending cutscene camera
        SwitchToCamera(endingCameraIndex);

        // Activate the vehicle
        if (busObject != null)
        {
            busObject.SetActive(true);
        }

        Animator busAnimator = busObject != null ? busObject.GetComponent<Animator>() : null;
        if (busAnimator != null)
        {
            StartCoroutine(WaitForAnimation(busAnimator));
        }
        else
        {
            OnAnimationComplete();
        }

        StartCoroutine(StartCameraDolly());
        StartCoroutine(CutsceneTimeoutCoroutine());
    }

    /// <summary>
    /// Optional starting cutscene hook.
    /// </summary>
    public virtual void PlayStartingCutscene()
    {
    }

    /// <summary>
    /// Called when the vehicle animation finishes (or immediately if none).
    /// Can also be invoked from UnityEvents to trigger boarding manually.
    /// </summary>
    public void OnAnimationComplete()
    {
        if (boardingStarted)
            return;

        boardingStarted = true;
        StartCoroutine(BoardActorsToVehicle());
    }

    /// <summary>
    /// Returns the actors in boarding order. Override in subclasses to implement
    /// level-specific ordering (e.g. based on BoolTracker flags).
    /// </summary>
    protected virtual GameObject[] GetActorBoardingOrder()
    {
        return cutsceneActors;
    }

    private IEnumerator WaitForAnimation(Animator animator)
    {
        yield return CoroutineUtils.WaitForAnimator(animator);

        // Code below here runs AFTER the animation finishes
        Debug.Log("Animation has finished playing!");
        OnAnimationComplete();
    }

    private IEnumerator BoardActorsToVehicle()
    {
        // Get ordered actors
        GameObject[] orderedActors = GetActorBoardingOrder();

        if (orderedActors == null || orderedActors.Length == 0)
        {
            Debug.LogWarning("CutsceneDirector: No actors to board vehicle");
            CompleteEndingCutscene();
            yield break;
        }

        if (busBoardingPoint == null)
        {
            Debug.LogWarning("CutsceneDirector: Bus boarding point not assigned");
            CompleteEndingCutscene();
            yield break;
        }

        // For each actor, navigate through actor positions in reverse order, then to vehicle
        for (int i = 0; i < orderedActors.Length; i++)
        {
            GameObject actor = orderedActors[i];
            if (actor == null) continue;

            // Find which actor position this actor is currently at
            int currentPositionIndex = FindActorPositionIndex(actor);

            if (currentPositionIndex >= 0)
            {
                // Navigate through positions in reverse order
                for (int pos = currentPositionIndex - 1; pos >= 0; pos--)
                {
                    if (actorPositions != null && pos < actorPositions.Length && actorPositions[pos] != null)
                    {
                        yield return StartCoroutine(MoveCharacterToPosition(actor, actorPositions[pos].position));
                    }
                }

                // Finally navigate to vehicle boarding point
                yield return StartCoroutine(MoveCharacterToPosition(actor, busBoardingPoint.position));
            }
            else
            {
                // Actor not at a known position, go directly to vehicle
                yield return StartCoroutine(MoveCharacterToPosition(actor, busBoardingPoint.position));
            }

            // Board the character
            busPassengerManager?.BoardCharacter(actor);
        }

        CompleteEndingCutscene();
    }

    private void CompleteEndingCutscene()
    {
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
            CompleteEndingCutscene();
        }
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

    public virtual void ShowActorObjects()
    {
        SetObjectsActive(cutsceneActors, true);
    }

    /// <summary>
    /// Sets every non-null object in the array active or inactive
    /// </summary>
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

    /// <summary>
    /// Switch to a camera by index using CinemachineCameraManager
    /// </summary>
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

    /// <summary>
    /// Switch to a camera by name using CinemachineCameraManager
    /// </summary>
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

    /// <summary>
    /// Switch to a camera by reference using CinemachineCameraManager
    /// </summary>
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

    protected IEnumerator MoveCharacterToPosition(GameObject character, Vector3 targetPosition)
    {
        if (character == null)
            yield break;

        NavMeshAgent agent = character.GetComponent<NavMeshAgent>();
        if (agent != null && agent.isOnNavMesh)
        {
            agent.SetDestination(targetPosition);
            agent.isStopped = false;

            // Wait until character reaches destination
            while (agent.pathPending || agent.remainingDistance > 0.5f)
            {
                yield return null;
            }

            agent.isStopped = true;
        }
        else
        {
            // Direct movement if no NavMeshAgent
            float duration = 2f;
            float elapsedTime = 0f;
            Vector3 startPosition = character.transform.position;
            float originalY = startPosition.y;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                Vector3 currentPos = Vector3.Lerp(startPosition, targetPosition, elapsedTime / duration);
                currentPos.y = originalY; // Preserve original height
                character.transform.position = currentPos;
                yield return null;
            }

            Vector3 finalPos = targetPosition;
            finalPos.y = originalY; // Preserve original height
            character.transform.position = finalPos;
        }
    }
}
