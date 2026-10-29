using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Handles sitting/standing interaction for a seat with multiple positions.
/// Manages character position, rotation, sprite changes, and movement state.
/// Works with Player and NPCFollow components for movement control.
/// </summary>
public class SitInteraction : MonoBehaviour
{
    [Header("Seat Settings")]
    [Tooltip("Array of seat position transforms (for benches with multiple spots)")]
    [SerializeField] private Transform[] seatPositions;

    [Tooltip("Vertical offset to sit on top of the seat")]
    [SerializeField] private float seatHeightOffset = 0.5f;

    [Tooltip("Key to press to stand up")]
    [SerializeField] private KeyCode standUpKey = KeyCode.E;

    [Header("Animation Settings")]
    [Tooltip("Duration of the sit animation")]
    [SerializeField] private float sitAnimationDuration = 0.3f;

    [Tooltip("Height of the hop animation")]
    [SerializeField] private float hopHeight = 0.5f;

    [Header("Sprite Settings")]
    [Tooltip("Sprite to show when character is sitting")]
    [SerializeField] private Sprite sittingSprite;

    [Tooltip("Sprite to show when character is standing")]
    [SerializeField] private Sprite standingSprite;

    // Internal state
    private bool[] occupiedSeats;
    private GameObject[] currentOccupants;
    private SpriteRenderer[] occupantSpriteRenderers;
    private Vector3[] originalPositions;
    private Quaternion[] originalRotations;
    private Coroutine[] sitAnimationCoroutines;

    /// <summary>
    /// Total number of seats available
    /// </summary>
    public int TotalSeats => seatPositions != null ? seatPositions.Length : 0;

    /// <summary>
    /// Number of currently occupied seats
    /// </summary>
    public int OccupiedCount
    {
        get
        {
            if (occupiedSeats == null)
                return 0;
            int count = 0;
            foreach (bool occupied in occupiedSeats)
            {
                if (occupied)
                    count++;
            }
            return count;
        }
    }

    /// <summary>
    /// Whether all seats are occupied
    /// </summary>
    public bool IsFullyOccupied => OccupiedCount >= TotalSeats;

    private void Awake()
    {
        // Initialize arrays based on seat positions
        if (seatPositions == null || seatPositions.Length == 0)
        {
            // Fallback to single seat at transform position
            seatPositions = new Transform[1];
            seatPositions[0] = transform;
        }

        int seatCount = seatPositions.Length;
        occupiedSeats = new bool[seatCount];
        currentOccupants = new GameObject[seatCount];
        occupantSpriteRenderers = new SpriteRenderer[seatCount];
        originalPositions = new Vector3[seatCount];
        originalRotations = new Quaternion[seatCount];
        sitAnimationCoroutines = new Coroutine[seatCount];
    }

    private void Update()
    {
        // Check for stand up input for each occupied seat
        if (Input.GetKeyDown(standUpKey))
        {
            for (int i = 0; i < occupiedSeats.Length; i++)
            {
                if (occupiedSeats[i] && currentOccupants[i] != null)
                {
                    // Check if this occupant is the player (only player can press key to stand up)
                    Player player = currentOccupants[i].GetComponent<Player>();
                    if (player != null)
                    {
                        StandUp(i);
                        break; // Only stand up one at a time
                    }
                }
            }
        }
    }

    /// <summary>
    /// Attempts to make a character sit in the nearest available seat
    /// Returns true if successful, false if all seats are occupied
    /// </summary>
    public bool TrySit(GameObject character)
    {
        int nearestSeatIndex = FindNearestAvailableSeat(character.transform.position);

        if (nearestSeatIndex == -1)
            return false; // All seats occupied

        OccupySeat(character, nearestSeatIndex);
        return true;
    }

    /// <summary>
    /// Finds the index of the nearest available seat to a position
    /// Returns -1 if all seats are occupied
    /// </summary>
    private int FindNearestAvailableSeat(Vector3 position)
    {
        int nearestIndex = -1;
        float nearestDistance = Mathf.Infinity;

        for (int i = 0; i < occupiedSeats.Length; i++)
        {
            if (!occupiedSeats[i])
            {
                float distance = Vector3.Distance(position, seatPositions[i].position);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestIndex = i;
                }
            }
        }

