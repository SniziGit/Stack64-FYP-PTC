using TypewriterDialoguePackage.VisualEditor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CatchChildrenMiniGame : MiniGameBase
{
    [Header("Children")]
    [SerializeField] private List<GameObject> children;
    [SerializeField] private List<Transform> child1Waypoints;
    [SerializeField] private List<Transform> child2Waypoints;
    [SerializeField] private List<GameObject> sitIndicators;

    [Header("Benches")]
    [SerializeField] private List<GameObject> benches;

    [Header("Dialogue")]
    [SerializeField] private DialogueGraphRunner dialogueRunner;

    [Header("NPC")]
    [SerializeField] private GameObject UncleNPC;

    private class ChildData
    {
        public Vector3 startPos;
        public Quaternion startRot;
        public bool isSitting;
        public Coroutine sitCoroutine;
    }

    [Header("Animation Settings")]
    [SerializeField] private float hopDownDuration = 0.4f;
    [SerializeField] private float hopDownHeight = 0.5f;

    private List<ChildData> childData = new List<ChildData>();

    [Header("Camera Settings")]
    [Tooltip("Override the minigame camera index")]
    [SerializeField] private int overrideMinigameCameraIndex = 1;

    protected override void Awake()
    {
        base.Awake();
        miniGameCameraIndex = overrideMinigameCameraIndex;
    }

    protected override void Start()
    {
        base.Start();

        if (children == null || children.Count == 0)
        {
            Debug.LogError("No children assigned in CatchChildrenMiniGame!");
            return;
        }

        // Initialize child data and setup grabbable components while children are active
        for (int i = 0; i < children.Count; i++)
        {
            childData.Add(new ChildData
            {
                startPos = children[i].transform.position,
                startRot = children[i].transform.rotation
            });

            Debug.Log($"Child {i} startPos initialized: {childData[i].startPos}");

            if (sitIndicators != null && i < sitIndicators.Count)
                SetupGrabbableChild(children[i], sitIndicators[i]);

            children[i].SetActive(false);
        }

        // Hide benches and indicators
        benches?.ForEach(b => b.SetActive(false));
        sitIndicators?.ForEach(s => s.SetActive(false));

        OnTimeUp += HandleTimeUp;
    }

    private void SetupGrabbableChild(GameObject child, GameObject sitIndicator)
    {
        GrabbableObject grabbable = child.GetComponent<GrabbableObject>() ?? child.AddComponent<GrabbableObject>();

        grabbable.OnGrabbed += () =>
        {
            sitIndicator.SetActive(true);
            benches.ForEach(b => b.SetActive(true));
        };

        grabbable.OnReleased += () =>
        {
            sitIndicator.SetActive(false);
            GameObject droppedBench = benches.FirstOrDefault(b => IsInsideBench(child, b));

            if (droppedBench != null)
            {
                int index = children.IndexOf(child);
                if (index >= 0 && !childData[index].isSitting)
                {
                    childData[index].isSitting = true;
                    childData[index].sitCoroutine = StartCoroutine(SitOnBenchCoroutine(child, droppedBench, index));
                }
            }
            else
            {
                benches.ForEach(b => b.SetActive(false));
                grabbable.ReenableNavigation();
                child.GetComponent<WaypointPatrol>()?.ResetToClosestWaypoint();
            }
        };
    }

    protected override void OnMinigameStart()
    {
        if (UncleNPC != null)
            UncleNPC.SetActive(false);

        for (int i = 0; i < children.Count; i++)
        {
            children[i].SetActive(true);
            children[i].transform.position = childData[i].startPos;
            children[i].transform.rotation = childData[i].startRot;

            var patrol = children[i].GetComponent<WaypointPatrol>();
            List<Transform> waypoints = (i == 0) ? child1Waypoints : child2Waypoints;

            if (patrol != null && waypoints != null && waypoints.Count > 0)
                patrol.StartPatrol(waypoints.ToArray());
        }
    }

    protected override void OnMinigameEnd()
    {
        childData.ForEach(d =>
        {
            if (d.sitCoroutine != null) StopCoroutine(d.sitCoroutine);
        });

        if (UncleNPC != null)
            UncleNPC.SetActive(true);

        if (gameWon)
        {
            // Children stay seated on benches - just hide benches and indicator
            benches.ForEach(b => b.SetActive(false));
            interactionIndicator.SetActive(false);
        }
        else
        {
            children.ForEach(c => c.SetActive(false));
            benches.ForEach(b => b.SetActive(false));
            if (miniGameTrigger) miniGameTrigger.SetActive(true);
        }
    }

    protected override void OnMinigameUpdate()
    {
        if (Input.GetMouseButtonDown(0))
        {
            TryGrabChild();
        }
    }

    private void TryGrabChild()
    {
        if (children.Count == 0) return;

        // Use Camera.main (Cinemachine controls this)
        Camera cam = Camera.main;
        if (!cam) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            GameObject hitObj = hit.collider.gameObject;
            GameObject targetChild = null;

            foreach (var child in children)
            {
                if (hitObj == child || hitObj.transform.IsChildOf(child.transform))
                {
                    targetChild = child;
                    break;
                }
            }

            if (targetChild != null)
            {
                targetChild.GetComponent<GrabbableObject>()?.TryGrab();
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
    private IEnumerator SitOnBenchCoroutine(GameObject child, GameObject bench, int childIndex)
    {
        child.GetComponent<WaypointPatrol>()?.SetMovementEnabled(false);
        var rb = child.GetComponent<Rigidbody>();
        if (rb) rb.isKinematic = true;

        child.transform.position = bench.transform.position;
        yield return new WaitForSeconds(4f);

        if (gameActive)
        {
            child.GetComponent<WaypointPatrol>()?.SetMovementEnabled(true);
            child.GetComponent<WaypointPatrol>()?.ResetToClosestWaypoint();
            if (rb) rb.isKinematic = false;
            bench.SetActive(false);
            childData[childIndex].isSitting = false;
        }
    }

    private bool IsInsideBench(GameObject child, GameObject bench)
    {
        var collider = bench.GetComponent<BoxCollider>();
        if (!collider) return false;

        // Check only X and Y coordinates, ignore Z to accommodate grabOffsetZ changes
        Vector3 childPos = child.transform.position;
        Bounds bounds = collider.bounds;

        return childPos.x >= bounds.min.x && childPos.x <= bounds.max.x &&
               childPos.y >= bounds.min.y && childPos.y <= bounds.max.y;
    }

    private void HandleTimeUp()
    {
        gameWon = childData.All(d => d.isSitting);
        Debug.Log(gameWon ? "Minigame won! All children seated." : "Minigame failed! Not all children seated.");

        if (gameWon)
        {
            benches.ForEach(b => b.SetActive(false));
            var boolTracker = BoolTracker.Find();
            if (boolTracker != null)
            {
                boolTracker.BusStation_stoppedBoys = true;
            }
        }
        else
        {
            ResumePatrolForChildren();
        }
    }

    private void ResumePatrolForChildren()
    {
        for (int i = 0; i < children.Count; i++)
        {
            if (childData[i].sitCoroutine != null) StopCoroutine(childData[i].sitCoroutine);
            childData[i].isSitting = false;

            var patrol = children[i].GetComponent<WaypointPatrol>();
            if (patrol)
            {
                patrol.SetMovementEnabled(true);
                patrol.ResetToClosestWaypoint();
            }

            var rb = children[i].GetComponent<Rigidbody>();
            if (rb) rb.isKinematic = false;
        }
    }

    private void OnDestroy()
    {
        OnTimeUp -= HandleTimeUp;
    }
}
