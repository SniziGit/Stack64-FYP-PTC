using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Conventional 2D sprite animation for characters.
///
/// Two modes, picked automatically:
///  - Animator mode: if an Animator (with a controller) is found on the
///    target sprite, this component only drives its parameters
///    (walk bool + optional speed float) and facing. Animation clips
///    handle the visuals.
///  - Procedural mode: bounce, squash/stretch, teeter, and auto-flip are
///    applied to the target transform, and the SpriteRenderer's sprite is
///    swapped between idle and walk states.
///
/// Idle/walk sprites come from the serialized fields, or from a
/// CharacterVisualProfile when one is assigned (profile takes priority).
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

    [Header("Sprite States")]
    [Tooltip("Sprite shown while idle. If empty, the sprite present at startup is used")]
    [SerializeField] private Sprite idleSprite;

    [Tooltip("Sprite shown while walking. Falls back to the idle sprite when empty")]
    [SerializeField] private Sprite walkSprite;

    //[Tooltip("Optional profile whose idle/walk sprites override the fields above")]
    //[SerializeField] private CharacterVisualProfile profile;

    [Header("Animator (optional)")]
    [Tooltip("Bool parameter set while walking. Only used when an Animator is present")]
    [SerializeField] private string walkBoolParam = "IsWalking";

    [Tooltip("Float parameter driven by movement speed. Leave empty to disable")]
    [SerializeField] private string speedFloatParam = "Speed";

    [Header("References")]
    [Tooltip("The sprite object to animate. If null, uses the GameObject itself")]
    [SerializeField] private GameObject targetSprite;

    // Cached components and initial transform values
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private bool useAnimator;
    private int walkBoolHash;
    private int speedFloatHash;
    private bool hasWalkBoolParam;
    private bool hasSpeedFloatParam;
    private bool baseFlipX;

    private Vector3 baseScale;
    private Quaternion baseRotation;
    private Vector3 baseLocalPos;
    private float bounceTimer;
    private Vector3 lastPosition;
    private float facingSign = 1f;
    private Sprite defaultSprite;
    private float currentSpeed;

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

    /// <summary>
    /// True when an Animator is driving this character's visuals.
    /// Procedural bounce/squash and sprite swapping are skipped in that case.
    /// </summary>
    public bool UsingAnimator => useAnimator;

    private void Awake()
    {
        // Auto-assign target if not set
        if (targetSprite == null)
            targetSprite = gameObject;

        ResolveComponents();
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
        ResolveComponents();
        InitializeBaseValues();
    }

    /// <summary>
    /// Resolves the SpriteRenderer and Animator used for 2D animation,
    /// and captures the sprite present at startup as the default.
    /// </summary>
    private void ResolveComponents()
    {
        spriteRenderer = targetSprite != null
            ? targetSprite.GetComponent<SpriteRenderer>()
                ?? targetSprite.GetComponentInChildren<SpriteRenderer>()
            : null;

        animator = targetSprite != null
            ? targetSprite.GetComponent<Animator>()
                ?? targetSprite.GetComponentInChildren<Animator>()
            : null;
        if (animator == null)
            animator = GetComponent<Animator>();

        useAnimator = animator != null && animator.runtimeAnimatorController != null;

        if (spriteRenderer != null)
        {
            defaultSprite = spriteRenderer.sprite;
            baseFlipX = spriteRenderer.flipX;
        }
        else
        {
            defaultSprite = null;
            baseFlipX = false;
        }

        // Cache animator parameter hashes once
        walkBoolHash = Animator.StringToHash(walkBoolParam);
        speedFloatHash = Animator.StringToHash(speedFloatParam);
        hasWalkBoolParam = false;
        hasSpeedFloatParam = false;

        if (useAnimator)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.type == AnimatorControllerParameterType.Bool && p.nameHash == walkBoolHash)
                    hasWalkBoolParam = true;
                else if (p.type == AnimatorControllerParameterType.Float && p.nameHash == speedFloatHash)
                    hasSpeedFloatParam = true;
            }
        }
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
    }

    /// <summary>
    /// Sets the character's movement state.
    /// Drives the Animator parameters when an Animator is present,
    /// otherwise swaps idle/walk sprites and plays the procedural bounce.
    /// </summary>
    public void SetMoving(bool moving)
    {
        IsAnimating = moving;

        if (moving == IsWalking)
            return;

        IsWalking = moving;

        if (useAnimator)
        {
            if (hasWalkBoolParam)
                animator.SetBool(walkBoolHash, moving);
        }
        //else
        //{
        //    ApplySprite(moving);
        //}
    }

    /// <summary>
    /// Convenience overload that derives movement state from a NavMeshAgent's velocity.
    /// </summary>
    public void SetMovingFromAgent(NavMeshAgent agent)
    {
        currentSpeed = agent != null && agent.enabled ? agent.velocity.magnitude : 0f;
        SetMoving(currentSpeed > 0.1f);
    }

    /// <summary>
    /// Picks the sprite for the given movement state.
    /// Profile sprites take priority, then the serialized fields,
    /// then the sprite captured at startup.
    /// </summary>
    //private Sprite ResolveStateSprite(bool walking)
    //{
    //    if (profile != null)
    //    {
    //        CharacterVisualState state = profile.GetState(walking);
    //        if (state != null && state.sprite != null)
    //            return state.sprite;
    //    }

    //    Sprite sprite = walking ? walkSprite : idleSprite;

    //    // No dedicated walk sprite → keep showing the idle look while walking
    //    if (sprite == null && walking)
    //        sprite = idleSprite;

    //    return sprite != null ? sprite : defaultSprite;
    //}

    /// <summary>
    /// Swaps the SpriteRenderer's sprite for the given movement state.
    /// </summary>
    //private void ApplySprite(bool walking)
    //{
    //    if (spriteRenderer == null)
    //        return;

    //    Sprite sprite = ResolveStateSprite(walking);
    //    if (sprite != null)
    //        spriteRenderer.sprite = sprite;
    //}

    private void Update()
    {
        UpdateFacing();

        if (useAnimator)
        {
            // Drive the speed parameter every frame while walking
            if (hasSpeedFloatParam)
                animator.SetFloat(speedFloatHash, IsWalking ? currentSpeed : 0f);

            // Conventional flip via SpriteRenderer instead of scale
            if (spriteRenderer != null)
                spriteRenderer.flipX = baseFlipX != (facingSign < 0f);
        }
        else
        {
            Animate();
        }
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
