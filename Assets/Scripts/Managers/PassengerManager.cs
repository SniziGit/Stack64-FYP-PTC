using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages passengers boarding and disembarking from a vehicle (bus, train, etc.).
/// Handles parenting characters to the vehicle and unparenting them when needed.
/// </summary>
public class PassengerManager : MonoBehaviour
{
    [Header("Vehicle References")]
    [Tooltip("The vehicle GameObject (bus, train, etc.)")]
    [SerializeField] private GameObject vehicleObject;

    [Tooltip("The GameObject under the vehicle where passengers will be parented (e.g., 'PassengerHolder')")]
    [SerializeField] private Transform passengerHolder;

    [Tooltip("Transform where characters should be positioned when boarding")]
    [SerializeField] private Transform boardingPosition;

    [Tooltip("Reference to PlatformManager for synchronizing NavMeshAgents on moving platform")]
    [SerializeField] private PlatformManager platformManager;

    [Header("Settings")]
    [Tooltip("Whether to hide passengers after boarding")]
    [SerializeField] private bool hidePassengersOnBoard = true;

    [Tooltip("Whether to disable NavMeshAgent after boarding (set to false to allow movement on bus)")]
    [SerializeField] private bool disableNavMeshOnBoard = false;

    // Track all passengers currently on the bus
    public Dictionary<GameObject, Vector3> boardedPassengers = new Dictionary<GameObject, Vector3>();

    /// <summary>
    /// Reference to the passenger holder transform
    /// </summary>
    public Transform PassengerHolder => passengerHolder;

    /// <summary>
    /// Reference to the boarding position
    /// </summary>
    public Transform BoardingPosition => boardingPosition;

    private void Awake()
    {
        // If passengerHolder is not assigned, try to find/create it under the vehicle
        if (passengerHolder == null && vehicleObject != null)
        {
            passengerHolder = vehicleObject.transform.Find("PassengerHolder");
            if (passengerHolder == null)
            {
                // Create a new holder under the vehicle
                GameObject holder = new GameObject("PassengerHolder");
                holder.transform.SetParent(vehicleObject.transform);
                holder.transform.localPosition = Vector3.zero;
                passengerHolder = holder.transform;
                Debug.Log("PassengerManager: Created PassengerHolder under vehicle");
            }
        }
    }

    /// <summary>
    /// Boards a character onto the vehicle by parenting them to the passenger holder
    /// </summary>
    /// <param name="character">The character GameObject to board</param>
    /// <param name="localPosition">Optional local position relative to passenger holder</param>
    public void BoardCharacter(GameObject character, Vector3? localPosition = null)
    {
        if (character == null)
        {
            Debug.LogWarning("PassengerManager: Cannot board null character");
            return;
        }

        if (passengerHolder == null)
        {
            Debug.LogError("PassengerManager: Passenger holder not assigned");
            return;
        }

        // Store original world position for later reference
        boardedPassengers[character] = character.transform.position;

        // Parent the character to the passenger holder
        character.transform.SetParent(passengerHolder);

        // Set local position if provided, otherwise use current world position converted to local
        if (localPosition.HasValue)
        {
            character.transform.localPosition = localPosition.Value;
        }
        else
        {
            character.transform.localPosition = Vector3.zero;
        }

        // Reset rotation to match vehicle
        character.transform.localRotation = Quaternion.identity;

        // Hide passenger if setting is enabled
        if (hidePassengersOnBoard)
        {
            character.SetActive(false);
        }

        // Handle NavMeshAgent based on settings
        UnityEngine.AI.NavMeshAgent agent = character.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null)
        {
            if (disableNavMeshOnBoard)
            {
                agent.enabled = false;
            }
            else
            {
                // Register with platform manager for synchronization
                if (platformManager != null)
                {
                    platformManager.RegisterAgent(agent);
                }
            }
        }

