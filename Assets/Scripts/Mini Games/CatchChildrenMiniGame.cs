using cherrydev;
using System.Collections;
using TMPro;
using UnityEngine;

public class CatchChildrenMiniGame : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject player;
    [SerializeField] private GameObject interactionIndicator;
    [SerializeField] private GameObject playerCinemachineCamera;
    [SerializeField] private GameObject miniGameCamera;
    [SerializeField] private GameObject MiniGameTrigger;
    private BoxCollider triggerCollider;

    [Header("Child & Waypoints")]
    [SerializeField] private GameObject Child1;
    [SerializeField] private GameObject Child2;
    public Transform[] child1Waypoints;
    public Transform[] child2Waypoints;

    [Header("Game Time")]
    [SerializeField] public float gameTime = 30f;
    [SerializeField] public GameObject miniGameCanvas;
    [SerializeField] public TextMeshProUGUI timerText;

    [Header("Sit Indicator")]
    [SerializeField] private GameObject sitIndicatorForChild1;
    [SerializeField] private GameObject sitIndicatorForChild2;

    [Header("Bus Stop Bench")]
    [SerializeField] private GameObject Bench1;
    [SerializeField] private GameObject Bench2;

    [Header("Dialogue References")]
    [SerializeField] private DialogBehaviour dialogBehaviour;       //YOU NEED THIS TO BIND THE FUNCTION IN THE DIALOGUE GRAPH

    [Header("Grab Offset")]
    [SerializeField] private float grabOffsetZ = 1.3f;

    private float currentTime;
    private bool gameActive;
    private GameObject heldChild;
    private ConfigurableJoint heldChildJoint;
    private Vector3 child1StartPosition;
    private Vector3 child2StartPosition;
    private Quaternion child1StartRotation;
    private Quaternion child2StartRotation;
    private bool child1Sitting;
    private bool child2Sitting;
    private bool child1DroppedOnBench;
    private bool child2DroppedOnBench;

    void Start()
    {
        Child1.SetActive(false);
        Child2.SetActive(false);
        Bench1.SetActive(false);
        Bench2.SetActive(false);
        child1StartPosition = Child1.transform.position;
        child2StartPosition = Child2.transform.position;
        child1StartRotation = Child1.transform.rotation;
        child2StartRotation = Child2.transform.rotation;
        child1DroppedOnBench = false;
        child2DroppedOnBench = false;

        dialogBehaviour.BindExternalFunction("StartMinigame", MinigameStart);
    }

    void Update()
    {
        if (gameActive)
        {
            currentTime -= Time.deltaTime;
            int seconds = Mathf.FloorToInt(currentTime);
            int milliseconds = Mathf.FloorToInt((currentTime - seconds) * 100);
            timerText.text = $"{seconds}:{milliseconds:00}";

            if (Input.GetMouseButton(0))
            {
                if (heldChild == null)
                {
                    Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                    RaycastHit hit;
                    if (Physics.Raycast(ray, out hit))
                    {
                        if (hit.collider.gameObject == Child1 || hit.collider.gameObject == Child2)
                        {
                            heldChild = hit.collider.gameObject;
                            heldChild.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
                            Rigidbody childRb = heldChild.GetComponent<Rigidbody>();
                            childRb.isKinematic = false;
                            childRb.constraints = RigidbodyConstraints.None;

                            heldChildJoint = heldChild.AddComponent<ConfigurableJoint>();
                            heldChildJoint.autoConfigureConnectedAnchor = false;
                            heldChildJoint.connectedAnchor = Vector3.zero;
                            heldChildJoint.xMotion = ConfigurableJointMotion.Locked;
                            heldChildJoint.yMotion = ConfigurableJointMotion.Locked;
                            heldChildJoint.zMotion = ConfigurableJointMotion.Locked;
                            heldChildJoint.angularXMotion = ConfigurableJointMotion.Locked;
                            heldChildJoint.angularYMotion = ConfigurableJointMotion.Locked;
                            heldChildJoint.angularZMotion = ConfigurableJointMotion.Free;

                            GameObject pivot = new GameObject("ChildPivot");

                            BoxCollider childCollider = heldChild.GetComponent<BoxCollider>();
                            if (childCollider != null)
                            {
                                Vector3 topEdgeLocal = childCollider.center + Vector3.up * (childCollider.size.y / 2f);
                                pivot.transform.position = heldChild.transform.TransformPoint(topEdgeLocal);
                            }
                            else
                            {
                                pivot.transform.position = heldChild.transform.position;
                            }

                            heldChildJoint.connectedBody = pivot.AddComponent<Rigidbody>();
                            heldChildJoint.connectedBody.isKinematic = true;

                            if (heldChild == Child1)
                            {
                                sitIndicatorForChild1.SetActive(true);
                                Bench1.SetActive(true);
                            }
                            if (heldChild == Child2)
                            {
                                sitIndicatorForChild2.SetActive(true);
                                Bench2.SetActive(true);
                            }
                        }
                    }
                }
                else
                {
                    Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                    RaycastHit hit;
                    if (Physics.Raycast(ray, out hit))
                    {
                        Vector3 newPos = hit.point;
                        newPos.z = grabOffsetZ;
                        newPos.y = Mathf.Clamp(newPos.y, 0.4f, 2.05f);
                        newPos.x = Mathf.Clamp(newPos.x, 1.70f, 16.0f);
                        heldChildJoint.connectedBody.transform.position = newPos;
                    }
                }
            }
            else if (heldChild != null)
            {
                Rigidbody childRb = heldChild.GetComponent<Rigidbody>();
                childRb.constraints = RigidbodyConstraints.FreezeRotation;
                heldChild.transform.rotation = Quaternion.Euler(0, 0, 0);

                if (heldChildJoint != null)
                {
                    if (heldChildJoint.connectedBody != null)
                    {
                        Destroy(heldChildJoint.connectedBody.gameObject);
                    }
                    Destroy(heldChildJoint);
                    heldChildJoint = null;
                }

                if (heldChild == Child1)
                {
                    sitIndicatorForChild1.SetActive(false);
                    if (IsInsideBench(heldChild, Bench1))
                    {
                        ChildReleasedOnBench(Child1, Bench1);
                    }
                    else
                    {
                        Bench1.SetActive(false);
                        heldChild.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = true;
                        heldChild.GetComponent<Rigidbody>().isKinematic = false;
                        heldChild.GetComponent<Child>().ResetToClosestWaypoint();
                    }
                }
                if (heldChild == Child2)
                {
                    sitIndicatorForChild2.SetActive(false);
                    if (IsInsideBench(heldChild, Bench2))
                    {
                        ChildReleasedOnBench(Child2, Bench2);
                    }
                    else
                    {
                        Bench2.SetActive(false);
                        heldChild.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = true;
                        heldChild.GetComponent<Rigidbody>().isKinematic = false;
                        heldChild.GetComponent<Child>().ResetToClosestWaypoint();
                    }
                }
                heldChild = null;
            }

            if (currentTime <= 0)
            {
                gameActive = false;
                playerCinemachineCamera.SetActive(true);
                miniGameCamera.SetActive(false);
                player.SetActive(true);
                interactionIndicator.SetActive(true);
                MiniGameTrigger.SetActive(true);
                player.GetComponent<Player>().canMove = true;
                miniGameCanvas.SetActive(false);
                Child1.SetActive(false);
                Child2.SetActive(false);
            }
            return;
        }
        triggerCollider = MiniGameTrigger.GetComponent<BoxCollider>();
    }

    public void MinigameStart()
    {
        Bounds bounds = triggerCollider.bounds;
        if (bounds.Contains(player.transform.position))
        {
            playerCinemachineCamera.SetActive(false);
            miniGameCamera.SetActive(true);
            player.SetActive(false);
            interactionIndicator.SetActive(false);
            MiniGameTrigger.SetActive(false);
            player.GetComponent<Player>().canMove = false;
            miniGameCanvas.SetActive(true);

            Child1.SetActive(true);
            Child2.SetActive(true);
            Child1.transform.position = child1StartPosition;
            Child2.transform.position = child2StartPosition;
            Child1.transform.rotation = child1StartRotation;
            Child2.transform.rotation = child2StartRotation;
            Child1.GetComponent<Child>().StartPatrol(child1Waypoints);
            Child2.GetComponent<Child>().StartPatrol(child2Waypoints);

            currentTime = gameTime;
            gameActive = true;
        }
    }
    public void ChildReleasedOnBench(GameObject child, GameObject bench)
    {
        if (child == Child1 && bench == Bench1 && !child1Sitting)
        {
            child1Sitting = true;
            child1DroppedOnBench = true;
            StartCoroutine(SitOnBenchCoroutine(Child1, Bench1, () =>
            {
                child1Sitting = false;
                child1DroppedOnBench = false;
            }));
        }
        else if (child == Child2 && bench == Bench2 && !child2Sitting)
        {
            child2Sitting = true;
            child2DroppedOnBench = true;
            StartCoroutine(SitOnBenchCoroutine(Child2, Bench2, () =>
            {
                child2Sitting = false;
                child2DroppedOnBench = false;
            }));
        }
    }

    IEnumerator SitOnBenchCoroutine(GameObject child, GameObject bench, System.Action onComplete)
    {
        child.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
        child.GetComponent<Rigidbody>().isKinematic = true;
        child.transform.position = bench.transform.position;

        yield return new WaitForSeconds(4f);

        child.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = true;
        child.GetComponent<Rigidbody>().isKinematic = false;
        child.GetComponent<Child>().ResetToClosestWaypoint();
        bench.SetActive(false);
        onComplete();
    }

    bool IsInsideBench(GameObject child, GameObject bench)
    {
        BoxCollider benchCollider = bench.GetComponent<BoxCollider>();
        if (benchCollider == null)
            return false;

        Bounds bounds = benchCollider.bounds;
        return bounds.Contains(child.transform.position);
    }
}
