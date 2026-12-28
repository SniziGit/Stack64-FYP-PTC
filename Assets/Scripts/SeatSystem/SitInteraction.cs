using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Bench-level sitting interaction. Attach one instance to a bench (or seat
/// group) and assign seatPositions, or let it auto-collect child transforms
/// tagged with seatPositionTag. SitInteraction components found under another
/// SitInteraction are treated as seat markers and disable themselves.
/// Occupancy is owned by SeatManager; this component only resolves seat
/// positions and plays the hop animations.
/// </summary>
public class SitInteraction : MonoBehaviour
{
    [Header("Seat Settings")]
    [SerializeField] private Transform[] seatPositions;
    [SerializeField] private bool autoCollectSeatPositions = true;
    [SerializeField] private string seatPositionTag = "Seat";
    [SerializeField] private float seatHeightOffset = 0f;

    [Tooltip("Allow the player to sit on this bench. Disable for NPC-only map seats.")]
    public bool AllowPlayerSeating = true;

    [Header("Animation Settings")]
    [SerializeField] private float sitAnimationDuration = 0.4f;
    [SerializeField] private float standAnimationDuration = 0.4f;
    [SerializeField] private float hopHeight = 0.5f;

    // Per-seat animation state — occupancy itself lives in SeatManager.Seat
    private Coroutine[] sitCoroutines;
    private Coroutine[] standCoroutines;
    private Vector3[] originalPositions;
    private Quaternion[] originalRotations;
    private Vector3[] originalScales;
    private Vector3[] originalSeatOffsets; // Store offset from seat instead of absolute position

    private SitInteraction benchRoot;

    /// <summary>The bench this object belongs to (itself when it is the bench).</summary>
    public SitInteraction BenchRoot => benchRoot != null ? benchRoot : FindBenchRoot();

    public int TotalSeats => BenchRoot.GetSeatCount();

    /// <summary>
    /// Resolves serialized or auto-collected seat positions without requiring
    /// Awake. Safe to call from editor tooling before play mode.
    /// </summary>
    public void RefreshSeatPositions()
    {
        if (seatPositions == null || seatPositions.Length == 0)
            ResolveSeatPositions();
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

        sitCoroutines = new Coroutine[seatCount];
        standCoroutines = new Coroutine[seatCount];
        originalPositions = new Vector3[seatCount];
        originalRotations = new Quaternion[seatCount];
        originalScales = new Vector3[seatCount];
        originalSeatOffsets = new Vector3[seatCount];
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
    // SEAT POSITION QUERIES
    // ==================================================

    public Transform GetSeatPosition(int seatIndex)
    {
        BenchRoot.RefreshSeatPositions();
        return BenchRoot.GetSeatPositionInternal(seatIndex);
    }

    /// <summary>
    /// Returns the world position of the seat spot nearest to the given
    /// position — the point a character actually sits at. Falls back to this
    /// object's position when no seat positions are assigned.
    /// </summary>
    public Vector3 GetInteractionPoint(Vector3 fromPosition)
    {
        BenchRoot.RefreshSeatPositions();
        Transform[] positions = BenchRoot.seatPositions;
        if (positions == null || positions.Length == 0)
            return transform.position;

        float nearestDistance = Mathf.Infinity;
        Vector3 nearest = transform.position;

        foreach (Transform seatPosition in positions)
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

    private int GetSeatCount()
    {
        RefreshSeatPositions();
        return seatPositions != null ? seatPositions.Length : 0;
    }

    private Transform GetSeatPositionInternal(int seatIndex)
    {
        if (seatIndex < 0 || seatIndex >= GetSeatCount())
            return null;

        return seatPositions[seatIndex];
    }

    // ==================================================
    // SEATMANAGER DELEGATES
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

    public bool TryStand(GameObject character)
    {
        SeatManager manager = SeatManager.Instance;
        return manager != null && manager.TryStand(BenchRoot, character);
    }

    public void StandUp(int seatIndex)
    {
        SeatManager.Instance?.StandUp(BenchRoot, seatIndex);
    }

    // ==================================================
    // SIT ANIMATION (called by SeatManager)
    // ==================================================

    /// <summary>
    /// Called by SeatManager after it has reserved a seat. Starts the sit
    /// animation.
    /// </summary>
    internal bool BeginSit(GameObject character, int seatIndex)
    {
        if (character == null ||
            seatIndex < 0 || seatIndex >= seatPositions.Length ||
            seatPositions[seatIndex] == null ||
            sitCoroutines[seatIndex] != null ||
            standCoroutines[seatIndex] != null)
            return false;

        // Save original position, rotation, and scale
        originalPositions[seatIndex] = character.transform.position;
        originalRotations[seatIndex] = character.transform.rotation;
        originalScales[seatIndex] = character.transform.localScale;
        
        // Save offset from seat (this handles vehicle relocation)
        originalSeatOffsets[seatIndex] = character.transform.position - seatPositions[seatIndex].position;

        // Disable movement and physics
        MovementLock.GetOrAdd(character).Lock();

        // Disable SpriteAnimator to prevent scale modification while sitting
        SpriteAnimator spriteAnimator = character.GetComponent<SpriteAnimator>();
        if (spriteAnimator != null)
        {
            spriteAnimator.enabled = false;
            // Force reset scale immediately to prevent squash/stretch from persisting
            spriteAnimator.ForceReset();
        }

        sitCoroutines[seatIndex] =
            StartCoroutine(HopToSeatAnimation(character, seatIndex));

        return true;
    }

    private IEnumerator HopToSeatAnimation(GameObject character, int seatIndex)
    {
        Debug.Log("Sitting animation started!");

        Transform seat = seatPositions[seatIndex];
        Vector3 targetPosition = seat.position + Vector3.up * seatHeightOffset;

        yield return HopArcRoutine(
            character,
            targetPosition,
            null,
            sitAnimationDuration,
            () =>
            {
                sitCoroutines[seatIndex] = null;
                Debug.Log("Character successfully sat on bench!");
            },
            originalScales[seatIndex] // Restore original scale
        );
    }

    // ==================================================
    // STAND ANIMATION (called by SeatManager)
    // ==================================================

    /// <summary>
    /// Called by SeatManager for a specific seat index. The character is the
    /// seat's current occupant, resolved by SeatManager.
    /// </summary>
    internal bool BeginStand(int seatIndex, GameObject character, System.Action onComplete)
    {
        if (character == null ||
            seatIndex < 0 || seatIndex >= standCoroutines.Length ||
            standCoroutines[seatIndex] != null)
            return false;

        standCoroutines[seatIndex] =
            StartCoroutine(HopOffSeatAnimation(character, seatIndex, onComplete));

        return true;
    }

    private IEnumerator HopOffSeatAnimation(
        GameObject character,
        int seatIndex,
        System.Action onComplete)
    {
        // Calculate target position using offset from current seat position
        Vector3 targetPosition = seatPositions[seatIndex].position + originalSeatOffsets[seatIndex];
        
        // Force Y rotation to 0 immediately before animation starts
        Vector3 currentLocalRotation = character.transform.localEulerAngles;
        character.transform.localEulerAngles = new Vector3(currentLocalRotation.x, 0f, currentLocalRotation.z);
        
        // Don't interpolate rotation - just move position
        yield return HopArcRoutine(
            character,
            targetPosition,
            null, // No rotation interpolation
            standAnimationDuration,
            () =>
            {
                // Restore original scale
                character.transform.localScale = originalScales[seatIndex];

                // Restore physics and movement AFTER landing
                character.GetComponent<MovementLock>()?.Unlock();

                // Re-enable SpriteAnimator after standing up
                SpriteAnimator spriteAnimator = character.GetComponent<SpriteAnimator>();
                if (spriteAnimator != null)
                {
                    spriteAnimator.enabled = true;
                    spriteAnimator.ForceReset(); // Reset to base scale
                }

                standCoroutines[seatIndex] = null;
                onComplete?.Invoke();
            }
        );
    }

    // ==================================================
    // SHARED HOP ANIMATION
    // ==================================================

    /// <summary>
    /// Smoothly lerps to a target position with a parabolic arc, optionally
    /// slerping rotation, then invokes onComplete.
    /// </summary>
    private IEnumerator HopArcRoutine(
        GameObject character,
        Vector3 targetPosition,
        Quaternion? targetRotation,
        float duration,
        System.Action onComplete,
        Vector3? targetScale = null)
    {
        Vector3 startPosition = character.transform.position;
        Quaternion startRotation = character.transform.rotation;
        Vector3 startScale = character.transform.localScale;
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
            float hopOffset = Mathf.Sin(t * Mathf.PI) * hopHeight;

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

            // Restore scale if a target scale was given
            if (targetScale.HasValue)
            {
                character.transform.localScale = Vector3.Lerp(
                    startScale,
                    targetScale.Value,
                    smoothT
                );
            }

            yield return null;
        }

        // Ensure exact landing position, rotation, and scale
        character.transform.position = targetPosition;
        if (targetRotation.HasValue)
        {
            character.transform.rotation = targetRotation.Value;
        }
        if (targetScale.HasValue)
        {
            character.transform.localScale = targetScale.Value;
        }

        onComplete?.Invoke();
    }
}
