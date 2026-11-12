
using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using UnityEngine.InputSystem;

public class SitInteraction : MonoBehaviour
{
    [Header("Seat Settings")]
    [SerializeField] private Transform[] seatPositions;
    [SerializeField] private float seatHeightOffset = 0f;
    [SerializeField] private Key standUpKey = Key.Backspace;

    [Header("Elderly Tracking")]
    [Tooltip("Reference to the elderly NPC GameObject")]
    [SerializeField] private GameObject elderlyNPC;

    [Tooltip("Reference to BoolTracker for tracking elderly seating")]
    [SerializeField] private BoolTracker boolTracker;

    [Header("Animation Settings")]
    [SerializeField] private float sitAnimationDuration = 0.4f;
    [SerializeField] private float standAnimationDuration = 0.4f;
    [SerializeField] private float hopHeight = 0.5f;

    [Header("Sprite Settings")]
    [SerializeField] private Sprite sittingSprite;
    [SerializeField] private Sprite standingSprite;

    [Header("ScriptableObject (optional — overrides sprites above when set)")]
    [SerializeField] private CharacterVisualState sittingState;
    [SerializeField] private CharacterVisualState standingState;

    // Seat information
    private bool[] occupiedSeats;
    private GameObject[] currentOccupants;
    private SpriteRenderer[] occupantSpriteRenderers;

    // Original transform information
    private Vector3[] originalPositions;
    private Quaternion[] originalRotations;

    // Animation coroutines
    private Coroutine[] sitAnimationCoroutines;
    private Coroutine[] standAnimationCoroutines;

    // Rigidbody information
    private Rigidbody[] occupantRigidbodies;
    private bool[] originalIsKinematic;
    private bool[] originalUseGravity;
    private Vector3[] originalVelocity;
    private Vector3[] originalAngularVelocity;

    // NavMeshAgent information
    private NavMeshAgent[] occupantNavAgents;
    private bool[] originalAgentUpdatePosition;
    private bool[] originalAgentUpdateRotation;
    private bool[] originalAgentIsStopped;

    // Movement information
    private bool[] originalPlayerCanMove;
    private bool[] originalNpcEnabled;

    public int TotalSeats =>
        seatPositions != null ? seatPositions.Length : 0;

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

    public bool IsFullyOccupied => OccupiedCount >= TotalSeats;

    /// <summary>
    /// Checks if a character is already seated on this bench
    /// </summary>
    public bool IsCharacterSeated(GameObject character)
    {
        if (character == null || currentOccupants == null)
            return false;

        for (int i = 0; i < currentOccupants.Length; i++)
        {
            if (currentOccupants[i] == character)
                return true;
        }

        return false;
    }

    private void Awake()
    {
        if (seatPositions == null || seatPositions.Length == 0)
        {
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
        standAnimationCoroutines = new Coroutine[seatCount];

        occupantRigidbodies = new Rigidbody[seatCount];
        originalIsKinematic = new bool[seatCount];
        originalUseGravity = new bool[seatCount];
        originalVelocity = new Vector3[seatCount];
        originalAngularVelocity = new Vector3[seatCount];

        occupantNavAgents = new NavMeshAgent[seatCount];
        originalAgentUpdatePosition = new bool[seatCount];
        originalAgentUpdateRotation = new bool[seatCount];
        originalAgentIsStopped = new bool[seatCount];

        originalPlayerCanMove = new bool[seatCount];
        originalNpcEnabled = new bool[seatCount];
    }

    private void Update()
    {
        bool backspacePressed = false;

        // Try Input System first
        if (Keyboard.current != null)
        {
            backspacePressed = Keyboard.current[standUpKey].wasPressedThisFrame;
        }

        // Fallback to legacy input
        if (!backspacePressed)
        {
            backspacePressed = Input.GetKeyDown(KeyCode.Backspace);
        }

        if (backspacePressed)
        {
            for (int i = 0; i < occupiedSeats.Length; i++)
            {
                if (occupiedSeats[i] && currentOccupants[i] != null)
                {
                    StandUp(i);
                    break;
                }
            }
        }
    }

    // ==================================================
    // SITTING
    // ==================================================

    public bool TrySit(GameObject character)
    {
        if (character == null)
            return false;

        // Check if character is already seated
        if (IsCharacterSeated(character))
        {
            Debug.Log("Character is already seated!");
            return false;
        }

        int nearestSeatIndex =
            FindNearestAvailableSeat(character.transform.position);

        if (nearestSeatIndex == -1)
            return false;

        OccupySeat(character, nearestSeatIndex);
        return true;
    }

    public bool TrySit(GameObject character, int seatIndex)
    {
        if (character == null)
            return false;

        if (seatIndex < 0 || seatIndex >= occupiedSeats.Length)
            return false;

        if (occupiedSeats[seatIndex])
            return false;

        if (seatPositions[seatIndex] == null)
            return false;

        OccupySeat(character, seatIndex);
        return true;
    }

    private int FindNearestAvailableSeat(Vector3 position)
    {
        int nearestIndex = -1;
        float nearestDistance = Mathf.Infinity;

        for (int i = 0; i < occupiedSeats.Length; i++)
        {
            if (!occupiedSeats[i] && seatPositions[i] != null)
            {
                float distance = Vector3.Distance(
                    position,
                    seatPositions[i].position
                );

                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestIndex = i;
                }
            }
        }

        return nearestIndex;
    }

