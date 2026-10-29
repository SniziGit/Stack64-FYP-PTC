using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Handles sitting/standing interaction for a seat.
/// Manages character position, rotation, sprite changes, and movement state.
/// Works with Player and NPCFollow components for movement control.
/// </summary>
public class SitInteraction : MonoBehaviour
{
    [Header("Seat Settings")]
    [Tooltip("Whether the seat is currently occupied")]
    [SerializeField] private bool isOccupied = false;

    [Tooltip("Transform representing the actual seat position")]
    [SerializeField] private Transform seatPosition;

    [Tooltip("Tag for seat identification (unused currently, kept for future)")]
    [SerializeField] private string seatTag = "Seat";

    [Tooltip("Whether to rotate character to match seat rotation")]
    [SerializeField] private bool changeRotation = false;

    [Tooltip("Key to press to stand up")]
    [SerializeField] private KeyCode standUpKey = KeyCode.E;

    [Header("Sprite Settings")]
    [Tooltip("Sprite to show when character is sitting")]
    [SerializeField] private Sprite sittingSprite;

    [Tooltip("Sprite to show when character is standing")]
    [SerializeField] private Sprite standingSprite;

    // Internal state
    private GameObject currentOccupant;
    private SpriteRenderer occupantSpriteRenderer;
    private Vector3 originalPosition;
    private Quaternion originalRotation;

    /// <summary>
    /// Public read-only access to occupation state
    /// </summary>
    public bool IsOccupied => isOccupied;

    /// <summary>
    /// Public read-only access to current occupant
    /// </summary>
    public GameObject CurrentOccupant => currentOccupant;

    private void Awake()
    {
        // Default seat position to this transform if not set
        if (seatPosition == null)
            seatPosition = transform;
    }

    private void Update()
    {
        // Check for stand up input
        if (isOccupied && Input.GetKeyDown(standUpKey))
        {
            StandUp();
        }
    }

    /// <summary>
    /// Attempts to make a character sit in this seat
    /// Returns true if successful, false if seat is occupied
    /// </summary>
    public bool TrySit(GameObject character)
    {
        if (isOccupied)
            return false;

        OccupySeat(character);
        return true;
    }

    /// <summary>
    /// Makes a character occupy the seat
    /// Stores original transform, moves character, changes sprite, disables movement
    /// </summary>
    private void OccupySeat(GameObject character)
    {
        isOccupied = true;
        currentOccupant = character;

        // Store original position and rotation for restoration
        originalPosition = character.transform.position;
        originalRotation = character.transform.rotation;

        // Get sprite renderer (check self and children)
        occupantSpriteRenderer = character.GetComponent<SpriteRenderer>();
        if (occupantSpriteRenderer == null)
            occupantSpriteRenderer = character.GetComponentInChildren<SpriteRenderer>();

        // Move character to seat position
        character.transform.position = seatPosition.position;

        // Change rotation only if enabled
        if (changeRotation)
        {
            character.transform.rotation = seatPosition.rotation;
        }

        // Change sprite to sitting if configured
        if (occupantSpriteRenderer != null && sittingSprite != null)
        {
            occupantSpriteRenderer.sprite = sittingSprite;
        }

        // Disable character's movement/controls
        DisableCharacterMovement(character);
    }

    /// <summary>
    /// Makes the current occupant stand up
    /// Restores original transform, sprite, and movement
    /// </summary>
    public void StandUp()
    {
        if (!isOccupied || currentOccupant == null)
            return;

        // Restore original position and rotation
        currentOccupant.transform.position = originalPosition;
        currentOccupant.transform.rotation = originalRotation;

        // Change sprite back to standing if configured
        if (occupantSpriteRenderer != null && standingSprite != null)
        {
            occupantSpriteRenderer.sprite = standingSprite;
        }

        // Re-enable character's movement/controls
        EnableCharacterMovement(currentOccupant);

        // Clear references
        currentOccupant = null;
        occupantSpriteRenderer = null;
        isOccupied = false;
    }

    /// <summary>
    /// Disables movement for the sitting character
    /// Supports Player and NPCFollow components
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
    }

    /// <summary>
    /// Re-enables movement for the standing character
    /// Supports Player and NPCFollow components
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
    }
}
