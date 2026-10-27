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
    [SerializeField] private Transform[] child1Waypoints;
    [SerializeField] private Transform[] child2Waypoints;

    void Start()
    {
        Child1.SetActive(false);
        Child2.SetActive(false);
    }

    void Update()
    {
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

                Child1.SetActive(true);
                Child2.SetActive(true);
                Child1.GetComponent<Child>().StartPatrol(child1Waypoints);
                Child2.GetComponent<Child>().StartPatrol(child2Waypoints);
            }
        }
    }
}