    private void OccupySeat(GameObject character, int seatIndex)
    {
        occupiedSeats[seatIndex] = true;
        currentOccupants[seatIndex] = character;

        // Save original position and rotation
        originalPositions[seatIndex] =
            character.transform.position;

        originalRotations[seatIndex] =
            character.transform.rotation;

        // Find SpriteRenderer
        occupantSpriteRenderers[seatIndex] =
            character.GetComponent<SpriteRenderer>();

        if (occupantSpriteRenderers[seatIndex] == null)
        {
            occupantSpriteRenderers[seatIndex] =
                character.GetComponentInChildren<SpriteRenderer>();
        }

        // Track elderly seating if this is the elderly NPC
        if (character == elderlyNPC && boolTracker != null)
        {
            // Check if this seat is parented to Left Seats or Right Seats
            Transform currentParent = transform;
            while (currentParent != null)
            {
                if (currentParent.name == "Left Seats")
                {
                    boolTracker.BusStation_elderlySatOnLeftSeats = true;
                    Debug.Log("Elderly sat on Left Seats");
                    break;
                }
                else if (currentParent.name == "Right Seats")
                {
                    boolTracker.BusStation_elderlySatOnRightSeats = true;
                    Debug.Log("Elderly sat on Right Seats");
                    break;
                }
                currentParent = currentParent.parent;
            }
        }

        // Disable movement and physics
        DisableCharacterMovement(character, seatIndex);

        // Start sitting animation
        sitAnimationCoroutines[seatIndex] =
            StartCoroutine(
                HopToSeatAnimation(character, seatIndex)
            );
    }

    // ==================================================
    // HOP ONTO BENCH
    // ==================================================

    private IEnumerator HopToSeatAnimation(
        GameObject character,
        int seatIndex)
    {
        Vector3 startPosition = character.transform.position;

        Transform seat = seatPositions[seatIndex];

        Vector3 targetPosition =
            seat.position + Vector3.up * seatHeightOffset;

        float elapsedTime = 0f;

        Debug.Log("Sitting animation started!");

        while (elapsedTime < sitAnimationDuration)
        {
            elapsedTime += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsedTime / sitAnimationDuration
            );

            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            // Move towards seat
            Vector3 currentPosition = Vector3.Lerp(
                startPosition,
                targetPosition,
                smoothT
            );

            // Add hop height
            float hopOffset =
                Mathf.Sin(t * Mathf.PI) * hopHeight;

            currentPosition.y += hopOffset;

            character.transform.position = currentPosition;

            yield return null;
        }

        // Ensure exact landing position
        character.transform.position = targetPosition;

        // Change to sitting sprite (ScriptableObject takes priority)
        Sprite sitSprite = sittingState != null && sittingState.sprite != null
            ? sittingState.sprite
            : sittingSprite;

        if (occupantSpriteRenderers[seatIndex] != null &&
            sitSprite != null)
        {
            occupantSpriteRenderers[seatIndex].sprite =
                sitSprite;
        }

        sitAnimationCoroutines[seatIndex] = null;

