using UnityEngine;
using System.Collections;

/// <summary>
/// Level1Director handles Level 1 specific cutscenes
/// </summary>
public class Level1Director : LevelDirectors
{
    [Header("Level 1 Specific Settings")]
    [Tooltip("Index of the ending cutscene camera in CinemachineCameraManager")]
    [SerializeField] private int endingCameraIndex = 0;
    public Transform busBoardingPoint; // Reference to the bus GameObject

    [Header("References")]
    [SerializeField] private BoolTracker boolTracker;

    public override void PlayEndingCutscene()
    {
        // Switch to the ending cutscene camera
        SwitchToCamera(endingCameraIndex);

        // Move the bus into the scene
        if (busObject != null)
        {
            busObject.SetActive(true);
        }

        StartCoroutine(WaitForAnimation(busObject.GetComponent<Animator>()));
    }

    IEnumerator WaitForAnimation(Animator animator)
    {
        // 1. Wait a frame to ensure the animator has updated and transitioned
        yield return null;

        // 2. Wait while the animation is still playing (normalizedTime < 1)
        yield return new WaitWhile(() =>
            animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1 &&
            !animator.IsInTransition(0)
        );

        // 3. Code below here runs AFTER the animation finishes
        Debug.Log("Animation has finished playing!");
        OnAnimationComplete();
    }

    private void OnAnimationComplete()
    {
        SwitchToCamera(3);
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
