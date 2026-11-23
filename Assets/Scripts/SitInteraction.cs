
using UnityEngine;
using System.Collections;

public class SitInteraction : MonoBehaviour
{
    [Header("Seat Settings")]
    [SerializeField] private Transform[] seatPositions;
    [SerializeField] private float seatHeightOffset = 0f;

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
    }

    // Register with SeatManager so it can track active/occupied seats.
    // OnEnable covers runtime-spawned seats; Start covers scene-load ordering
    // (SeatManager.Instance is only guaranteed after all Awakes have run).
    private void OnEnable()
    {
        SeatManager.Instance?.RegisterSeat(this);
    }

    private void Start()
    {
        SeatManager.Instance?.RegisterSeat(this);
    }

    private void OnDisable()
    {
        SeatManager.Instance?.UnregisterSeat(this);
    }

    private void OnDestroy()
    {
        SeatManager.Instance?.UnregisterSeat(this);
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
        MovementLock.GetOrAdd(character).Lock();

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
        Debug.Log("Sitting animation started!");

        Transform seat = seatPositions[seatIndex];
        Vector3 targetPosition =
            seat.position + Vector3.up * seatHeightOffset;

        yield return HopArcRoutine(
            character,
            targetPosition,
            null,
            sitAnimationDuration,
            () =>
            {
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
        );
    }

    /// <summary>
    /// Shared hop animation: smoothly lerps to a target position with a
    /// parabolic arc, optionally slerping rotation, then invokes onComplete.
    /// </summary>
    private IEnumerator HopArcRoutine(
        GameObject character,
        Vector3 targetPosition,
        Quaternion? targetRotation,
        float duration,
        System.Action onComplete)
    {
        Vector3 startPosition = character.transform.position;
        Quaternion startRotation = character.transform.rotation;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float t = Mathf.Clamp01(elapsedTime / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            // Move towards target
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

            // Restore facing direction if a target rotation was given
            if (targetRotation.HasValue)
            {
                character.transform.rotation = Quaternion.Slerp(
                    startRotation,
                    targetRotation.Value,
                    smoothT
                );
            }

            yield return null;
        }

        // Ensure exact landing position and rotation
        character.transform.position = targetPosition;
        if (targetRotation.HasValue)
        {
            character.transform.rotation = targetRotation.Value;
        }

        onComplete?.Invoke();
    }

    // ==================================================
    // STANDING UP
    // ==================================================

    /// <summary>
    /// Returns the world position of the seat spot nearest to the given
    /// position — the point a character actually sits at. Falls back to this
    /// object's position when no seat positions are assigned.
    /// </summary>
    public Vector3 GetInteractionPoint(Vector3 fromPosition)
    {
        if (seatPositions == null || seatPositions.Length == 0)
            return transform.position;

        float nearestDistance = Mathf.Infinity;
        Vector3 nearest = transform.position;

        foreach (Transform seatPosition in seatPositions)
        {
            if (seatPosition == null)
                continue;

            float distance = Vector3.Distance(fromPosition, seatPosition.position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = seatPosition.position;
            }
        }

        return nearest;
    }

    /// <summary>
    /// Stands up the given character if they currently occupy a seat.
    /// Returns true if a stand-up was triggered.
    /// </summary>
    public bool TryStand(GameObject character)
    {
        if (character == null || occupiedSeats == null)
            return false;

        for (int i = 0; i < occupiedSeats.Length; i++)
        {
            if (occupiedSeats[i] && currentOccupants[i] == character)
            {
                StandUp(i);
                return true;
            }
        }

        return false;
    }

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
        yield return HopArcRoutine(
            character,
            originalPositions[seatIndex],
            originalRotations[seatIndex],
            standAnimationDuration,
            () =>
            {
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
                character.GetComponent<MovementLock>()?.Unlock();

                // Clear seat information
                currentOccupants[seatIndex] = null;
                occupantSpriteRenderers[seatIndex] = null;

                occupiedSeats[seatIndex] = false;

                standAnimationCoroutines[seatIndex] = null;
            }
        );
    }

}