        Debug.Log("Character successfully sat on bench!");
    }

    // ==================================================
    // STANDING UP
    // ==================================================

    public void StandUp(int seatIndex)
    {
        if (seatIndex < 0 || seatIndex >= occupiedSeats.Length)
            return;

        if (!occupiedSeats[seatIndex])
            return;

        if (currentOccupants[seatIndex] == null)
            return;

        // Prevent multiple stand-up animations
        if (standAnimationCoroutines[seatIndex] != null)
            return;

        GameObject character = currentOccupants[seatIndex];

        // Start hop-off animation
        standAnimationCoroutines[seatIndex] =
            StartCoroutine(
                HopOffSeatAnimation(character, seatIndex)
            );
    }

    // ==================================================
    // HOP OFF BENCH
    // ==================================================

    private IEnumerator HopOffSeatAnimation(
        GameObject character,
        int seatIndex)
    {
        Vector3 startPosition = character.transform.position;

        // Return to original position
        Vector3 targetPosition = originalPositions[seatIndex];

        Quaternion startRotation = character.transform.rotation;
        Quaternion targetRotation = originalRotations[seatIndex];

        float elapsedTime = 0f;

        while (elapsedTime < standAnimationDuration)
        {
            elapsedTime += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsedTime / standAnimationDuration
            );

            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            // Move back to original position
            Vector3 currentPosition = Vector3.Lerp(
                startPosition,
                targetPosition,
                smoothT
            );

            // Add hop arc
            float hopOffset =
                Mathf.Sin(t * Mathf.PI) * hopHeight;

            currentPosition.y += hopOffset;

            character.transform.position = currentPosition;

            // Restore original facing direction
            character.transform.rotation = Quaternion.Slerp(
                startRotation,
                targetRotation,
                smoothT
            );

            yield return null;
        }

        // Ensure exact final position and rotation
        character.transform.position = targetPosition;
        character.transform.rotation = targetRotation;

        // Change back to standing sprite (ScriptableObject takes priority)
        Sprite standSprite = standingState != null && standingState.sprite != null
            ? standingState.sprite
            : standingSprite;

        if (occupantSpriteRenderers[seatIndex] != null &&
            standSprite != null)
        {
            occupantSpriteRenderers[seatIndex].sprite =
                standSprite;
        }

        // Restore physics and movement AFTER landing
        EnableCharacterMovement(character, seatIndex);

        // Clear seat information
        currentOccupants[seatIndex] = null;
        occupantSpriteRenderers[seatIndex] = null;
        occupantRigidbodies[seatIndex] = null;
        occupantNavAgents[seatIndex] = null;

        occupiedSeats[seatIndex] = false;

        standAnimationCoroutines[seatIndex] = null;
    }

    // ==================================================
    // DISABLE MOVEMENT AND PHYSICS
    // ==================================================

    private void DisableCharacterMovement(
        GameObject character,
        int seatIndex)
    {
        // Disable player movement
        Player player = character.GetComponent<Player>();

        if (player != null)
        {
            originalPlayerCanMove[seatIndex] = player.canMove;
            player.canMove = false;
        }

        // Disable NPC movement
        NPCFollow npcFollow = character.GetComponent<NPCFollow>();

        if (npcFollow != null)
        {
            originalNpcEnabled[seatIndex] = npcFollow.enabled;
            npcFollow.enabled = false;
        }

        // Disable Rigidbody physics
        Rigidbody rb = character.GetComponent<Rigidbody>();

        if (rb != null)
        {
            occupantRigidbodies[seatIndex] = rb;

            originalIsKinematic[seatIndex] = rb.isKinematic;
            originalUseGravity[seatIndex] = rb.useGravity;

            originalVelocity[seatIndex] = rb.linearVelocity;
            originalAngularVelocity[seatIndex] = rb.angularVelocity;

            rb.useGravity = false;
            rb.isKinematic = true;

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // Disable NavMeshAgent movement
        NavMeshAgent navAgent =
            character.GetComponent<NavMeshAgent>();

        if (navAgent != null)
        {
            occupantNavAgents[seatIndex] = navAgent;

            originalAgentUpdatePosition[seatIndex] =
                navAgent.updatePosition;

            originalAgentUpdateRotation[seatIndex] =
                navAgent.updateRotation;

            originalAgentIsStopped[seatIndex] =
                navAgent.isStopped;

            navAgent.isStopped = true;
            navAgent.ResetPath();

            navAgent.updatePosition = false;
            navAgent.updateRotation = false;
        }
    }

    // ==================================================
    // RESTORE MOVEMENT AND PHYSICS
    // ==================================================

    private void EnableCharacterMovement(
        GameObject character,
        int seatIndex)
    {
        // Restore player movement
        Player player = character.GetComponent<Player>();

        if (player != null)
        {
            player.canMove = originalPlayerCanMove[seatIndex];
        }

        // Restore NPC movement
        NPCFollow npcFollow = character.GetComponent<NPCFollow>();

        if (npcFollow != null)
        {
            npcFollow.enabled = originalNpcEnabled[seatIndex];
        }

        // Restore NavMeshAgent
        NavMeshAgent navAgent = occupantNavAgents[seatIndex];

        if (navAgent != null &&
            navAgent.enabled &&
            navAgent.isOnNavMesh)
        {
            // Synchronize agent with character position
            navAgent.Warp(character.transform.position);

            navAgent.updatePosition =
                originalAgentUpdatePosition[seatIndex];

            navAgent.updateRotation =
                originalAgentUpdateRotation[seatIndex];

            navAgent.isStopped =
                originalAgentIsStopped[seatIndex];
        }

        // Restore Rigidbody
        Rigidbody rb = occupantRigidbodies[seatIndex];

        if (rb != null)
        {
            rb.useGravity = originalUseGravity[seatIndex];
            rb.isKinematic = originalIsKinematic[seatIndex];

            // Restore previous velocity if physics is active
            if (!rb.isKinematic)
            {
                rb.linearVelocity = originalVelocity[seatIndex];
                rb.angularVelocity = originalAngularVelocity[seatIndex];
            }
            else
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }
}
        