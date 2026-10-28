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
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        agent.updateRotation = false;

        GameObject[] allChildren = GameObject.FindGameObjectsWithTag("Child");
        Collider myCollider = GetComponent<Collider>();

        foreach (GameObject child in allChildren)
        {
            if (child != gameObject)
            {
                Collider otherCollider = child.GetComponent<Collider>();
                if (otherCollider != null)
                {
                    Physics.IgnoreCollision(myCollider, otherCollider, true);
                }
            }
        }
    }

    public void StartPatrol(Transform[] path)
    {
        if (path == null || path.Length == 0)
            return;

        waypoints = path;
        currentWaypointIndex = 0;
        agent.SetDestination(waypoints[0].position);
    }

    public void ResetToClosestWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0)
            return;

        float closestDistance = float.MaxValue;
        int closestIndex = 0;

        for (int i = 0; i < waypoints.Length; i++)
        {
            float distance = Vector3.Distance(transform.position, waypoints[i].position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestIndex = i;
            }
        }

        currentWaypointIndex = closestIndex;
        agent.SetDestination(waypoints[currentWaypointIndex].position);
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
