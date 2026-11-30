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

    [Tooltip("Transform that holds passengers (same as PassengerManager's passengerHolder)")]
    [SerializeField] private Transform passengerHolder;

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

    private void LateUpdate()
    {
        if (!syncAgents || platform == null)
            return;

        // Calculate platform delta this frame
        Vector3 currentPosition = platform.transform.position;
        Quaternion currentRotation = platform.transform.rotation;

        Vector3 deltaPosition = currentPosition - previousPlatformPosition;
        Quaternion deltaRotation = currentRotation * Quaternion.Inverse(previousPlatformRotation);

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

            // Check if agent is still on the platform (child of passengerHolder)
            if (passengerHolder != null && agent.transform.parent != passengerHolder)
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

        // Warp agent to new position
        if (agent.isOnNavMesh)
        {
            agent.Warp(newPos);
        }
        else
        {
            // If not on NavMesh, just move transform
            agent.transform.position = newPos;
        }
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
    /// Automatically registers all NavMeshAgents that are children of passengerHolder
    /// </summary>
    public void RegisterAllPassengerAgents()
    {
        if (passengerHolder == null)
            return;

        NavMeshAgent[] allAgents = passengerHolder.GetComponentsInChildren<NavMeshAgent>();

        foreach (var agent in allAgents)
        {
            RegisterAgent(agent);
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
