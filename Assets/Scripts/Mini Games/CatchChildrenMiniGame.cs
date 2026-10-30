using TypewriterDialoguePackage.VisualEditor;
using System.Collections;
using UnityEngine;

/// <summary>
/// Minigame where player catches wandering children and places them on benches.
/// Refactored to use modular components for better maintainability and reusability.
///
/// Dependencies:
/// - MiniGameBase: Handles camera switching, timer, and player state
/// - GrabbableObject: Handles child drag-and-drop physics
/// - WaypointPatrol: Handles child patrol behavior
/// </summary>
public class CatchChildrenMiniGame : MiniGameBase
{
    [Header("Child References")]
    [SerializeField] private GameObject Child1;
    [SerializeField] private GameObject Child2;

    [Header("Waypoints")]
    [SerializeField] private Transform[] child1Waypoints;
    [SerializeField] private Transform[] child2Waypoints;

    [Header("Sit Indicators")]
    [SerializeField] private GameObject sitIndicatorForChild1;
    [SerializeField] private GameObject sitIndicatorForChild2;

    [Header("Benches")]
    [SerializeField] private GameObject Bench1;
    [SerializeField] private GameObject Bench2;

    [Header("Dialogue")]
    [SerializeField] private DialogueGraphRunner dialogueRunner;

    // Child-specific state
    private Vector3 child1StartPosition;
    private Vector3 child2StartPosition;
    private Quaternion child1StartRotation;
    private Quaternion child2StartRotation;
    private bool child1Sitting;
    private bool child2Sitting;
    private Coroutine child1SitCoroutine;
    private Coroutine child2SitCoroutine;

    protected override void Start()
    {
        base.Start();

        // Cache initial transforms for reset
        child1StartPosition = Child1.transform.position;
        child2StartPosition = Child2.transform.position;
        child1StartRotation = Child1.transform.rotation;
        child2StartRotation = Child2.transform.rotation;

        // Hide minigame elements initially
        Child1.SetActive(false);
        Child2.SetActive(false);
        Bench1.SetActive(false);
        Bench2.SetActive(false);

        // Set up grabbable components and events
        SetupGrabbableChild(Child1, sitIndicatorForChild1, Bench1);
        SetupGrabbableChild(Child2, sitIndicatorForChild2, Bench2);

        // Subscribe to time up event
        OnTimeUp += HandleTimeUp;

        // Note: Function binding is done via DialogueGraphRunner's FunctionBindings in the inspector
        // The function name "StartMinigame" should be bound to this method in the DialogueGraphRunner inspector
    }

    /// <summary>
    /// Sets up GrabbableObject component and events for a child
    /// </summary>
    private void SetupGrabbableChild(GameObject child, GameObject sitIndicator, GameObject bench)
    {
        GrabbableObject grabbable = child.GetComponent<GrabbableObject>();
        if (grabbable == null)
        {
            grabbable = child.AddComponent<GrabbableObject>();
        }

        // Show bench and indicator when grabbed
        grabbable.OnGrabbed += () =>
        {
            sitIndicator.SetActive(true);
            bench.SetActive(true);
        };

        // Hide indicator when released, handle bench drop
        grabbable.OnReleased += () =>
        {
            sitIndicator.SetActive(false);

            if (IsInsideBench(child, bench))
            {
                ChildReleasedOnBench(child, bench);
            }
            else
            {
                bench.SetActive(false);
                // Re-enable navigation via GrabbableObject
                grabbable.ReenableNavigation();
                // Resume patrol using WaypointPatrol
                WaypointPatrol patrol = child.GetComponent<WaypointPatrol>();
                if (patrol != null)
                {
                    patrol.ResetToClosestWaypoint();
                }
            }
        };
    }

    protected override void OnMinigameStart()
    {
        // Enable children and start patrol
        Child1.SetActive(true);
        Child2.SetActive(true);

        Child1.transform.position = child1StartPosition;
        Child2.transform.position = child2StartPosition;
        Child1.transform.rotation = child1StartRotation;
        Child2.transform.rotation = child2StartRotation;

        // Start waypoint patrol using WaypointPatrol component
        WaypointPatrol patrol1 = Child1.GetComponent<WaypointPatrol>();
        WaypointPatrol patrol2 = Child2.GetComponent<WaypointPatrol>();

        if (patrol1 != null) patrol1.StartPatrol(child1Waypoints);
        if (patrol2 != null) patrol2.StartPatrol(child2Waypoints);
    }

    protected override void OnMinigameEnd()
    {
        // Stop any running sit coroutines
        if (child1SitCoroutine != null)
        {
            StopCoroutine(child1SitCoroutine);
            child1SitCoroutine = null;
        }
        if (child2SitCoroutine != null)
        {
            StopCoroutine(child2SitCoroutine);
            child2SitCoroutine = null;
        }

        // Hide children and benches
        Child1.SetActive(false);
        Child2.SetActive(false);
        Bench1.SetActive(false);
        Bench2.SetActive(false);
    }

    protected override void OnMinigameUpdate()
    {
        // Handle mouse input for grabbing
        if (Input.GetMouseButtonDown(0))
        {
            TryGrabChild();
        }
    }

