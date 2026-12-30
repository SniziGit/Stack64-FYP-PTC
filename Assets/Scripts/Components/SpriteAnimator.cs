using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 2D sprite animation for characters with automatic movement detection.
///
/// Two modes, picked automatically:
///  - Animator mode: if an Animator (with a controller) is found on the
///    target sprite, this component only drives its parameters
///    (walk bool + optional speed float) and facing. Animation clips
///    handle the visuals. Auto-detect movement is disabled in this mode.
///  - Procedural mode: bounce, squash/stretch, teeter, and auto-flip are
///    applied to the target transform. Animation is automatically
///    triggered by transform movement unless autoDetectMovement is false.
/// </summary>
public class SpriteAnimator : MonoBehaviour
{
    [Header("Animation Settings")]
    [SerializeField] private float bounceHeight = 0.15f;
    [SerializeField] private float bounceDuration = 0.5f;
    [SerializeField] private float squashAmount = 0.15f;
    [SerializeField] private float teeterAmount = 5f;
    [SerializeField] private float resetLerpSpeed = 6f;
    [SerializeField] private bool autoDetectMovement = true;
    [SerializeField] private float movementThreshold = 0.001f;

    [Header("Facing")]
    [SerializeField] private bool autoFlip = true;
    [SerializeField] private float flipThreshold = 0.0001f;

    [Header("Animator (optional)")]
    [SerializeField] private string walkBoolParam = "IsWalking";
    [SerializeField] private string speedFloatParam = "Speed";

    [Header("References")]
    [SerializeField] private GameObject targetSprite;

    // Cached components
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private bool useAnimator;

    // Base transform values
    private Vector3 baseScale;
    private Quaternion baseRotation;
    private Vector3 baseLocalPos;
    private bool baseFlipX;

    // Animation state
    private float bounceTimer;
    private Vector3 lastPosition;
    private float facingSign = 1f;
    private float currentSpeed;

    // Animator parameter hashes (lazy initialized)
    private int? walkBoolHash;
    private int? speedFloatHash;

    /// <summary>
    /// External animation control. Only used when autoDetectMovement is false or using Animator.
    /// </summary>
    public bool IsAnimating { get; set; }

    /// <summary>
    /// Current walking state (used for Animator parameter).
    /// </summary>
    public bool IsWalking { get; private set; }

    /// <summary>
    /// Disables rotation (teeter) but keeps bounce and squash/stretch.
    /// </summary>
    public bool DisableRotation { get; set; }

    /// <summary>
    /// True when an Animator is driving visuals.
    /// </summary>
    public bool UsingAnimator => useAnimator;

    private void Awake()
    {
        targetSprite ??= gameObject;
        ResolveComponents();
        InitializeBaseValues();
        lastPosition = transform.position;
    }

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

    private void ResolveComponents()
    {
        spriteRenderer = targetSprite.GetComponent<SpriteRenderer>();
        animator = targetSprite.GetComponent<Animator>() ?? GetComponent<Animator>();
        useAnimator = animator != null && animator.runtimeAnimatorController != null;

        if (spriteRenderer != null)
            baseFlipX = spriteRenderer.flipX;
    }

    private void InitializeBaseValues()
    {
        if (targetSprite == null) return;
        baseScale = targetSprite.transform.localScale;
        baseRotation = targetSprite.transform.localRotation;
        baseLocalPos = targetSprite.transform.localPosition;
    }

    /// <summary>
    /// Sets movement state manually. Required when using Animator or when autoDetectMovement is false.
    /// </summary>
    public void SetMoving(bool moving)
    {
        IsAnimating = moving;

        if (moving == IsWalking) return;
        IsWalking = moving;

        if (useAnimator)
            TrySetAnimatorBool(walkBoolParam, moving);
    }

    /// <summary>
    /// Derives movement state from NavMeshAgent velocity.
    /// </summary>
    public void SetMovingFromAgent(NavMeshAgent agent)
    {
        currentSpeed = agent != null && agent.enabled ? agent.velocity.magnitude : 0f;
        SetMoving(currentSpeed > 0.1f);
    }

    private void Update()
    {
        Vector3 positionDelta = transform.position - lastPosition;
        lastPosition = transform.position;

        UpdateFacing(positionDelta);

        // Auto-detect movement from transform changes
        if (autoDetectMovement && !useAnimator)
            IsAnimating = positionDelta.magnitude > movementThreshold;

        if (useAnimator)
        {
            TrySetAnimatorFloat(speedFloatParam, IsWalking ? currentSpeed : 0f);
            if (spriteRenderer != null)
                spriteRenderer.flipX = baseFlipX != (facingSign < 0f);
        }
        else
        {
            Animate();
        }
    }

    private void UpdateFacing(Vector3 positionDelta)
    {
        if (!autoFlip) return;

        if (positionDelta.x < -flipThreshold)
            facingSign = -1f;
        else if (positionDelta.x > flipThreshold)
            facingSign = 1f;
    }

    private void Animate()
    {
        if (IsAnimating)
            AnimateBouncing();
        else
            ResetToBaseState();
    }

    private void AnimateBouncing()
    {
        bounceTimer += Time.deltaTime;
        float t = (bounceTimer % bounceDuration) / bounceDuration;
        float bounceCurve = Mathf.Sin(t * Mathf.PI);

        targetSprite.transform.localPosition = baseLocalPos + new Vector3(0, bounceCurve * bounceHeight, 0);

        float squash = (1 - bounceCurve) * squashAmount;
        targetSprite.transform.localScale = new Vector3(
            (baseScale.x + squash) * facingSign,
            baseScale.y - squash,
            baseScale.z
        );

        if (!DisableRotation)
            targetSprite.transform.localRotation = baseRotation * Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI * 2f) * teeterAmount);
    }

    private void ResetToBaseState()
    {
        Vector3 targetScale = new Vector3(baseScale.x * facingSign, baseScale.y, baseScale.z);
        targetSprite.transform.localScale = Vector3.Lerp(targetSprite.transform.localScale, targetScale, Time.deltaTime * resetLerpSpeed);

        if (!DisableRotation)
            targetSprite.transform.localRotation = Quaternion.Lerp(targetSprite.transform.localRotation, baseRotation, Time.deltaTime * resetLerpSpeed);

        targetSprite.transform.localPosition = Vector3.Lerp(targetSprite.transform.localPosition, baseLocalPos, Time.deltaTime * resetLerpSpeed);
        bounceTimer = 0f;
    }

    /// <summary>
    /// Instantly resets animation to base state.
    /// </summary>
    public void ForceReset()
    {
        targetSprite.transform.localScale = new Vector3(baseScale.x * facingSign, baseScale.y, baseScale.z);
        targetSprite.transform.localRotation = baseRotation;
        targetSprite.transform.localPosition = baseLocalPos;
        bounceTimer = 0f;
    }

    // Lazy animator parameter helpers - avoids pre-checking parameter existence
    private void TrySetAnimatorBool(string paramName, bool value)
    {
        if (!useAnimator || string.IsNullOrEmpty(paramName)) return;

        walkBoolHash ??= Animator.StringToHash(paramName);
        animator.SetBool(walkBoolHash.Value, value);
    }

    private void TrySetAnimatorFloat(string paramName, float value)
    {
        if (!useAnimator || string.IsNullOrEmpty(paramName)) return;

        speedFloatHash ??= Animator.StringToHash(paramName);
        animator.SetFloat(speedFloatHash.Value, value);
    }
}
