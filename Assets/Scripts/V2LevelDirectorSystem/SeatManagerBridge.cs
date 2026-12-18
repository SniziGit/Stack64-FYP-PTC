using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using LevelDirectorSystem;

/// <summary>
/// Bridge between LevelDirector and SeatManager for seat assignment and management.
///
/// This component handles the complete seating workflow:
/// 1. Pathfinding to the seat position
/// 2. Physics component management (disabling NavMeshAgent, Rigidbody, CharacterController)
/// 3. Position and rotation adjustments
/// 4. Scale normalization
///
/// When an NPC exits a seat, it re-enables all physics components and unparents from the seat.
///
/// The system uses LevelDirectorConfig for default values (scale, rotation) but allows per-assignment offsets.
/// </summary>
public class SeatManagerBridge : MonoBehaviour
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
    /// Assigns an NPC to a seat, including pathfinding and physics setup.
    /// </summary>
    public IEnumerator AssignToSeat(SeatAssignmentData seatAssignment)
    {
        if (seatAssignment == null)
        {
            Debug.LogWarning("[SeatManagerBridge] SeatAssignment is null");
            yield break;
        }

        if (seatAssignment.npcCharacter == null)
        {
            Debug.LogWarning("[SeatManagerBridge] NPC character is null in SeatAssignment");
            yield break;
        }

        if (seatAssignment.seatObject == null)
        {
            Debug.LogWarning("[SeatManagerBridge] Seat object is null in SeatAssignment");
            yield break;
        }

        GameObject npc = seatAssignment.npcCharacter;
        GameObject seat = seatAssignment.seatObject;
        Vector3 offset = seatAssignment.seatOffset;

        Vector3 targetPosition = GetSeatSnapPosition(seat) + offset;
        NavMeshAgent agent = npc.GetComponent<NavMeshAgent>();

        if (config != null && config.logExecutionSteps)
            Debug.Log($"[SeatManagerBridge] NPC '{npc.name}' pathfinding to seat at {targetPosition}");

        // Wait for a freshly-activated agent to register on the NavMesh
        float navmeshWait = 0f;
        float timeout = config != null ? config.navmeshRegistrationTimeout : 1f;
        while (agent != null && agent.enabled && !agent.isOnNavMesh && navmeshWait < timeout)
        {
            navmeshWait += Time.deltaTime;
            yield return null;
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.SetDestination(targetPosition);

            while (agent.pathPending || agent.remainingDistance > 0.25f)
            {
                yield return null;
            }

            agent.ResetPath();
            if (config != null && config.logExecutionSteps)
                Debug.Log($"[SeatManagerBridge] NPC '{npc.name}' arrived at seat");
        }

        // Position at the seat position with offset
        npc.transform.position = targetPosition;

        // Apply seated rotation from config
        Vector3 seatedRotation = config != null ? config.seatedRotation : new Vector3(0, 90, 0);
        npc.transform.rotation = Quaternion.Euler(seatedRotation);

        // Reset scale from config
        float scale = config != null ? config.defaultCharacterScale : 0.3636f;
        npc.transform.localScale = new Vector3(scale, scale, scale);

        // Disable the agent since it's now seated
        if (agent != null)
            agent.enabled = false;

        // Disable Rigidbody gravity if present
        Rigidbody rb = npc.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
        }

        // Disable CharacterController if present
        CharacterController cc = npc.GetComponent<CharacterController>();
        if (cc != null)
        {
            cc.enabled = false;
        }

        if (config != null && config.logExecutionSteps)
            Debug.Log($"[SeatManagerBridge] NPC '{npc.name}' successfully seated on '{seat.name}'");
    }

    /// <summary>
    /// Removes an NPC from a seat, re-enabling physics components.
    /// </summary>
    public IEnumerator ExitSeat(SeatAssignmentData seatAssignment)
    {
        if (seatAssignment == null)
        {
            Debug.LogWarning("[SeatManagerBridge] SeatAssignment is null");
            yield break;
        }

        if (seatAssignment.npcCharacter == null)
        {
            Debug.LogWarning("[SeatManagerBridge] NPC character is null in SeatAssignment");
            yield break;
        }

        if (seatAssignment.seatObject == null)
        {
            Debug.LogWarning("[SeatManagerBridge] Seat object is null in SeatAssignment");
            yield break;
        }

        GameObject npc = seatAssignment.npcCharacter;
        GameObject seat = seatAssignment.seatObject;

        // Re-enable physics components
        NavMeshAgent agent = npc.GetComponent<NavMeshAgent>();
        Rigidbody rb = npc.GetComponent<Rigidbody>();
        CharacterController cc = npc.GetComponent<CharacterController>();

        if (agent != null)
            agent.enabled = true;

        if (rb != null)
            rb.isKinematic = false;

        if (cc != null)
            cc.enabled = true;

        // Unparent from seat
        npc.transform.SetParent(null, worldPositionStays: true);

        // Reset scale from config
        float scale = config != null ? config.defaultCharacterScale : 0.3636f;
        npc.transform.localScale = new Vector3(scale, scale, scale);

        if (config != null && config.logExecutionSteps)
            Debug.Log($"[SeatManagerBridge] NPC '{npc.name}' exited seat '{seat.name}'");

        yield return null;
    }

    /// <summary>
    /// Gets the snap position for a seat (center of BoxCollider in world space).
    /// </summary>
    private Vector3 GetSeatSnapPosition(GameObject seat)
    {
        Vector3 position = seat.transform.position;

        BoxCollider collider = seat.GetComponent<BoxCollider>();
        if (collider != null)
        {
            position = seat.transform.TransformPoint(collider.center);
        }

        return position;
    }
}
