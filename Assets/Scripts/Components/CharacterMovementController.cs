using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Unified movement controller for characters.
/// Supports both NavMeshAgent navigation and direct transform-based movement.
/// Provides centralized control for enabling/disabling movement across different character types.
///
/// This replaces scattered movement logic across Player, NPC, and Child scripts.
/// </summary>
public class CharacterMovementController : MonoBehaviour
{
    [Header("Movement Type")]
    [Tooltip("Type of movement to use")]
    [SerializeField] private MovementType movementType = MovementType.NavMesh;

    [Header("NavMesh Settings")]
    [Tooltip("Auto-assign NavMeshAgent if not set")]
    [SerializeField] private NavMeshAgent navMeshAgent;

    [Tooltip("Movement speed for NavMeshAgent")]
    [SerializeField] private float navMeshSpeed = 3.5f;

    [Tooltip("Whether to update rotation automatically")]
    [SerializeField] private bool updateRotation = false;

    [Header("Direct Movement Settings")]
    [Tooltip("Movement speed for direct transform movement")]
    [SerializeField] private float directMoveSpeed = 2f;

    [Tooltip("Stop distance for direct movement")]
    [SerializeField] private float directStopDistance = 0.1f;

    // Internal state
    private Transform targetDestination;
    private bool isMoving;
    private Rigidbody rigidbody;

    public enum MovementType
    {
        NavMesh,
        Direct
    }

    /// <summary>
    /// Whether the character is currently moving
    /// </summary>
    public bool IsMoving => isMoving;

    /// <summary>
    /// Current movement type
    /// </summary>
    public MovementType CurrentMovementType => movementType;

    private void Awake()
    {
        // Cache components based on movement type
        if (movementType == MovementType.NavMesh)
        {
            if (navMeshAgent == null)
                navMeshAgent = GetComponent<NavMeshAgent>();

            if (navMeshAgent != null)
            {
                navMeshAgent.speed = navMeshSpeed;
                navMeshAgent.updateRotation = updateRotation;
            }
        }
        else
        {
            rigidbody = GetComponent<Rigidbody>();
        }
    }

    private void Update()
    {
        if (isMoving)
        {
            UpdateMovement();
        }
    }

    /// <summary>
    /// Sets the destination for movement
    /// For NavMesh: uses SetDestination
    /// For Direct: stores target for Update loop
    /// </summary>
    public void SetDestination(Vector3 destination)
    {
        if (movementType == MovementType.NavMesh)
        {
            if (navMeshAgent != null && navMeshAgent.enabled)
            {
                navMeshAgent.SetDestination(destination);
                isMoving = true;
            }
        }
        else
        {
            // For direct movement, we'll handle in Update
            // Store destination on a target object or use vector directly
            // For simplicity, we'll use a direct approach
            StartCoroutine(MoveToDirect(destination));
        }
    }

    /// <summary>
    /// Sets a Transform as the destination (for following)
    /// </summary>
    public void SetTarget(Transform target)
    {
        targetDestination = target;
        isMoving = true;

        if (movementType == MovementType.NavMesh && navMeshAgent != null)
        {
            navMeshAgent.isStopped = false;
        }
    }

    /// <summary>
    /// Stops all movement
    /// </summary>
    public void StopMovement()
    {
        isMoving = false;
        targetDestination = null;

        if (movementType == MovementType.NavMesh && navMeshAgent != null)
        {
            navMeshAgent.isStopped = true;
            navMeshAgent.ResetPath();
        }
    }

    /// <summary>
    /// Enables or disables movement capability
    /// </summary>
    public void SetMovementEnabled(bool enabled)
    {
        if (movementType == MovementType.NavMesh && navMeshAgent != null)
        {
            navMeshAgent.enabled = enabled;
        }

        if (!enabled)
        {
            isMoving = false;
        }
    }

    /// <summary>
    /// Updates movement based on current movement type
    /// </summary>
    private void UpdateMovement()
    {
        if (movementType == MovementType.NavMesh)
        {
            UpdateNavMeshMovement();
        }
        else
        {
            UpdateDirectMovement();
        }
    }

    /// <summary>
    /// Updates NavMesh-based movement
    /// Checks if destination reached and updates isMoving flag
    /// </summary>
    private void UpdateNavMeshMovement()
    {
        if (navMeshAgent == null || !navMeshAgent.enabled)
            return;

        // If following a target, continuously update destination
        if (targetDestination != null)
        {
            navMeshAgent.SetDestination(targetDestination.position);
        }

        // Check if destination reached
        if (!navMeshAgent.pathPending && navMeshAgent.remainingDistance < navMeshAgent.stoppingDistance)
        {
            isMoving = false;
        }
    }

    /// <summary>
    /// Coroutine for direct transform-based movement
    /// Moves towards destination using Vector3.MoveTowards
    /// </summary>
    private System.Collections.IEnumerator MoveToDirect(Vector3 destination)
    {
        isMoving = true;

        while (Vector3.Distance(transform.position, destination) > directStopDistance)
        {
            if (!isMoving)
                yield break;

            transform.position = Vector3.MoveTowards(transform.position, destination, directMoveSpeed * Time.deltaTime);
            yield return null;
        }

        isMoving = false;
    }

    /// <summary>
    /// Updates direct movement towards target destination
    /// Called from Update when following a Transform
    /// </summary>
    private void UpdateDirectMovement()
    {
        if (targetDestination == null)
            return;

        float distance = Vector3.Distance(transform.position, targetDestination.position);

        if (distance > directStopDistance)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetDestination.position, directMoveSpeed * Time.deltaTime);
        }
        else
        {
            isMoving = false;
        }
    }

    /// <summary>
    /// Gets the current velocity of the character
    /// Useful for animation triggers
    /// </summary>
    public Vector3 GetVelocity()
    {
        if (movementType == MovementType.NavMesh && navMeshAgent != null)
        {
            return navMeshAgent.velocity;
        }
        else if (rigidbody != null)
        {
            return rigidbody.linearVelocity;
        }

        return Vector3.zero;
    }

    /// <summary>
    /// Gets the speed magnitude
    /// Useful for determining if character is moving for animation
    /// </summary>
    public float GetSpeed()
    {
        return GetVelocity().magnitude;
    }

    /// <summary>
    /// Sets the movement speed
    /// </summary>
    public void SetSpeed(float speed)
    {
        if (movementType == MovementType.NavMesh && navMeshAgent != null)
        {
            navMeshAgent.speed = speed;
        }
        else
        {
            directMoveSpeed = speed;
        }
    }

    /// <summary>
    /// Warps the character to a position without pathfinding
    /// Useful for teleportation or resets
    /// </summary>
    public void WarpToPosition(Vector3 position)
    {
        if (movementType == MovementType.NavMesh && navMeshAgent != null)
        {
            navMeshAgent.Warp(position);
        }
        else
        {
            transform.position = position;
        }
    }
}
