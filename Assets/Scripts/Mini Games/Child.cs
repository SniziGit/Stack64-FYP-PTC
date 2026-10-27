using UnityEngine;
using UnityEngine.AI;

public class Child : MonoBehaviour
{
    private NavMeshAgent agent;
    private Transform[] waypoints;
    private int currentWaypointIndex;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
    }

    public void StartPatrol(Transform[] path)
    {
        if (path == null || path.Length == 0)
            return;

        waypoints = path;
        currentWaypointIndex = 0;
        agent.SetDestination(waypoints[0].position);
    }

    void Update()
    {
        if (agent.enabled && waypoints != null && waypoints.Length > 0)
        {
            if (!agent.pathPending && agent.remainingDistance < 0.5f)
            {
                currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                agent.SetDestination(waypoints[currentWaypointIndex].position);
            }
        }
    }
}
