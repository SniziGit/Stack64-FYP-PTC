using TMPro;
using UnityEngine;

public class CatchChildrenMiniGame : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject player;
    [SerializeField] private GameObject playerCinemachineCamera;
    [SerializeField] private GameObject miniGameCamera;
    [SerializeField] private GameObject MiniGameTrigger;

    [Header("Child & Waypoints")]
    [SerializeField] private GameObject Child1;
    [SerializeField] private GameObject Child2;
    public Transform[] child1Waypoints;
    public Transform[] child2Waypoints;

    [Header("Game Time")]
    [SerializeField] public float gameTime = 30f;
    [SerializeField] public GameObject miniGameCanvas;
    [SerializeField] public TextMeshProUGUI timerText;

    private float currentTime;
    private bool gameActive;
    private GameObject heldChild;
    private Vector3 child1StartPosition;
    private Vector3 child2StartPosition;
    private Quaternion child1StartRotation;
    private Quaternion child2StartRotation;

    void Start()
    {
        Child1.SetActive(false);
        Child2.SetActive(false);
        child1StartPosition = Child1.transform.position;
        child2StartPosition = Child2.transform.position;
        child1StartRotation = Child1.transform.rotation;
        child2StartRotation = Child2.transform.rotation;        
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Child"))
        {
            Physics.IgnoreCollision(
                GetComponent<Collider>(),
                collision.collider,
                true
            );
        }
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
                            heldChild.GetComponent<Rigidbody>().isKinematic = true;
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
                        newPos.z = heldChild.transform.position.z;
                        newPos.z = Mathf.Min(newPos.z, 1.26f); //Clamp Z axis of child gameobject when picked up so that it does not go behind the bus stop
                        heldChild.transform.position = newPos;
                    }
                }
            }
            else if (heldChild != null)
            {
                heldChild.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = true;
                heldChild.GetComponent<Rigidbody>().isKinematic = false;
                heldChild.GetComponent<Child>().ResetToClosestWaypoint();
                heldChild = null;
            }

            if (currentTime <= 0)
            {
                gameActive = false;
                playerCinemachineCamera.SetActive(true);
                miniGameCamera.SetActive(false);
                player.SetActive(true);
                MiniGameTrigger.SetActive(true);
                player.GetComponent<Player>().canMove = true;
                miniGameCanvas.SetActive(false);
                Child1.SetActive(false);
                Child2.SetActive(false);
            }
            return;
        }

        BoxCollider triggerCollider = MiniGameTrigger.GetComponent<BoxCollider>();
        if (triggerCollider != null && Input.GetKeyDown(KeyCode.Space))
        {
            Bounds bounds = triggerCollider.bounds;
            if (bounds.Contains(player.transform.position))
            {
                playerCinemachineCamera.SetActive(false);
                miniGameCamera.SetActive(true);
                player.SetActive(false);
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
    }
}
