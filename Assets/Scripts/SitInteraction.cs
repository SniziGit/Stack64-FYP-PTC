using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Bench-level sitting interaction. Attach one instance to a bench (or seat
/// group) and assign seatPositions, or let it auto-collect child transforms
/// tagged with seatPositionTag. SitInteraction components found under another
/// SitInteraction are treated as seat markers and disable themselves.
/// Occupancy is coordinated by SeatManager.
/// </summary>
public class SitInteraction : MonoBehaviour
{
    [Header("Seat Settings")]
    [SerializeField] private Transform[] seatPositions;
    [SerializeField] private bool autoCollectSeatPositions = true;
    [SerializeField] private string seatPositionTag = "Seat";
    [SerializeField] private float seatHeightOffset = 0f;

    [Header("Animation Settings")]
    [SerializeField] private float sitAnimationDuration = 0.4f;
    [SerializeField] private float standAnimationDuration = 0.4f;
    [SerializeField] private float hopHeight = 0.5f;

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

    private SitInteraction benchRoot;

    /// <summary>The bench this object belongs to (itself when it is the bench).</summary>
    public SitInteraction BenchRoot => benchRoot != null ? benchRoot : this;

    public int TotalSeats => BenchRoot.GetSeatCount();

    public int OccupiedCount => BenchRoot.GetOccupiedCount();

    public bool IsFullyOccupied => BenchRoot.GetIsFullyOccupied();

    public IReadOnlyList<Transform> SeatPositions => BenchRoot.GetSeatPositions();

    public float SeatHeightOffset => BenchRoot.seatHeightOffset;

    /// <summary>
    /// Checks if a character is already seated on this bench
    /// </summary>
    public bool IsCharacterSeated(GameObject character)
    {
        return BenchRoot.IsCharacterSeatedInternal(character);
    }

    public Transform GetSeatPosition(int seatIndex)
    {
        return BenchRoot.GetSeatPositionInternal(seatIndex);
    }

    public bool IsSeatOccupied(int seatIndex)
    {
        return BenchRoot.IsSeatOccupiedInternal(seatIndex);
    }

    private void Awake()
    {
        benchRoot = FindBenchRoot();

        // A SitInteraction under another SitInteraction is a seat marker, not
        // a bench. Disable it so only the bench-level script stays active.
        if (benchRoot != this)
        {
            enabled = false;
            return;
        }

        ResolveSeatPositions();

        int seatCount = seatPositions.Length;

        occupiedSeats = new bool[seatCount];
        currentOccupants = new GameObject[seatCount];
        occupantSpriteRenderers = new SpriteRenderer[seatCount];

        originalPositions = new Vector3[seatCount];
        originalRotations = new Quaternion[seatCount];

        sitAnimationCoroutines = new Coroutine[seatCount];
        standAnimationCoroutines = new Coroutine[seatCount];
    }

    private SitInteraction FindBenchRoot()
    {
        Transform parent = transform.parent;

        while (parent != null)
        {
            SitInteraction candidate = parent.GetComponent<SitInteraction>();
            if (candidate != null)
                return candidate;

            parent = parent.parent;
        }

        return this;
    }

    private void ResolveSeatPositions()
    {
        if (seatPositions != null && seatPositions.Length > 0)
            return;

        if (autoCollectSeatPositions)
        {
            List<Transform> collected = new List<Transform>();

            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child == transform || !IsSeatPositionMarker(child))
                    continue;

                collected.Add(child);
            }

            if (collected.Count > 0)
            {
                seatPositions = collected.ToArray();
                return;
            }
        }

        seatPositions = new Transform[] { transform };
    }

    private bool IsSeatPositionMarker(Transform candidate)
    {
        if (string.IsNullOrEmpty(seatPositionTag) || !candidate.CompareTag(seatPositionTag))
            return false;

        // Skip group nodes (for example "SeatPositions") that only contain
        // other seat markers — the leaf markers are the actual seat spots.
        return !HasTaggedDescendant(candidate);
    }

    private bool HasTaggedDescendant(Transform root)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child != root && child.CompareTag(seatPositionTag))
                return true;
        }

        return false;
    }

    // Register with SeatManager so it can track active benches and seats.
    // OnEnable covers runtime-spawned benches; Start covers scene-load ordering
    // (SeatManager.Instance is only guaranteed after all Awakes have run).
    private void OnEnable()
    {
        if (BenchRoot == this)
            SeatManager.Instance?.RegisterSeat(this);
    }

    private void Start()
    {
        if (BenchRoot == this)
            SeatManager.Instance?.RegisterSeat(this);
    }

    private void OnDisable()
    {
        if (BenchRoot == this)
            SeatManager.Instance?.UnregisterSeat(this);
    }

    private void OnDestroy()
    {
        if (BenchRoot == this)
            SeatManager.Instance?.UnregisterSeat(this);
    }

    // ==================================================
    // SITTING
    // ==================================================

    public bool TrySit(GameObject character)
    {
        SeatManager manager = SeatManager.Instance;
        return manager != null && manager.TrySit(BenchRoot, character);
    }

    public bool TrySit(GameObject character, int seatIndex)
    {
        SeatManager manager = SeatManager.Instance;
        return manager != null && manager.TrySit(BenchRoot, seatIndex, character);
    }

    /// <summary>
    /// Called by SeatManager after it has reserved a seat. Starts the sit
    /// animation and marks the local seat occupied.
    /// </summary>
    internal bool BeginSit(GameObject character, int seatIndex)
    {
        if (character == null)
            return false;

        if (seatIndex < 0 || seatIndex >= seatPositions.Length)
            return false;

        if (occupiedSeats[seatIndex] || currentOccupants[seatIndex] != null)
            return false;

        if (seatPositions[seatIndex] == null)
            return false;

        if (sitAnimationCoroutines[seatIndex] != null ||
            standAnimationCoroutines[seatIndex] != null)
            return false;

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

        // Disable movement and physics
        MovementLock.GetOrAdd(character).Lock();

        // Start sitting animation
        sitAnimationCoroutines[seatIndex] =
            StartCoroutine(
                HopToSeatAnimation(character, seatIndex)
            );

        return true;
    }

    private int GetSeatCount()
    {
        return seatPositions != null ? seatPositions.Length : 0;
    }

    private int GetOccupiedCount()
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

    private bool GetIsFullyOccupied()
    {
        return GetOccupiedCount() >= GetSeatCount();
    }

    private IReadOnlyList<Transform> GetSeatPositions()
    {
        return seatPositions;
    }

    private Transform GetSeatPositionInternal(int seatIndex)
    {
        if (seatIndex < 0 || seatIndex >= GetSeatCount())
            return null;

        return seatPositions[seatIndex];
    }

    private bool IsSeatOccupiedInternal(int seatIndex)
    {
        return seatIndex >= 0 &&
               seatIndex < GetSeatCount() &&
               occupiedSeats != null &&
               occupiedSeats[seatIndex];
    }

    private bool IsCharacterSeatedInternal(GameObject character)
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
        SeatManager manager = SeatManager.Instance;

        if (manager != null && manager.TryStand(BenchRoot, character))
            return true;

        return BenchRoot.TryStandInternal(character);
    }

    /// <summary>
    /// Called by SeatManager for a specific seat index.
    /// </summary>
    public void StandUp(int seatIndex)
    {
        SeatManager manager = SeatManager.Instance;

        if (manager != null && manager.StandUp(BenchRoot, seatIndex))
            return;

        BenchRoot.BeginStandInternal(seatIndex, null);
    }

    internal bool BeginStand(int seatIndex, System.Action onComplete)
    {
        return BeginStandInternal(seatIndex, onComplete);
    }

    private bool BeginStandInternal(int seatIndex, System.Action onComplete)
    {
        if (seatIndex < 0 || seatIndex >= occupiedSeats.Length)
            return false;

        if (!occupiedSeats[seatIndex])
            return false;

        if (currentOccupants[seatIndex] == null)
            return false;

        // Prevent multiple stand-up animations
        if (standAnimationCoroutines[seatIndex] != null)
            return false;

        GameObject character = currentOccupants[seatIndex];

        // Start hop-off animation
        standAnimationCoroutines[seatIndex] =
            StartCoroutine(
                HopOffSeatAnimation(character, seatIndex, onComplete)
            );

        return true;
    }

    private bool TryStandInternal(GameObject character)
    {
        if (character == null || occupiedSeats == null)
            return false;

        for (int i = 0; i < occupiedSeats.Length; i++)
        {
            if (occupiedSeats[i] && currentOccupants[i] == character)
            {
                BeginStandInternal(i, null);
                return true;
            }
        }

        return false;
    }

    // ==================================================
    // HOP OFF BENCH
    // ==================================================

    private IEnumerator HopOffSeatAnimation(
        GameObject character,
        int seatIndex,
        System.Action onComplete)
    {
        yield return HopArcRoutine(
            character,
            originalPositions[seatIndex],
            originalRotations[seatIndex],
            standAnimationDuration,
            () =>
            {
                // Restore physics and movement AFTER landing
                character.GetComponent<MovementLock>()?.Unlock();

                // Clear seat information
                currentOccupants[seatIndex] = null;
                occupantSpriteRenderers[seatIndex] = null;

                occupiedSeats[seatIndex] = false;

                standAnimationCoroutines[seatIndex] = null;

                onComplete?.Invoke();
            }
        );
    }

}
