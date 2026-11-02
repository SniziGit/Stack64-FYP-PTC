using UnityEngine;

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

    [Header("References")]
    [Tooltip("The sprite to animate. If null, uses the GameObject itself")]
    [SerializeField] private GameObject targetSprite;

    // Cached initial transform values
    private Vector3 baseScale;
    private Quaternion baseRotation;
    private Vector3 baseLocalPos;
    private float bounceTimer;
    private bool hasInitializedBaseValues;

    /// <summary>
    /// External flag to control animation state
    /// Set to true when character is moving, false when idle
    /// </summary>
    public bool IsAnimating { get; set; }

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

        InitializeBaseValues();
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
        InitializeBaseValues();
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
        Animate();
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
            baseScale.x + squash,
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
        targetSprite.transform.localScale = Vector3.Lerp(targetSprite.transform.localScale, baseScale, Time.deltaTime * resetLerpSpeed);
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
        targetSprite.transform.localScale = baseScale;
        targetSprite.transform.localRotation = baseRotation;
        targetSprite.transform.localPosition = baseLocalPos;
        bounceTimer = 0f;
    }
}
