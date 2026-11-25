using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Unified follow-target movement for NPCs using NavMeshAgent.
/// Moves toward the target when beyond followDistance, stops inside
/// stopDistance, and holds state in between (hysteresis).
///
/// Also drives the SpriteAnimator walk state automatically when present.
/// Useful for companion NPCs, escort missions, and storyline followers.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class NPCFollow : MonoBehaviour
{
    [Header("Follow Settings")]
    [Tooltip("Target to follow (usually player)")]
    [SerializeField] private Transform target;

    [Tooltip("Distance at which NPC starts following")]
    [SerializeField] private float followDistance = 4f;

    [Tooltip("Distance at which NPC stops moving")]
    [SerializeField] private float stopDistance = 3f;

    [Tooltip("Movement speed")]
    [SerializeField] private float moveSpeed = 3.5f;

    [Header("References")]
    [Tooltip("NavMeshAgent for navigation (auto-assigned if null)")]
    [SerializeField] private NavMeshAgent agent;

    [Tooltip("SpriteAnimator for walk animation (auto-assigned if null)")]
    [SerializeField] private SpriteAnimator spriteAnimator;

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
        // Auto-assign components if not set
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (spriteAnimator == null)
            spriteAnimator = GetComponent<SpriteAnimator>();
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
        // Only update if actively following with a valid, usable agent
        if (!isFollowing || target == null || agent == null || !agent.enabled || !agent.isOnNavMesh)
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

        if (spriteAnimator != null)
            spriteAnimator.SetMovingFromAgent(agent);
    }

    /// <summary>
    /// Starts following the specified target
    /// </summary>
    public void StartFollowing(Transform newTarget)
    {
        target = newTarget;
        isFollowing = true;
        SeatManager.Instance?.RegisterFollower(gameObject);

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
        SeatManager.Instance?.UnregisterFollower(gameObject);

        if (agent != null)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        if (spriteAnimator != null)
            spriteAnimator.SetMoving(false);
    }

    private void OnEnable()
    {
        if (isFollowing)
            SeatManager.Instance?.RegisterFollower(gameObject);
    }

    private void OnDisable()
    {
        SeatManager.Instance?.UnregisterFollower(gameObject);
    }

    private void OnDestroy()
    {
        SeatManager.Instance?.UnregisterFollower(gameObject);
    }

    /// <summary>
    /// Sets follow and stop distances without touching NavMeshAgent.stoppingDistance.
    /// Use when the agent's stopping distance is managed elsewhere.
    /// </summary>
    public void SetFollowRange(float follow, float stop)
    {
        followDistance = follow;
        stopDistance = stop;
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

    /// <summary>
    /// Sets the movement speed
    /// </summary>
    public void SetMoveSpeed(float speed)
    {
        moveSpeed = speed;
        if (agent != null)
        {
            agent.speed = speed;
        }
    }
}