    /// <summary>
    /// Attempts to grab a child via raycast
    /// </summary>
    private void TryGrabChild()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            if (hit.collider.gameObject == Child1 || hit.collider.gameObject == Child2)
            {
                GrabbableObject grabbable = hit.collider.gameObject.GetComponent<GrabbableObject>();
                if (grabbable != null)
                {
                    grabbable.TryGrab();
                }
            }
        }
    }

    /// <summary>
    /// Public method to start the minigame (bound to dialogue)
    /// </summary>
    public void StartMinigame()
    {
        base.StartMinigame();
    }
    /// <summary>
    /// Handles child being released on a bench
    /// Starts coroutine to make child sit for a duration
    /// </summary>
    private void ChildReleasedOnBench(GameObject child, GameObject bench)
    {
        // Determine which child and corresponding bench
        bool isChild1 = (child == Child1 && bench == Bench1);
        bool isChild2 = (child == Child2 && bench == Bench2);

        if (!isChild1 && !isChild2)
            return;

        // Check if already sitting
        if (isChild1 && child1Sitting) return;
        if (isChild2 && child2Sitting) return;

        // Set sitting state
        if (isChild1) child1Sitting = true;
        if (isChild2) child2Sitting = true;

        // Start sitting coroutine and store reference
        Coroutine sitCoroutine = StartCoroutine(SitOnBenchCoroutine(child, bench, () =>
        {
            if (isChild1) child1Sitting = false;
            if (isChild2) child2Sitting = false;
        }));

        if (isChild1) child1SitCoroutine = sitCoroutine;
        if (isChild2) child2SitCoroutine = sitCoroutine;
    }

    /// <summary>
    /// Coroutine that makes child sit on bench for a duration
    /// Disables navigation, positions child on bench, then re-enables patrol
    /// </summary>
    private IEnumerator SitOnBenchCoroutine(GameObject child, GameObject bench, System.Action onComplete)
    {
        // Disable navigation and physics
        WaypointPatrol patrol = child.GetComponent<WaypointPatrol>();
        if (patrol != null) patrol.SetMovementEnabled(false);

        Rigidbody childRb = child.GetComponent<Rigidbody>();
        if (childRb != null) childRb.isKinematic = true;

        // Position child on bench
        child.transform.position = bench.transform.position;

        // Wait for sitting duration
        yield return new WaitForSeconds(4f);

        // Only resume patrol if the game is still active (timer hasn't ended)
        // If timer ended, HandleTimeUp will manage the state
        if (gameActive)
        {
            // Re-enable navigation and resume patrol
            if (patrol != null)
            {
                patrol.SetMovementEnabled(true);
                patrol.ResetToClosestWaypoint();
            }

            if (childRb != null) childRb.isKinematic = false;

            // Hide bench
            bench.SetActive(false);

            // Signal completion
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// Checks if a child's position is within a bench's collider bounds
    /// </summary>
    private bool IsInsideBench(GameObject child, GameObject bench)
    {
        BoxCollider benchCollider = bench.GetComponent<BoxCollider>();
        if (benchCollider == null)
            return false;

        Bounds bounds = benchCollider.bounds;
        return bounds.Contains(child.transform.position);
    }

    /// <summary>
    /// Handles timer expiration - checks win/lose conditions
    /// Win: Both children seated (keep them seated)
    /// Fail: Not both seated (resume patrol)
    /// </summary>
    private void HandleTimeUp()
    {
        bool bothSeated = child1Sitting && child2Sitting;

        if (bothSeated)
        {
            // Win condition: Keep children seated, hide benches
            Debug.Log("Minigame won! Both children seated.");
            Bench1.SetActive(false);
            Bench2.SetActive(false);
        }
        else
        {
            // Fail condition: Make children resume patrol
            Debug.Log("Minigame failed! Not both children seated.");
            ResumePatrolForChildren();
        }
    }

    /// <summary>
    /// Resumes patrol for both children
    /// Called when minigame fails (not both seated when timer ends)
    /// </summary>
    private void ResumePatrolForChildren()
    {
        // Stop any sitting coroutines
        if (child1SitCoroutine != null)
        {
            StopCoroutine(child1SitCoroutine);
            child1SitCoroutine = null;
        }
        if (child2SitCoroutine != null)
        {
            StopCoroutine(child2SitCoroutine);
            child2SitCoroutine = null;
        }

        // Reset sitting states
        child1Sitting = false;
        child2Sitting = false;

        // Re-enable patrol for Child1
        WaypointPatrol patrol1 = Child1.GetComponent<WaypointPatrol>();
        if (patrol1 != null)
        {
            patrol1.SetMovementEnabled(true);
            patrol1.ResetToClosestWaypoint();
        }

        // Re-enable patrol for Child2
        WaypointPatrol patrol2 = Child2.GetComponent<WaypointPatrol>();
        if (patrol2 != null)
        {
            patrol2.SetMovementEnabled(true);
            patrol2.ResetToClosestWaypoint();
        }

        // Re-enable physics
        Rigidbody rb1 = Child1.GetComponent<Rigidbody>();
        if (rb1 != null) rb1.isKinematic = false;

        Rigidbody rb2 = Child2.GetComponent<Rigidbody>();
        if (rb2 != null) rb2.isKinematic = false;
    }
}
