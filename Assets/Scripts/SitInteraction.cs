using UnityEngine;
using System.Collections.Generic;

public class SitInteraction : MonoBehaviour
{
    [Header("Seat Settings")]
    [SerializeField] private bool isOccupied = false;
    [SerializeField] private Transform seatPosition;
    [SerializeField] private string seatTag = "Seat";
    [SerializeField] private bool changeRotation = false;
    [SerializeField] private KeyCode standUpKey = KeyCode.E;

    [Header("Sprite Settings")]
    [SerializeField] private Sprite sittingSprite;
    [SerializeField] private Sprite standingSprite;

    private GameObject currentOccupant;
    private SpriteRenderer occupantSpriteRenderer;
    private Vector3 originalPosition;
    private Quaternion originalRotation;

    public bool IsOccupied => isOccupied;
    public GameObject CurrentOccupant => currentOccupant;

    private void Awake()
    {
        if (seatPosition == null)
            seatPosition = transform;
    }

    private void Update()
    {
        if (isOccupied && Input.GetKeyDown(standUpKey))
        {
            StandUp();
        }
    }

    public bool TrySit(GameObject character)
    {
        if (isOccupied)
            return false;

        OccupySeat(character);
        return true;
    }

    private void OccupySeat(GameObject character)
    {
        isOccupied = true;
        currentOccupant = character;

        // Store original position and rotation
        originalPosition = character.transform.position;
        originalRotation = character.transform.rotation;

        // Get sprite renderer
        occupantSpriteRenderer = character.GetComponent<SpriteRenderer>();
        if (occupantSpriteRenderer == null)
            occupantSpriteRenderer = character.GetComponentInChildren<SpriteRenderer>();

        // Move to seat position
        character.transform.position = seatPosition.position;
        
        // Only change rotation if enabled
        if (changeRotation)
        {
            character.transform.rotation = seatPosition.rotation;
        }

        // Change sprite to sitting
        if (occupantSpriteRenderer != null && sittingSprite != null)
        {
            occupantSpriteRenderer.sprite = sittingSprite;
        }

        // Disable character's movement/controls
        DisableCharacterMovement(character);
    }

    public void StandUp()
    {
        if (!isOccupied || currentOccupant == null)
            return;

        // Restore original position and rotation
        currentOccupant.transform.position = originalPosition;
        currentOccupant.transform.rotation = originalRotation;

        // Change sprite back to standing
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
