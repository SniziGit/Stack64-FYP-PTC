using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

/// <summary>
/// Manages NavMeshAgent synchronization on a moving animated platform (bus, train, etc.).
/// Tracks platform movement each frame and applies deltas to agents on the platform
/// so they can navigate normally while the platform moves.
/// </summary>
public class PlatformManager : MonoBehaviour
{
    [Header("Platform References")]
    [Tooltip("The moving platform (bus, train, etc.) GameObject")]
    [SerializeField] private GameObject platform;

    [Header("Settings")]
    [Tooltip("Whether to synchronize agents on the platform")]
    [SerializeField] private bool syncAgents = true;

    [Tooltip("Layers to check for NavMeshAgents")]
    [SerializeField] private LayerMask agentLayer = -1;

    // Track platform position/rotation from previous frame
    private Vector3 previousPlatformPosition;
    private Quaternion previousPlatformRotation;

    // Track all agents currently on the platform
    private Dictionary<NavMeshAgent, AgentData> platformAgents = new Dictionary<NavMeshAgent, AgentData>();

    private struct AgentData
    {
        public Vector3 localPosition;  // Position relative to platform
        public Quaternion localRotation;  // Rotation relative to platform
    }

    private void Awake()
    {
        if (platform == null)
        {
            platform = gameObject;
        }

        // Initialize previous platform state
        previousPlatformPosition = platform.transform.position;
        previousPlatformRotation = platform.transform.rotation;
    }

    private void FixedUpdate()
    {
        if (!syncAgents || platform == null)
            return;

        // Calculate platform delta this frame
        Vector3 currentPosition = platform.transform.position;
        Quaternion currentRotation = platform.transform.rotation;

        Vector3 deltaPosition = currentPosition - previousPlatformPosition;
        Quaternion deltaRotation = currentRotation * Quaternion.Inverse(previousPlatformRotation);

        // Debug: Always log agent count
        if (platformAgents.Count > 0)
        {
            Debug.Log($"PlatformManager: Tracking {platformAgents.Count} agents, delta: {deltaPosition}");
        }

        // Update tracked agents only if platform moved significantly
        if (deltaPosition.sqrMagnitude > 0.0001f || deltaRotation != Quaternion.identity)
        {
            UpdatePlatformAgents(deltaPosition, deltaRotation);
        }

        // Store current state for next frame
        previousPlatformPosition = currentPosition;
        previousPlatformRotation = currentRotation;
    }

    /// <summary>
    /// Updates all agents on the platform with the platform's movement delta
    /// </summary>
    private void UpdatePlatformAgents(Vector3 deltaPosition, Quaternion deltaRotation)
    {
        // If platform didn't move, skip
        if (deltaPosition.sqrMagnitude < 0.0001f && deltaRotation == Quaternion.identity)
            return;

        // Debug: Log platform movement
        if (deltaPosition.sqrMagnitude > 0.0001f)
        {
            Debug.Log($"PlatformManager: Platform moved by {deltaPosition}");
        }

        List<NavMeshAgent> agentsToRemove = new List<NavMeshAgent>();

        foreach (var kvp in platformAgents)
        {
            NavMeshAgent agent = kvp.Key;

            // Check if agent still exists and is valid
            if (agent == null || !agent.enabled || !agent.gameObject.activeInHierarchy)
            {
                agentsToRemove.Add(agent);
                continue;
            }

            // Apply platform movement to agent
            ApplyPlatformDeltaToAgent(agent, deltaPosition, deltaRotation);
        }

        // Remove invalid agents
        foreach (var agent in agentsToRemove)
        {
            platformAgents.Remove(agent);
        }
    }

    /// <summary>
    /// Applies platform delta movement and rotation to a single agent
    /// </summary>
    private void ApplyPlatformDeltaToAgent(NavMeshAgent agent, Vector3 deltaPosition, Quaternion deltaRotation)
    {
        // Get current world position
        Vector3 currentPos = agent.transform.position;

        // Apply linear movement
        Vector3 newPos = currentPos + deltaPosition;

        // Apply rotation around platform pivot
        if (deltaRotation != Quaternion.identity)
        {
            Vector3 relativePos = currentPos - platform.transform.position;
            Vector3 rotatedRelativePos = deltaRotation * relativePos;
            newPos = platform.transform.position + rotatedRelativePos;

            // Also rotate the agent's orientation
            agent.transform.rotation = deltaRotation * agent.transform.rotation;
        }

        // Store current destination if agent has one
        bool hasDestination = agent.hasPath;
        Vector3? oldDestination = hasDestination ? (Vector3?)agent.destination : null;

        // Stop agent temporarily to prevent fighting the warp
        bool wasStopped = agent.isStopped;
        agent.isStopped = true;

        // Warp agent to new position
        if (agent.isOnNavMesh)
        {
            agent.Warp(newPos);

            // Update destination if agent had one
            if (hasDestination && oldDestination.HasValue)
            {
                Vector3 newDestination = oldDestination.Value + deltaPosition;
                if (deltaRotation != Quaternion.identity)
                {
                    Vector3 relativeDest = oldDestination.Value - platform.transform.position;
                    Vector3 rotatedDest = deltaRotation * relativeDest;
                    newDestination = platform.transform.position + rotatedDest;
                }
                agent.SetDestination(newDestination);
            }

            Debug.Log($"PlatformManager: Warped {agent.gameObject.name} from {currentPos} to {newPos}");
        }
        else
        {
            // If not on NavMesh, just move transform
            agent.transform.position = newPos;
            Debug.Log($"PlatformManager: Moved {agent.gameObject.name} (not on NavMesh) from {currentPos} to {newPos}");
        }

        // Restore stopped state (keep it stopped to prevent auto-movement fighting)
        // If the agent needs to move, external code should call agent.isStopped = false
    }

    /// <summary>
    /// Registers an agent to be synchronized with the platform
    /// Call this when an agent boards the vehicle
    /// </summary>
    public void RegisterAgent(NavMeshAgent agent)
    {
        if (agent == null)
            return;

        if (!platformAgents.ContainsKey(agent))
        {
            platformAgents[agent] = new AgentData
            {
                localPosition = agent.transform.localPosition,
                localRotation = agent.transform.localRotation
            };

            Debug.Log($"PlatformManager: Registered {agent.gameObject.name}");
        }
    }

    /// <summary>
    /// Unregisters an agent from platform synchronization
    /// Call this when an agent disembarks the vehicle
    /// </summary>
    public void UnregisterAgent(NavMeshAgent agent)
    {
        if (agent != null && platformAgents.ContainsKey(agent))
        {
            platformAgents.Remove(agent);
            Debug.Log($"PlatformManager: Unregistered {agent.gameObject.name}");
        }
    }

    /// <summary>
    /// Clears all registered agents
    /// </summary>
    public void ClearAllAgents()
    {
        platformAgents.Clear();
    }

    /// <summary>
    /// Gets the count of currently registered agents
    /// </summary>
    public int RegisteredAgentCount => platformAgents.Count;
}
