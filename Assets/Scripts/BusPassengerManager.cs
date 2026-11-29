using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages passengers boarding and disembarking from the bus.
/// Handles parenting characters to the bus and unparenting them when needed.
/// </summary>
public class BusPassengerManager : MonoBehaviour
{
    [Header("Bus References")]
    [Tooltip("The bus GameObject")]
    [SerializeField] private GameObject busObject;

    [Tooltip("The GameObject under the bus where passengers will be parented (e.g., 'PassengerHolder')")]
    [SerializeField] private Transform passengerHolder;

    [Tooltip("Transform where characters should be positioned when boarding")]
    [SerializeField] private Transform boardingPosition;

    [Header("Settings")]
    [Tooltip("Whether to hide passengers after boarding")]
    [SerializeField] private bool hidePassengersOnBoard = true;

    [Tooltip("Whether to disable NavMeshAgent after boarding")]
    [SerializeField] private bool disableNavMeshOnBoard = true;

    // Track all passengers currently on the bus
    private Dictionary<GameObject, Vector3> boardedPassengers = new Dictionary<GameObject, Vector3>();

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
        // If passengerHolder is not assigned, try to find/create it under the bus
        if (passengerHolder == null && busObject != null)
        {
            passengerHolder = busObject.transform.Find("PassengerHolder");
            if (passengerHolder == null)
            {
                // Create a new holder under the bus
                GameObject holder = new GameObject("PassengerHolder");
                holder.transform.SetParent(busObject.transform);
                holder.transform.localPosition = Vector3.zero;
                passengerHolder = holder.transform;
                Debug.Log("BusPassengerManager: Created PassengerHolder under bus");
            }
        }
    }

    /// <summary>
    /// Boards a character onto the bus by parenting them to the passenger holder
    /// </summary>
    /// <param name="character">The character GameObject to board</param>
    /// <param name="localPosition">Optional local position relative to passenger holder</param>
    public void BoardCharacter(GameObject character, Vector3? localPosition = null)
    {
        if (character == null)
        {
            Debug.LogWarning("BusPassengerManager: Cannot board null character");
            return;
        }

        if (passengerHolder == null)
        {
            Debug.LogError("BusPassengerManager: Passenger holder not assigned");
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

        // Reset rotation to match bus
        character.transform.localRotation = Quaternion.identity;

        // Hide passenger if setting is enabled
        if (hidePassengersOnBoard)
        {
            character.SetActive(false);
        }

        // Disable NavMeshAgent if setting is enabled
        if (disableNavMeshOnBoard)
        {
            UnityEngine.AI.NavMeshAgent agent = character.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null)
            {
                agent.enabled = false;
            }
        }

        Debug.Log($"BusPassengerManager: {character.name} boarded the bus");
    }

    /// <summary>
    /// Disembarks a character from the bus by unparenting them
    /// </summary>
    /// <param name="character">The character GameObject to disembark</param>
    /// <param name="worldPosition">Optional world position to place the character at</param>
    /// <param name="reactivateNavMesh">Whether to re-enable NavMeshAgent</param>
    public void DisembarkCharacter(GameObject character, Vector3? worldPosition = null, bool reactivateNavMesh = true)
    {
        if (character == null)
        {
            Debug.LogWarning("BusPassengerManager: Cannot disembark null character");
            return;
        }

        if (!boardedPassengers.ContainsKey(character))
        {
            Debug.LogWarning($"BusPassengerManager: {character.name} is not on the bus");
            return;
        }

        // Unparent from the bus (move to scene root)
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

        // Re-enable NavMeshAgent if requested
        if (reactivateNavMesh)
        {
            UnityEngine.AI.NavMeshAgent agent = character.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null)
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

        Debug.Log($"BusPassengerManager: {character.name} disembarked from the bus");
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
    /// Checks if a character is currently on the bus
    /// </summary>
    public bool IsCharacterOnBus(GameObject character)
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
