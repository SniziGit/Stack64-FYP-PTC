using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using LevelDirectorSystem;

/// <summary>
/// Handles NPC movement logic for the LevelDirector system.
///
/// This component is responsible for moving NPCs to target positions using either:
/// - NavMesh pathfinding (preferred for complex environments)
/// - Direct linear interpolation (for simple cutscenes or when NavMesh is unavailable)
///
/// FEATURES:
/// - Automatic NavMesh registration waiting
/// - Configurable arrival distance thresholds
/// - Snap-to-position option for instant placement
/// - Y-axis preservation for height control
/// - Timeout protection against hanging movements
///
/// The controller uses LevelDirectorConfig for default values but allows per-assignment overrides.
/// </summary>
public class NPCMovementController : MonoBehaviour
{
    [SerializeField] private LevelDirectorConfig config;

    private void Awake()
    {
        // Load default config if not assigned
        if (config == null)
        {
            config = Resources.Load<LevelDirectorConfig>("LevelDirectorConfig");
        }
    }

    /// <summary>
    /// Moves an NPC to a target position using the specified movement assignment.
    /// </summary>
    public IEnumerator MoveToPosition(MovementAssignmentData movementAssignment)
    {
        if (movementAssignment == null)
        {
            Debug.LogWarning("[NPCMovementController] MovementAssignment is null");
            yield break;
        }

        if (movementAssignment.npcCharacter == null)
        {
            Debug.LogWarning("[NPCMovementController] NPC character is null in MovementAssignment");
            yield break;
        }

        if (movementAssignment.targetTransform == null)
        {
            Debug.LogWarning("[NPCMovementController] Target Transform is null in MovementAssignment");
            yield break;
        }

        GameObject npc = movementAssignment.npcCharacter;
        Vector3 targetPos = movementAssignment.targetTransform.position;

        // Preserve Y axis if not overriding
        if (!movementAssignment.overrideY)
        {
            targetPos.y = npc.transform.position.y;
        }

        // Snap to position if enabled
        if (movementAssignment.snapToPosition)
        {
            if (config != null && config.logExecutionSteps)
                Debug.Log($"[NPCMovementController] NPC '{npc.name}' snapping to {movementAssignment.targetTransform.name} at {targetPos}");

            npc.transform.position = targetPos;

            // Set target rotation if specified
            if (movementAssignment.targetRotation != Vector3.zero)
            {
                npc.transform.rotation = Quaternion.Euler(movementAssignment.targetRotation);
            }

            yield break;
        }

        if (config != null && config.logExecutionSteps)
            Debug.Log($"[NPCMovementController] NPC '{npc.name}' moving to {movementAssignment.targetTransform.name} at {targetPos} (Y override: {movementAssignment.overrideY})");

        // Use NavMesh if available and enabled
        if (movementAssignment.useNavMesh)
        {
            NavMeshAgent agent = npc.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled)
            {
                // Wait for NavMesh registration
                float navmeshWait = 0f;
                float timeout = config != null ? config.navmeshRegistrationTimeout : 1f;
                while (!agent.isOnNavMesh && navmeshWait < timeout)
                {
                    navmeshWait += Time.deltaTime;
                    yield return null;
                }

                if (agent.isOnNavMesh)
                {
                    agent.SetDestination(targetPos);

                    float arrivalDistance = movementAssignment.arrivalDistance > 0 ? movementAssignment.arrivalDistance :
                        (config != null ? config.defaultArrivalDistance : 0.25f);

                    while (agent.pathPending || agent.remainingDistance > arrivalDistance)
                    {
                        yield return null;
                    }

                    agent.ResetPath();
                    if (config != null && config.logExecutionSteps)
                        Debug.Log($"[NPCMovementController] NPC '{npc.name}' arrived at target (NavMesh)");
                }
                else
                {
                    Debug.LogWarning($"[NPCMovementController] NPC '{npc.name}' could not register on NavMesh, falling back to direct movement");
                    yield return DirectMovementRoutine(npc, targetPos, movementAssignment);
                }
            }
            else
            {
                Debug.LogWarning($"[NPCMovementController] NPC '{npc.name}' has no NavMeshAgent, using direct movement");
                yield return DirectMovementRoutine(npc, targetPos, movementAssignment);
            }
        }
        else
        {
            // Direct movement (no NavMesh)
            yield return DirectMovementRoutine(npc, targetPos, movementAssignment);
        }

        // Set target rotation if specified
        if (movementAssignment.targetRotation != Vector3.zero)
        {
            npc.transform.rotation = Quaternion.Euler(movementAssignment.targetRotation);
        }

        if (config != null && config.logExecutionSteps)
            Debug.Log($"[NPCMovementController] NPC '{npc.name}' movement completed");
    }

    /// <summary>
    /// Direct movement without NavMesh (linear interpolation).
    /// </summary>
    private IEnumerator DirectMovementRoutine(GameObject npc, Vector3 targetPos, MovementAssignmentData movementAssignment)
    {
        float moveSpeed = config != null ? config.directMovementSpeed : 3f;
        float timeout = config != null ? config.directMovementTimeout : 2f;
        float startTime = Time.time;
        float arrivalDistance = movementAssignment.arrivalDistance > 0 ? movementAssignment.arrivalDistance :
            (config != null ? config.defaultArrivalDistance : 0.25f);

        while (Vector3.Distance(npc.transform.position, targetPos) > arrivalDistance)
        {
            if (Time.time - startTime > timeout)
            {
                Debug.LogWarning($"[NPCMovementController] Direct movement timeout for NPC '{npc.name}' to {targetPos}");
                break;
            }

            Vector3 direction = (targetPos - npc.transform.position).normalized;
            npc.transform.position += direction * moveSpeed * Time.deltaTime;
            yield return null;
        }

        npc.transform.position = targetPos;
        if (config != null && config.logExecutionSteps)
            Debug.Log($"[NPCMovementController] Direct movement completed for NPC '{npc.name}'");
    }

    /// <summary>
    /// Moves a character to a position with a simple lerp (for cutscenes).
    /// </summary>
    public IEnumerator MoveCharacterToPosition(GameObject character, Vector3 targetPosition, float duration = 2f)
    {
        if (character == null)
            yield break;

        NavMeshAgent agent = character.GetComponent<NavMeshAgent>();
        if (agent != null && agent.isOnNavMesh)
        {
            agent.SetDestination(targetPosition);
            agent.isStopped = false;

            // Wait until character reaches destination
            while (agent.pathPending || agent.remainingDistance > 0.5f)
            {
                yield return null;
            }

            agent.isStopped = true;
        }
        else
        {
            // Direct movement if no NavMeshAgent
            float elapsedTime = 0f;
            Vector3 startPosition = character.transform.position;
            float originalY = startPosition.y;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                Vector3 currentPos = Vector3.Lerp(startPosition, targetPosition, elapsedTime / duration);
                currentPos.y = originalY; // Preserve original height
                character.transform.position = currentPos;
                yield return null;
            }

            Vector3 finalPos = targetPosition;
            finalPos.y = originalY; // Preserve original height
            character.transform.position = finalPos;
        }
    }
}
