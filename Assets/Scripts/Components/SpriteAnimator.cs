using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Provides reusable bounce, squash, and teeter animation for character sprites.
/// Extracted from Player.cs and NPC.cs to eliminate code duplication.
/// Attach this component to any GameObject with a sprite that needs bounce animation during movement.
/// </summary>
public class SpriteAnimator : MonoBehaviour
{
    [Header("Animation Settings")]
    [Tooltip("Maximum vertical offset during bounce")]
    [SerializeField] private float bounceHeight = 0.15f;

    [Tooltip("Time for one complete bounce cycle")]
    [SerializeField] private float bounceDuration = 0.5f;

    [Tooltip("Intensity of squash/stretch effect")]
    [SerializeField] private float squashAmount = 0.15f;

    [Tooltip("Maximum rotation sway in degrees")]
    [SerializeField] private float teeterAmount = 5f;

    [Tooltip("Speed at which animation returns to base state when idle")]
    [SerializeField] private float resetLerpSpeed = 6f;

    [Header("Facing")]
    [Tooltip("Flip the sprite horizontally based on movement direction")]
    [SerializeField] private bool autoFlip = true;

    [Tooltip("Minimum horizontal movement per frame required to update facing")]
    [SerializeField] private float flipThreshold = 0.0001f;

    [Header("References")]
    [Tooltip("The sprite to animate. If null, uses the GameObject itself")]
    [SerializeField] private GameObject targetSprite;

    [Tooltip("Optional SpriteTo3D on the target sprite whose walk/idle materials are swapped with movement state")]
    [SerializeField] private SpriteTo3D spriteTo3D;

    // Cached initial transform values
    private Vector3 baseScale;
    private Quaternion baseRotation;
    private Vector3 baseLocalPos;
    private float bounceTimer;
    private bool hasInitializedBaseValues;
    private Vector3 lastPosition;
    private float facingSign = 1f;

    /// <summary>
    /// External flag to control animation state
    /// Set to true when character is moving, false when idle
    /// </summary>
    public bool IsAnimating { get; set; }

    /// <summary>
    /// Whether the character is currently in the moving state.
    /// Updated by SetMoving/SetMovingFromAgent.
    /// </summary>
    public bool IsWalking { get; private set; }

    /// <summary>
    /// If true, disables rotation (teeter) but keeps bounce and squash/stretch
    /// Use this when you need manual control over rotation
    /// </summary>
    public bool DisableRotation { get; set; }

    private void Awake()
    {
        // Auto-assign target if not set
        if (targetSprite == null)
            targetSprite = gameObject;

        ResolveSpriteTo3D();
        InitializeBaseValues();
        lastPosition = transform.position;
    }

    /// <summary>
    /// Sets the target sprite to animate
    /// Call this if you need to change the target after Awake
    /// </summary>
    public void SetTargetSprite(GameObject newTarget)
    {
        if (newTarget == null)
        {
            Debug.LogWarning("SpriteAnimator: Cannot set null target", this);
            return;
        }

        targetSprite = newTarget;
        ResolveSpriteTo3D();
        InitializeBaseValues();
    }

    private bool spriteTo3DAutoResolved;

    /// <summary>
    /// Resolves the SpriteTo3D used for walk/idle material swaps.
    /// Keeps an explicitly assigned reference; otherwise auto-finds one
    /// on the target sprite or its children.
    /// </summary>
    private void ResolveSpriteTo3D()
    {
        if (spriteTo3D != null && !spriteTo3DAutoResolved)
            return;

        spriteTo3D = targetSprite != null
            ? targetSprite.GetComponent<SpriteTo3D>()
                ?? targetSprite.GetComponentInChildren<SpriteTo3D>()
            : null;
        spriteTo3DAutoResolved = spriteTo3D != null;
    }

    /// <summary>
    /// Sets the character's movement state.
    /// Drives the bounce animation (IsAnimating) and swaps walk/idle
    /// materials on the target's SpriteTo3D when the state changes.
    /// </summary>
    public void SetMoving(bool moving)
    {
        IsAnimating = moving;

        if (moving == IsWalking)
            return;

        IsWalking = moving;

        if (spriteTo3D != null)
            spriteTo3D.SetWalkMaterials(moving);
    }

