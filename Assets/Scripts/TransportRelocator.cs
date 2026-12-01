using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class TransportRelocator : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The vehicle/bus GameObject to relocate")]
    [SerializeField] private GameObject vehicle;

    [Tooltip("The player GameObject (to set Y rotation to 0 after relocation)")]
    [SerializeField] private GameObject player;

    [Header("Target")]
    [Tooltip("Target Transform to move the vehicle to")]
    [SerializeField] private Transform targetTransform;

    [Header("Settings")]
    [Tooltip("Should this relocate the vehicle on Start?")]
    [SerializeField] private bool relocateOnStart = false;

    [Tooltip("Should children maintain their local positions relative to the vehicle?")]
    [SerializeField] private bool preserveChildLocalPositions = true;

    [Tooltip("Delay in seconds before re-enabling NavMeshAgents after relocation")]
    [SerializeField] private float navMeshReenableDelay = 0.1f;

    [Tooltip("Max distance to search for valid NavMesh when re-enabling agents")]
    [SerializeField] private float navMeshSearchRadius = 5f;

    [Header("Edit Mode Preview")]
    [Tooltip("Enable to preview the relocation in Scene View (Edit Mode only)")]
    [SerializeField] private bool previewInEditMode = false;

    [Tooltip("Original position to return to when preview is disabled (leave zero to auto-detect)")]
    [SerializeField] private Vector3 originalPosition = Vector3.zero;

    [Tooltip("Original rotation to return to when preview is disabled (leave identity to auto-detect)")]
    [SerializeField] private Quaternion originalRotation = Quaternion.identity;

    private void Start()
    {
        if (relocateOnStart && targetTransform != null)
        {
            Relocate();
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (vehicle == null || targetTransform == null)
            return;

        // Store original position on first run if not manually set
        if (originalPosition == Vector3.zero && originalRotation == Quaternion.identity)
        {
            originalPosition = vehicle.transform.position;
            originalRotation = vehicle.transform.rotation;
        }

        // Preview or reset based on the bool
        if (previewInEditMode)
        {
            vehicle.transform.position = targetTransform.position;
            vehicle.transform.rotation = targetTransform.rotation;
        }
        else
        {
            vehicle.transform.position = originalPosition;
            vehicle.transform.rotation = originalRotation;
        }
    }

    /// <summary>
    /// Manually set the original position and rotation from the vehicle's current transform
    /// Call this from the Inspector context menu
    /// </summary>
    [ContextMenu("Set Original From Current")]
    private void SetOriginalFromCurrent()
    {
        if (vehicle != null)
        {
            originalPosition = vehicle.transform.position;
            originalRotation = vehicle.transform.rotation;
            Debug.Log($"[TransportRelocator] Original position set to: {originalPosition}");
        }
    }
#endif

    /// <summary>
    /// Relocates the vehicle and all its children to the target transform's position and rotation.
    /// </summary>
    public void Relocate()
    {
        if (vehicle == null)
        {
            Debug.LogError("[TransportRelocator] Vehicle reference is null!");
            return;
        }

        if (targetTransform == null)
        {
            Debug.LogError("[TransportRelocator] Target Transform is null!");
            return;
        }

        StartCoroutine(RelocateCoroutine());
    }

    private IEnumerator RelocateCoroutine()
    {
        // Disable all NavMeshAgents in the vehicle's children
        NavMeshAgent[] navMeshAgents = vehicle.GetComponentsInChildren<NavMeshAgent>();
        bool[] agentStates = new bool[navMeshAgents.Length];

        for (int i = 0; i < navMeshAgents.Length; i++)
        {
            agentStates[i] = navMeshAgents[i].enabled;
            navMeshAgents[i].enabled = false;
        }

        Debug.Log($"[TransportRelocator] Disabled {navMeshAgents.Length} NavMeshAgents");

        // Move the vehicle to the target position and rotation
        vehicle.transform.position = targetTransform.position;
        vehicle.transform.rotation = targetTransform.rotation;

        Debug.Log($"[TransportRelocator] Relocated '{vehicle.name}' to {targetTransform.name} at {targetTransform.position}");

        // Wait for NavMesh to settle
        if (navMeshReenableDelay > 0)
        {
            yield return new WaitForSeconds(navMeshReenableDelay);
        }

        // Re-enable NavMeshAgents and snap them to valid NavMesh positions
        int reenabledCount = 0;
        for (int i = 0; i < navMeshAgents.Length; i++)
        {
            if (agentStates[i]) // Only re-enable if they were originally enabled
            {
                // Search for the nearest valid NavMesh position
                NavMeshHit hit;
                if (NavMesh.SamplePosition(navMeshAgents[i].transform.position, out hit, navMeshSearchRadius, NavMesh.AllAreas))
                {
                    // Snap the agent to the valid NavMesh position
                    navMeshAgents[i].transform.position = hit.position;
                    
                    Debug.Log($"[TransportRelocator] Processing agent '{navMeshAgents[i].name}', player ref: {(player != null ? player.name : "null")}, match: {player != null && navMeshAgents[i].gameObject == player}");
                    
                    navMeshAgents[i].enabled = true;
                    
                    // If this is the player, set local Y rotation to 0 AFTER enabling agent
                    if (player != null && navMeshAgents[i].gameObject == player)
                    {
                        Vector3 currentLocalRotation = navMeshAgents[i].transform.localEulerAngles;
                        Debug.Log($"[TransportRelocator] Player local rotation before: {currentLocalRotation}");
                        navMeshAgents[i].transform.localEulerAngles = new Vector3(currentLocalRotation.x, 0f, currentLocalRotation.z);
                        Debug.Log($"[TransportRelocator] Player local rotation after: {navMeshAgents[i].transform.localEulerAngles}");
                    }
                    reenabledCount++;
                    
                    Debug.Log($"[TransportRelocator] Snapped '{navMeshAgents[i].name}' to valid NavMesh position");
                }
                else
                {
                    Debug.LogWarning($"[TransportRelocator] NavMeshAgent on '{navMeshAgents[i].name}' has no valid NavMesh within {navMeshSearchRadius}m. Keeping it disabled.");
                    navMeshAgents[i].enabled = false;
                }
            }
        }

        Debug.Log($"[TransportRelocator] Re-enabled {reenabledCount}/{navMeshAgents.Length} NavMeshAgents");
        
        // Force player Y rotation to 0 one frame later to ensure it sticks
        if (player != null)
        {
            StartCoroutine(FixPlayerRotationNextFrame());
        }
    }

    private IEnumerator FixPlayerRotationNextFrame()
    {
        yield return null; // Wait one frame
        if (player != null)
        {
            Vector3 currentLocalRotation = player.transform.localEulerAngles;
            player.transform.localEulerAngles = new Vector3(currentLocalRotation.x, 0f, currentLocalRotation.z);
            Debug.Log($"[TransportRelocator] Forced player local Y rotation to 0 one frame later: {player.transform.localEulerAngles}");
        }
    }

    /// <summary>
    /// Relocates the vehicle to a specific transform.
    /// </summary>
    public void RelocateTo(Transform target)
    {
        if (target == null)
        {
            Debug.LogError("[TransportRelocator] Target Transform is null!");
            return;
        }

        targetTransform = target;
        Relocate();
    }

    /// <summary>
    /// Relocates the vehicle to a specific position and rotation.
    /// </summary>
    public void RelocateTo(Vector3 position, Quaternion rotation)
    {
        if (vehicle == null)
        {
            Debug.LogError("[TransportRelocator] Vehicle reference is null!");
            return;
        }

        StartCoroutine(RelocateToCoroutine(position, rotation));
    }

    private IEnumerator RelocateToCoroutine(Vector3 position, Quaternion rotation)
    {
        // Disable all NavMeshAgents in the vehicle's children
        NavMeshAgent[] navMeshAgents = vehicle.GetComponentsInChildren<NavMeshAgent>();
        bool[] agentStates = new bool[navMeshAgents.Length];

        for (int i = 0; i < navMeshAgents.Length; i++)
        {
            agentStates[i] = navMeshAgents[i].enabled;
            navMeshAgents[i].enabled = false;
        }

        Debug.Log($"[TransportRelocator] Disabled {navMeshAgents.Length} NavMeshAgents");

        // Move the vehicle to the target position and rotation
        vehicle.transform.position = position;
        vehicle.transform.rotation = rotation;

        Debug.Log($"[TransportRelocator] Relocated '{vehicle.name}' to {position}");

        // Wait for NavMesh to settle
        if (navMeshReenableDelay > 0)
        {
            yield return new WaitForSeconds(navMeshReenableDelay);
        }

        // Re-enable NavMeshAgents and snap them to valid NavMesh positions
        int reenabledCount = 0;
        for (int i = 0; i < navMeshAgents.Length; i++)
        {
            if (agentStates[i]) // Only re-enable if they were originally enabled
            {
                // Search for the nearest valid NavMesh position
                NavMeshHit hit;
                if (NavMesh.SamplePosition(navMeshAgents[i].transform.position, out hit, navMeshSearchRadius, NavMesh.AllAreas))
                {
                    // Snap the agent to the valid NavMesh position
                    navMeshAgents[i].transform.position = hit.position;
                    
                    Debug.Log($"[TransportRelocator] Processing agent '{navMeshAgents[i].name}', player ref: {(player != null ? player.name : "null")}, match: {player != null && navMeshAgents[i].gameObject == player}");
                    
                    navMeshAgents[i].enabled = true;
                    
                    // If this is the player, set local Y rotation to 0 AFTER enabling agent
                    if (player != null && navMeshAgents[i].gameObject == player)
                    {
                        Vector3 currentLocalRotation = navMeshAgents[i].transform.localEulerAngles;
                        Debug.Log($"[TransportRelocator] Player local rotation before: {currentLocalRotation}");
                        navMeshAgents[i].transform.localEulerAngles = new Vector3(currentLocalRotation.x, 0f, currentLocalRotation.z);
                        Debug.Log($"[TransportRelocator] Player local rotation after: {navMeshAgents[i].transform.localEulerAngles}");
                    }
                    reenabledCount++;
                    
                    Debug.Log($"[TransportRelocator] Snapped '{navMeshAgents[i].name}' to valid NavMesh position");
                }
                else
                {
                    Debug.LogWarning($"[TransportRelocator] NavMeshAgent on '{navMeshAgents[i].name}' has no valid NavMesh within {navMeshSearchRadius}m. Keeping it disabled.");
                    navMeshAgents[i].enabled = false;
                }
            }
        }

        Debug.Log($"[TransportRelocator] Re-enabled {reenabledCount}/{navMeshAgents.Length} NavMeshAgents");
        
        // Force player Y rotation to 0 one frame later to ensure it sticks
        if (player != null)
        {
            StartCoroutine(FixPlayerRotationNextFrame());
        }
    }
}
