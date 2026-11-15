using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Makes an NPC follow a target using NavMeshAgent.
/// Provides configurable follow/stop distances and speed control.
/// Useful for companion NPCs or escort missions.
/// </summary>
public class NPCFollow : MonoBehaviour
{
    [Header("Follow Settings")]
    [Tooltip("Target to follow (usually player)")]
    [SerializeField] private Transform target;

    [Tooltip("Distance at which NPC starts following")]
    [SerializeField] private float followDistance = 2f;

    [Tooltip("Distance at which NPC stops moving (closer than followDistance)")]
    [SerializeField] private float stopDistance = 1.5f;

    [Tooltip("Movement speed")]
    [SerializeField] private float moveSpeed = 3.5f;

    [Header("References")]
    [Tooltip("NavMeshAgent for navigation (auto-assigned if null)")]
    [SerializeField] private NavMeshAgent agent;

    // Internal state
    private bool isFollowing;

    /// <summary>
    /// Whether the NPC is currently following
    /// </summary>
    public bool IsFollowing => isFollowing;

    /// <summary>
    /// Current follow target
    /// </summary>
    public Transform Target => target;

    private void Awake()
    {
        // Auto-assign NavMeshAgent if not set
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        // Configure NavMeshAgent
        if (agent != null)
        {
            agent.speed = moveSpeed;
            agent.updateRotation = false;
        }
    }

    private void Update()
    {
        // Only update if actively following with valid target and agent
        if (!isFollowing || target == null || agent == null)
            return;

        float distance = Vector3.Distance(transform.position, target.position);

        // Start following if too far away
        if (distance > followDistance)
        {
            agent.isStopped = false;
            agent.SetDestination(target.position);
        }
        // Stop if close enough
        else if (distance < stopDistance)
        {
            agent.isStopped = true;
        }
    }

    /// <summary>
    /// Starts following the specified target
    /// </summary>
    public void StartFollowing(Transform newTarget)
    {
        target = newTarget;
        isFollowing = true;

        if (agent != null)
        {
            agent.isStopped = false;
        }
    }

    /// <summary>
    /// Stops following and clears the path
    /// </summary>
    public void StopFollowing()
    {
        isFollowing = false;

        if (agent != null)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
    }

    /// <summary>
    /// Sets the distance at which NPC starts following
    /// </summary>
    public void SetFollowDistance(float distance)
    {
        followDistance = distance;
    }

    /// <summary>
    /// Sets the distance at which NPC stops moving
    /// Also updates NavMeshAgent stopping distance
    /// </summary>
    public void SetStopDistance(float distance)
    {
        stopDistance = distance;
        if (agent != null)
        {
            agent.stoppingDistance = distance;
        }
    }
}