    /// <summary>
    /// Convenience overload that derives movement state from a NavMeshAgent's velocity.
    /// </summary>
    public void SetMovingFromAgent(NavMeshAgent agent)
    {
        SetMoving(agent != null && agent.enabled && agent.velocity.magnitude > 0.1f);
    }

    /// <summary>
    /// Initializes/caches the base transform values
    /// Called in Awake and when target is changed
    /// </summary>
    private void InitializeBaseValues()
    {
        if (targetSprite == null)
            return;

        baseScale = targetSprite.transform.localScale;
        baseRotation = targetSprite.transform.localRotation;
        baseLocalPos = targetSprite.transform.localPosition;
        hasInitializedBaseValues = true;
    }

    private void Update()
    {
        UpdateFacing();
        Animate();
    }

    /// <summary>
    /// Flips the sprite horizontally based on the GameObject's movement direction.
    /// Negative X movement faces left, positive X movement faces right.
    /// </summary>
    private void UpdateFacing()
    {
        if (!autoFlip)
            return;

        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;

        if (delta.x < -flipThreshold)
            facingSign = -1f;
        else if (delta.x > flipThreshold)
            facingSign = 1f;
    }

    /// <summary>
    /// Main animation loop - handles bounce, squash, and teeter effects
    /// </summary>
    private void Animate()
    {
        if (IsAnimating)
        {
            AnimateBouncing();
        }
        else
        {
            ResetToBaseState();
        }
    }

    /// <summary>
    /// Applies bouncing animation when character is moving
    /// Uses sine wave for natural gravity feel
    /// </summary>
    private void AnimateBouncing()
    {
        // Advance bounce timer
        bounceTimer += Time.deltaTime;

        // Normalize bounce cycle to [0..1]
        float t = (bounceTimer % bounceDuration) / bounceDuration;

        // Ball bounce curve: fast fall, squash, slow rise
        float bounceCurve = Mathf.Sin(t * Mathf.PI);

        // Apply vertical bounce
        targetSprite.transform.localPosition = baseLocalPos + new Vector3(0, bounceCurve * bounceHeight, 0);

        // Apply squash/stretch at ground contact (inverse of bounce)
        float squash = (1 - bounceCurve) * squashAmount;
        targetSprite.transform.localScale = new Vector3(
            (baseScale.x + squash) * facingSign,
            baseScale.y - squash,
            baseScale.z
        );

        // Apply teeter sway rotation (only if rotation is not disabled)
        if (!DisableRotation)
        {
            targetSprite.transform.localRotation = baseRotation * Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI * 2f) * teeterAmount);
        }
    }

    /// <summary>
    /// Smoothly resets sprite to base state when idle
    /// Uses linear interpolation for smooth transition
    /// </summary>
    private void ResetToBaseState()
    {
        Vector3 targetScale = new Vector3(baseScale.x * facingSign, baseScale.y, baseScale.z);
        targetSprite.transform.localScale = Vector3.Lerp(targetSprite.transform.localScale, targetScale, Time.deltaTime * resetLerpSpeed);
        // Only reset rotation if DisableRotation is false
        if (!DisableRotation)
        {
            targetSprite.transform.localRotation = Quaternion.Lerp(targetSprite.transform.localRotation, baseRotation, Time.deltaTime * resetLerpSpeed);
        }
        targetSprite.transform.localPosition = Vector3.Lerp(targetSprite.transform.localPosition, baseLocalPos, Time.deltaTime * resetLerpSpeed);

        // Reset bounce cycle for consistent animation start
        bounceTimer = 0f;
    }

    /// <summary>
    /// Manually trigger animation reset (useful for instant state changes)
    /// </summary>
    public void ForceReset()
    {
        targetSprite.transform.localScale = new Vector3(baseScale.x * facingSign, baseScale.y, baseScale.z);
        targetSprite.transform.localRotation = baseRotation;
        targetSprite.transform.localPosition = baseLocalPos;
        bounceTimer = 0f;
    }
}
