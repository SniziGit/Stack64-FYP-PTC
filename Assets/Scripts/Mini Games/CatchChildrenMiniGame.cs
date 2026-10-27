using UnityEngine;

public class CatchChildrenMiniGame : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject player;
    [SerializeField] private GameObject playerCinemachineCamera;
    [SerializeField] private GameObject MiniGameTrigger;

    [Header("Child & Waypoints")]
    [SerializeField] private GameObject Child1;
    [SerializeField] private GameObject Child2;
    [SerializeField] private Transform[] child1Waypoints;
    [SerializeField] private Transform[] child2Waypoints;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
