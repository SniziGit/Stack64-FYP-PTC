using UnityEngine;
using System.Collections;
using Unity.Cinemachine;

/// <summary>
/// Level1Director handles Level 1 specific cutscenes
/// </summary>
public class Level1Director : LevelDirectors
{
    [Header("Level 1 Specific Settings")]
    [Tooltip("Index of the ending cutscene camera in CinemachineCameraManager")]
    [SerializeField] private int endingCameraIndex = 0;
    public Transform busBoardingPoint; // Reference to the bus GameObject
    [Tooltip("Delay before starting the dolly camera movement in seconds")]
    [SerializeField] private float dollyCamDelay = 1f;
    [Tooltip("Duration of the dolly camera movement in seconds")]
    [SerializeField] private float dollyDuration = 5f;
    [Tooltip("Force end cutscene after this timeout (seconds)")]
    [SerializeField] private float cutsceneTimeout = 1f;

    [Header("References")]
    [SerializeField] private BoolTracker boolTracker;
    [SerializeField] private PassengerManager busPassengerManager;

    private bool cutsceneCompleted = false;

    public override void PlayEndingCutscene()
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
            Debug.LogWarning("Level1Director: Ending camera not found or CinemachineCameraManager not available");
            yield break;
        }

        var cutsceneDolly = camera.gameObject.GetComponent<CinemachineSplineDolly>();

        if (cutsceneDolly == null)
        {
            Debug.LogWarning("Level1Director: CinemachineSplineDolly component not found on ending camera");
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

        // Code below here runs AFTER the animation finishes
        Debug.Log("Animation has finished playing!");
        OnAnimationComplete();
    }

    public void OnAnimationComplete()
    {
        StartCoroutine(BoardActorsToBus());
    }

    private IEnumerator BoardActorsToBus()
    {
        // Get ordered actors
        GameObject[] orderedActors = GetOrderedActors();

        if (orderedActors == null || orderedActors.Length == 0)
        {
            Debug.LogWarning("Level1Director: No actors to board bus");
            yield break;
        }

        if (busBoardingPoint == null)
        {
            Debug.LogWarning("Level1Director: Bus boarding point not assigned");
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
                        yield return StartCoroutine(MoveCharacterToPosition(actor, actorPositions[pos].position));
                    }
                }

                // Finally navigate to bus boarding point
                yield return StartCoroutine(MoveCharacterToPosition(actor, busBoardingPoint.position));
            }
            else
            {
                // Actor not at a known position, go directly to bus
                yield return StartCoroutine(MoveCharacterToPosition(actor, busBoardingPoint.position));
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
            Debug.LogWarning($"Level1Director: Cutscene timeout ({cutsceneTimeout}s) reached, forcing end");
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

    public override void SetupCutscene()
    {
        ShowActorObjects();
        HideCutsceneObjects();
        HideCameraClipObjects();

        // Determine actor order based on BoolTracker conditions
        GameObject[] orderedActors = GetOrderedActors();

        // Move characters to actor positions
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

    private GameObject[] GetOrderedActors()
    {
        if (cutsceneActors == null || cutsceneActors.Length < 4)
        {
            Debug.LogWarning("Level1Director: Not enough cutscene actors configured");
            return cutsceneActors;
        }

        if (boolTracker == null)
        {
            Debug.LogWarning("Level1Director: BoolTracker not assigned, using default order");
            return cutsceneActors;
        }

        // Actor indices based on inspector order:
        // 0 = Child 1, 1 = Child 2, 2 = Player, 3 = Elderly
        GameObject child1 = cutsceneActors[0];
        GameObject child2 = cutsceneActors[1];
        GameObject player = cutsceneActors[2];
        GameObject elderly = cutsceneActors[3];

        bool elderlyOnLeft = boolTracker.BusStation_elderlySatOnLeftSeats;
        bool elderlyOnRight = boolTracker.BusStation_elderlySatOnRightSeats;
        bool kidsStopped = boolTracker.BusStation_stoppedBoys;
        bool elderlySeated = elderlyOnLeft || elderlyOnRight;

        GameObject[] orderedActors = new GameObject[4];

        // Scenario 1: Elderly on Left Seat, kids not stopped
        // Order: Kids (first two), Player (3rd), Elderly (last)
        if (elderlyOnLeft && !kidsStopped)
        {
            orderedActors[0] = child1;
            orderedActors[1] = child2;
            orderedActors[2] = player;
            orderedActors[3] = elderly;
            Debug.Log("Level1Director: Scenario 1 - Elderly on Left, kids not stopped");
        }
        // Scenario 2: Elderly not seated, kids not stopped
        // Order: Player at front, then Elderly, then Kids
        else if (!elderlySeated && !kidsStopped)
        {
            orderedActors[0] = player;
            orderedActors[1] = elderly;
            orderedActors[2] = child1;
            orderedActors[3] = child2;
            Debug.Log("Level1Director: Scenario 2 - Elderly not seated, kids not stopped");
        }
        // Scenario 3: Elderly on Right Seat, kids not stopped
        // Order: Elderly at front, then Player, then Kids
        else if (elderlyOnRight && !kidsStopped)
        {
            orderedActors[0] = elderly;
            orderedActors[1] = player;
            orderedActors[2] = child1;
            orderedActors[3] = child2;
            Debug.Log("Level1Director: Scenario 3 - Elderly on Right, kids not stopped");
        }
        // Scenario 4: Elderly seated on any seat, kids stopped
        // Order: Elderly at front, then Player, then Kids
        else if (elderlySeated && kidsStopped)
        {
            orderedActors[0] = elderly;
            orderedActors[1] = player;
            orderedActors[2] = child1;
            orderedActors[3] = child2;
            Debug.Log("Level1Director: Scenario 4 - Elderly seated, kids stopped");
        }
        // Default: Use original order
        else
        {
            orderedActors[0] = child1;
            orderedActors[1] = child2;
            orderedActors[2] = player;
            orderedActors[3] = elderly;
            Debug.Log("Level1Director: Default order");
        }

        return orderedActors;
    }
}