        return nearestIndex;
    }

    /// <summary>
    /// Attempts to make a character sit in a specific seat index
    /// Returns true if successful, false if seat is occupied
    /// </summary>
    public bool TrySit(GameObject character, int seatIndex)
    {
        if (seatIndex < 0 || seatIndex >= occupiedSeats.Length)
            return false;

        if (occupiedSeats[seatIndex])
            return false;

        OccupySeat(character, seatIndex);
        return true;
    }

    /// <summary>
    /// Makes a character occupy a specific seat with hop animation
    /// Stores original transform, animates to seat, changes sprite, disables movement
    /// </summary>
    private void OccupySeat(GameObject character, int seatIndex)
    {
        occupiedSeats[seatIndex] = true;
        currentOccupants[seatIndex] = character;

        // Store original position and rotation for restoration
        originalPositions[seatIndex] = character.transform.position;
        originalRotations[seatIndex] = character.transform.rotation;

        // Get sprite renderer (check self and children)
        occupantSpriteRenderers[seatIndex] = character.GetComponent<SpriteRenderer>();
        if (occupantSpriteRenderers[seatIndex] == null)
            occupantSpriteRenderers[seatIndex] = character.GetComponentInChildren<SpriteRenderer>();

        // Start hop animation coroutine
        if (sitAnimationCoroutines[seatIndex] != null)
            StopCoroutine(sitAnimationCoroutines[seatIndex]);
        sitAnimationCoroutines[seatIndex] = StartCoroutine(HopToSeatAnimation(character, seatIndex));

        // Disable character's movement/controls immediately
        DisableCharacterMovement(character);
    }

    /// <summary>
    /// Makes the occupant at a specific seat index stand up
    /// Restores original transform, sprite, and movement
    /// </summary>
    public void StandUp(int seatIndex)
    {
        if (seatIndex < 0 || seatIndex >= occupiedSeats.Length)
            return;

        if (!occupiedSeats[seatIndex] || currentOccupants[seatIndex] == null)
            return;

        // Stop any running sit animation
        if (sitAnimationCoroutines[seatIndex] != null)
        {
            StopCoroutine(sitAnimationCoroutines[seatIndex]);
            sitAnimationCoroutines[seatIndex] = null;
        }

        // Restore original position and rotation
        currentOccupants[seatIndex].transform.position = originalPositions[seatIndex];
        currentOccupants[seatIndex].transform.rotation = originalRotations[seatIndex];

        // Change sprite back to standing if configured
        if (occupantSpriteRenderers[seatIndex] != null && standingSprite != null)
        {
            occupantSpriteRenderers[seatIndex].sprite = standingSprite;
        }

        // Re-enable character's movement/controls
        EnableCharacterMovement(currentOccupants[seatIndex]);

        // Clear references
        currentOccupants[seatIndex] = null;
        occupantSpriteRenderers[seatIndex] = null;
        occupiedSeats[seatIndex] = false;
    }

    /// <summary>
    /// Coroutine that animates the character hopping gently to the seat position
    /// </summary>
    private IEnumerator HopToSeatAnimation(GameObject character, int seatIndex)
    {
        Vector3 startPosition = character.transform.position;
        Vector3 seatBasePosition = seatPositions[seatIndex].position;

        // Calculate target position - add height offset to sit ON TOP of the seat
        Vector3 targetPosition = seatBasePosition + Vector3.up * seatHeightOffset;

        Debug.Log($"Sit Animation - Start: {startPosition}, Seat Base: {seatBasePosition}, Target: {targetPosition}");

        Quaternion startRotation = character.transform.rotation;

        float elapsedTime = 0f;

        while (elapsedTime < sitAnimationDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / sitAnimationDuration;

            // Smooth interpolation for position
            Vector3 currentPos = Vector3.Lerp(startPosition, targetPosition, t);

            // Add hop height (parabolic arc) in world up direction
            float hopOffset = Mathf.Sin(t * Mathf.PI) * hopHeight;
            currentPos.y += hopOffset;

            character.transform.position = currentPos;

            yield return null;
        }

        // Ensure final position is exact
        character.transform.position = targetPosition;
        Debug.Log($"Sit Animation Complete - Final Position: {character.transform.position}");

        // Change sprite to sitting after animation completes
        if (occupantSpriteRenderers[seatIndex] != null && sittingSprite != null)
        {
            occupantSpriteRenderers[seatIndex].sprite = sittingSprite;
        }

        sitAnimationCoroutines[seatIndex] = null;
    }

    /// <summary>
    /// Disables movement for the sitting character
    /// Supports Player, NPCFollow, and NavMeshAgent components
    /// </summary>
    private void DisableCharacterMovement(GameObject character)
    {
        Player player = character.GetComponent<Player>();
        if (player != null)
        {
            player.canMove = false;
        }

        NPCFollow npcFollow = character.GetComponent<NPCFollow>();
        if (npcFollow != null)
        {
            npcFollow.enabled = false;
        }

        // Stop NavMeshAgent but keep it enabled to prevent falling through navmesh
        UnityEngine.AI.NavMeshAgent navAgent = character.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (navAgent != null)
        {
            navAgent.isStopped = true;
            navAgent.ResetPath();
        }
    }

    /// <summary>
    /// Re-enables movement for the standing character
    /// Supports Player, NPCFollow, and NavMeshAgent components
    /// </summary>
    private void EnableCharacterMovement(GameObject character)
    {
        Player player = character.GetComponent<Player>();
        if (player != null)
        {
            player.canMove = true;
        }

        NPCFollow npcFollow = character.GetComponent<NPCFollow>();
        if (npcFollow != null)
        {
            npcFollow.enabled = true;
        }

        // Re-enable NavMeshAgent movement
        UnityEngine.AI.NavMeshAgent navAgent = character.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (navAgent != null)
        {
            navAgent.isStopped = false;
        }
    }
}
