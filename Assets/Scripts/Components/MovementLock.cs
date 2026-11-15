using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Locks and restores all movement/physics on a character in one call.
/// Snapshots Rigidbody, NavMeshAgent, NPCFollow, and Player movement state
/// on Lock(), then restores them on Unlock().
///
/// Use for seating, cutscenes, minigames, or any scripted sequence that
/// must temporarily freeze a character. Safe to call Lock() twice —
/// the original snapshot is preserved until Unlock().
/// </summary>
[DisallowMultipleComponent]
public class MovementLock : MonoBehaviour
{
    /// <summary>Whether the character is currently locked</summary>
    public bool IsLocked { get; private set; }

    // Snapshot state
    private bool hasSnapshot;
    private bool playerCanMove;
    private bool npcFollowEnabled;
    private Rigidbody rb;
    private bool rbIsKinematic;
    private bool rbUseGravity;
    private Vector3 rbVelocity;
    private Vector3 rbAngularVelocity;
    private NavMeshAgent agent;
    private bool agentUpdatePosition;
    private bool agentUpdateRotation;
    private bool agentIsStopped;

    /// <summary>
    /// Gets the MovementLock on the GameObject, adding one if missing.
    /// </summary>
    public static MovementLock GetOrAdd(GameObject character)
    {
        MovementLock lockComponent = character.GetComponent<MovementLock>();
        if (lockComponent == null)
        {
            lockComponent = character.AddComponent<MovementLock>();
        }
        return lockComponent;
    }

    /// <summary>
    /// Freezes all movement and physics, remembering the prior state.
    /// No-op if already locked.
    /// </summary>
    public void Lock()
    {
        if (IsLocked)
            return;

        IsLocked = true;

        // Disable player movement
        Player player = GetComponent<Player>();
        if (player != null)
        {
            playerCanMove = player.canMove;
            player.canMove = false;
        }

        // Disable NPC follow movement
        NPCFollow npcFollow = GetComponent<NPCFollow>();
        if (npcFollow != null)
        {
            npcFollowEnabled = npcFollow.enabled;
            npcFollow.enabled = false;
        }

        // Disable Rigidbody physics
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rbIsKinematic = rb.isKinematic;
            rbUseGravity = rb.useGravity;
            rbVelocity = rb.linearVelocity;
            rbAngularVelocity = rb.angularVelocity;

            rb.useGravity = false;
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // Disable NavMeshAgent movement (keeps agent enabled but frozen)
        agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agentUpdatePosition = agent.updatePosition;
            agentUpdateRotation = agent.updateRotation;
            agentIsStopped = agent.isStopped;

            agent.isStopped = true;
            agent.ResetPath();
            agent.updatePosition = false;
            agent.updateRotation = false;
        }

        hasSnapshot = true;
    }

    /// <summary>
    /// Restores the state captured by Lock(). No-op if not locked.
    /// </summary>
    public void Unlock()
    {
        if (!IsLocked || !hasSnapshot)
            return;

        IsLocked = false;
        hasSnapshot = false;

        // Restore player movement
        Player player = GetComponent<Player>();
        if (player != null)
        {
            player.canMove = playerCanMove;
        }

        // Restore NPC follow movement
        NPCFollow npcFollow = GetComponent<NPCFollow>();
        if (npcFollow != null)
        {
            npcFollow.enabled = npcFollowEnabled;
        }

        // Restore NavMeshAgent (warp to current position first)
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.Warp(transform.position);
            agent.updatePosition = agentUpdatePosition;
            agent.updateRotation = agentUpdateRotation;
            agent.isStopped = agentIsStopped;
        }
        agent = null;

        // Restore Rigidbody
        if (rb != null)
        {
            rb.useGravity = rbUseGravity;
            rb.isKinematic = rbIsKinematic;

            if (!rb.isKinematic)
            {
                rb.linearVelocity = rbVelocity;
                rb.angularVelocity = rbAngularVelocity;
            }
            else
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
        rb = null;
    }

    private void OnDestroy()
    {
        // If destroyed while locked, best-effort restore isn't possible —
        // just clear state so a stale snapshot can't be reused.
        IsLocked = false;
        hasSnapshot = false;
    }
}
