using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages passengers boarding and disembarking from a vehicle (bus, train, etc.).
/// Characters stay in world space; PlatformManager handles synchronization with moving platform.
/// </summary>
public class PassengerManager : MonoBehaviour
{
    [Header("Vehicle References")]
    [Tooltip("The vehicle GameObject (bus, train, etc.)")]
    [SerializeField] private GameObject vehicleObject;

    [Tooltip("Transform where characters should be positioned when boarding")]
    [SerializeField] private Transform boardingPosition;

    [Tooltip("Reference to PlatformManager for synchronizing NavMeshAgents on moving platform")]
    [SerializeField] private PlatformManager platformManager;

    [Header("Settings")]
    [Tooltip("Characters that are already boarded when scene starts (will be auto-registered)")]
    [SerializeField] private GameObject[] preBoardedCharacters;

    [Tooltip("Whether to hide passengers after boarding")]
    [SerializeField] private bool hidePassengersOnBoard = true;

    [Tooltip("Whether to disable NavMeshAgent after boarding (set to false to allow movement on bus)")]
    [SerializeField] private bool disableNavMeshOnBoard = false;

    // Track all passengers currently on the vehicle
    private Dictionary<GameObject, Vector3> boardedPassengers = new Dictionary<GameObject, Vector3>();

    /// <summary>
    /// Reference to the boarding position
    /// </summary>
    public Transform BoardingPosition => boardingPosition;

    private void Awake()
    {
        // Auto-register pre-boarded characters
        if (preBoardedCharacters != null && preBoardedCharacters.Length > 0)
        {
            foreach (var character in preBoardedCharacters)
            {
                if (character != null)
                {
                    boardedPassengers[character] = character.transform.position;

                    // Handle NavMeshAgent
                    UnityEngine.AI.NavMeshAgent agent = character.GetComponent<UnityEngine.AI.NavMeshAgent>();
                    if (agent != null)
                    {
                        if (disableNavMeshOnBoard)
                        {
                            agent.enabled = false;
                        }
                        else if (platformManager != null)
                        {
                            platformManager.RegisterAgent(agent);
                        }
                    }

                    // Hide if setting is enabled
                    if (hidePassengersOnBoard)
                    {
                        character.SetActive(false);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Boards a character onto the vehicle (characters are NOT parented, movement handled by PlatformManager)
    /// </summary>
    /// <param name="character">The character GameObject to board</param>
    /// <param name="worldPosition">Optional world position to place the character at (relative to vehicle)</param>
    public void BoardCharacter(GameObject character, Vector3? worldPosition = null)
    {
        if (character == null)
        {
            Debug.LogWarning("PassengerManager: Cannot board null character");
            return;
        }

        if (vehicleObject == null)
        {
            Debug.LogError("PassengerManager: Vehicle object not assigned");
            return;
        }

        // Store the character for tracking
        boardedPassengers[character] = character.transform.position;

        // Set world position if provided, otherwise use current position
        if (worldPosition.HasValue)
        {
            character.transform.position = worldPosition.Value;
        }

        // Keep character in world space (no parenting)
        // PlatformManager will handle moving them with the vehicle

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
    /// Disembarks a character from the vehicle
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

        // Character is already in world space (no unparenting needed)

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
    /// <param name="worldPositions">Optional array of world positions (must match characters length)</param>
    public void BoardCharacters(GameObject[] characters, Vector3[] worldPositions = null)
    {
        if (characters == null || characters.Length == 0)
            return;

        for (int i = 0; i < characters.Length; i++)
        {
            Vector3? worldPos = null;
            if (worldPositions != null && i < worldPositions.Length)
            {
                worldPos = worldPositions[i];
            }
            BoardCharacter(characters[i], worldPos);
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