        Debug.Log($"PassengerManager: {character.name} boarded the vehicle");
    }

    /// <summary>
    /// Disembarks a character from the vehicle by unparenting them
    /// </summary>
    /// <param name="character">The character GameObject to disembark</param>
    /// <param name="worldPosition">Optional world position to place the character at</param>
    /// <param name="reactivateNavMesh">Whether to re-enable NavMeshAgent</param>
    public void DisembarkCharacter(GameObject character, Vector3? worldPosition = null, bool reactivateNavMesh = true)
    {
        if (character == null)
        {
            Debug.LogWarning("PassengerManager: Cannot disembark null character");
            return;
        }

        if (!boardedPassengers.ContainsKey(character))
        {
            Debug.LogWarning($"PassengerManager: {character.name} is not on the vehicle");
            return;
        }

        // Unparent from the vehicle (move to scene root)
        character.transform.SetParent(null);

        // Set world position
        if (worldPosition.HasValue)
        {
            character.transform.position = worldPosition.Value;
        }
        else if (boardedPassengers.TryGetValue(character, out Vector3 originalPos))
        {
            character.transform.position = originalPos;
        }

        // Re-enable the character if it was hidden
        if (!character.activeSelf)
        {
            character.SetActive(true);
        }

        // Handle NavMeshAgent
        UnityEngine.AI.NavMeshAgent agent = character.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null)
        {
            // Unregister from platform manager
            if (platformManager != null)
            {
                platformManager.UnregisterAgent(agent);
            }

            // Re-enable NavMeshAgent if requested
            if (reactivateNavMesh)
            {
                agent.enabled = true;
                // Ensure agent is on NavMesh
                if (!agent.isOnNavMesh)
                {
                    UnityEngine.AI.NavMeshHit hit;
                    if (UnityEngine.AI.NavMesh.SamplePosition(character.transform.position, out hit, 1f, UnityEngine.AI.NavMesh.AllAreas))
                    {
                        agent.Warp(hit.position);
                    }
                }
            }
        }

        // Remove from boarded passengers
        boardedPassengers.Remove(character);

        Debug.Log($"PassengerManager: {character.name} disembarked from the vehicle");
    }

    /// <summary>
    /// Disembarks multiple characters at once
    /// </summary>
    /// <param name="characters">Array of characters to disembark</param>
    /// <param name="worldPosition">Optional world position for all characters</param>
    /// <param name="reactivateNavMesh">Whether to re-enable NavMeshAgent</param>
    public void DisembarkCharacters(GameObject[] characters, Vector3? worldPosition = null, bool reactivateNavMesh = true)
    {
        if (characters == null || characters.Length == 0)
            return;

        foreach (var character in characters)
        {
            DisembarkCharacter(character, worldPosition, reactivateNavMesh);
        }
    }

    /// <summary>
    /// Boards multiple characters at once
    /// </summary>
    /// <param name="characters">Array of characters to board</param>
    /// <param name="localPositions">Optional array of local positions (must match characters length)</param>
    public void BoardCharacters(GameObject[] characters, Vector3[] localPositions = null)
    {
        if (characters == null || characters.Length == 0)
            return;

        for (int i = 0; i < characters.Length; i++)
        {
            Vector3? localPos = null;
            if (localPositions != null && i < localPositions.Length)
            {
                localPos = localPositions[i];
            }
            BoardCharacter(characters[i], localPos);
        }
    }

    /// <summary>
    /// Checks if a character is currently on the vehicle
    /// </summary>
    public bool IsCharacterOnVehicle(GameObject character)
    {
        return boardedPassengers.ContainsKey(character);
    }

    /// <summary>
    /// Gets all currently boarded passengers
    /// </summary>
    public GameObject[] GetBoardedPassengers()
    {
        GameObject[] passengers = new GameObject[boardedPassengers.Count];
        boardedPassengers.Keys.CopyTo(passengers, 0);
        return passengers;
    }

    /// <summary>
    /// Disembarks all passengers
    /// </summary>
    public void DisembarkAll(Vector3? worldPosition = null, bool reactivateNavMesh = true)
    {
        GameObject[] passengers = GetBoardedPassengers();
        DisembarkCharacters(passengers, worldPosition, reactivateNavMesh);
    }
}
