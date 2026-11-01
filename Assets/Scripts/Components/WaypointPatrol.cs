using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Handles waypoint-based patrol navigation using NavMeshAgent.
/// Supports looping through waypoints and resetting to closest waypoint.
///
/// Use this for NPCs, enemies, or any character that needs to follow a predefined path.
/// </summary>
public class WaypointPatrol : MonoBehaviour
{
    [Header("Patrol Settings")]
    [Tooltip("Array of waypoints to patrol between")]
    [SerializeField] private Transform[] waypoints;

    [Tooltip("Distance threshold to consider waypoint reached")]
    [SerializeField] private float waypointThreshold = 0.5f;

    [Tooltip("Whether to loop back to first waypoint after reaching the last")]
    [SerializeField] private bool loopPatrol = true;

    [Tooltip("Whether to ignore collision with other tagged objects")]
    [SerializeField] private bool ignoreCollisionWithTagged = true;

    [Tooltip("Tag of objects to ignore collision with")]
    [SerializeField] private string ignoreTag = "Child";

    // Internal state
    private NavMeshAgent agent;
    private int currentWaypointIndex;
    private bool isPatrolling;

    /// <summary>
    /// Whether the agent is currently patrolling
    /// </summary>
    public bool IsPatrolling => isPatrolling;

    /// <summary>
    /// Current waypoint index
    /// </summary>
    public int CurrentWaypointIndex => currentWaypointIndex;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (agent != null)
        {
            // Disable obstacle avoidance for simpler, predictable movement
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            agent.updateRotation = false;
        }

        // Set up collision ignoring if enabled
        if (ignoreCollisionWithTagged)
        {
            SetupCollisionIgnoring();
        }
        if (waypoints != null && waypoints.Length > 0 && !isPatrolling)
        {
            StartPatrol(waypoints);
        }
    }

    private void Update()
    {
        if (isPatrolling && agent != null && agent.enabled)
        {
            UpdatePatrol();
        }
    }

    /// <summary>
    /// Starts patrolling through the waypoint array
    /// </summary>
    public void StartPatrol(Transform[] path)
    {
        if (path == null || path.Length == 0)
        {
            Debug.LogWarning("WaypointPatrol: No waypoints provided", this);
            return;
        }

        waypoints = path;
        currentWaypointIndex = 0;
        isPatrolling = true;

        if (agent != null && agent.enabled)
        {
            agent.SetDestination(waypoints[0].position);
        }
    }

    /// <summary>
    /// Stops patrolling (agent will stay at current position)
    /// </summary>
    public void StopPatrol()
    {
        isPatrolling = false;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }
    }

    /// <summary>
    /// Resets agent to the closest waypoint and resumes patrol
    /// Useful after the agent has been moved or teleported
    /// </summary>
    public void ResetToClosestWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0)
            return;

        int closestIndex = FindClosestWaypointIndex();
        currentWaypointIndex = closestIndex;
        isPatrolling = true;

        if (agent != null && agent.enabled)
        {
            agent.SetDestination(waypoints[currentWaypointIndex].position);
        }
    }

    /// <summary>
    /// Finds the index of the closest waypoint to the agent's current position
    /// </summary>
    private int FindClosestWaypointIndex()
    {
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

        return closestIndex;
    }

    /// <summary>
    /// Updates patrol logic - moves to next waypoint when current is reached
    /// </summary>
    private void UpdatePatrol()
    {
        if (waypoints == null || waypoints.Length == 0)
            return;

        // Check if agent has reached current waypoint
        if (!agent.pathPending && agent.remainingDistance < waypointThreshold)
        {
            MoveToNextWaypoint();
        }
    }

    /// <summary>
    /// Advances to the next waypoint in the array
    /// Handles looping or stopping based on settings
    /// </summary>
    private void MoveToNextWaypoint()
    {
        if (loopPatrol)
        {
            // Loop back to start after reaching end
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
        }
        else
        {
            // Stop at last waypoint
            if (currentWaypointIndex < waypoints.Length - 1)
            {
                currentWaypointIndex++;
            }
            else
            {
                isPatrolling = false;
                return;
            }
        }

        agent.SetDestination(waypoints[currentWaypointIndex].position);
    }

    /// <summary>
    /// Sets up collision ignoring with objects of the specified tag
    /// Prevents NPCs from colliding with each other
    /// </summary>
    private void SetupCollisionIgnoring()
    {
        Collider myCollider = GetComponent<Collider>();
        if (myCollider == null)
            return;

        GameObject[] taggedObjects = GameObject.FindGameObjectsWithTag(ignoreTag);

        foreach (GameObject obj in taggedObjects)
        {
            if (obj != gameObject)
            {
                Collider otherCollider = obj.GetComponent<Collider>();
                if (otherCollider != null)
                {
                    Physics.IgnoreCollision(myCollider, otherCollider, true);
                }
            }
        }
    }

    /// <summary>
    /// Sets a new set of waypoints for patrol
    /// </summary>
    public void SetWaypoints(Transform[] newWaypoints)
    {
        waypoints = newWaypoints;
        if (isPatrolling)
        {
            currentWaypointIndex = 0;
            if (agent != null && agent.enabled && waypoints.Length > 0)
            {
                agent.SetDestination(waypoints[0].position);
            }
        }
    }

    /// <summary>
    /// Gets the current target waypoint
    /// </summary>
    public Transform GetCurrentWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0)
            return null;

        return waypoints[currentWaypointIndex];
    }

    /// <summary>
    /// Forces the agent to move to a specific waypoint index
    /// </summary>
    public void GoToWaypoint(int index)
    {
        if (waypoints == null || index < 0 || index >= waypoints.Length)
            return;

        currentWaypointIndex = index;
        isPatrolling = true;

        if (agent != null && agent.enabled)
        {
            agent.SetDestination(waypoints[currentWaypointIndex].position);
        }
    }

    /// <summary>
    /// Re-enables NavMeshAgent navigation
    /// Useful after it was disabled for physics interaction
    /// </summary>
    public void ReenableNavigation()
    {
        if (agent != null)
        {
            agent.enabled = true;
        }
    }

    /// <summary>
    /// Enables or disables movement capability
    /// </summary>
    public void SetMovementEnabled(bool enabled)
    {
        if (agent != null)
        {
            agent.enabled = enabled;
        }

        if (!enabled)
        {
            isPatrolling = false;
        }
    }
}
