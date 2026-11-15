using UnityEngine;


    /// <summary>
    /// NPC character with optional player following behavior.
    /// Uses SpriteAnimator component for bounce animation (extracted from this class).
    /// Movement can be controlled externally or via simple follow logic.
    /// </summary>
    [RequireComponent(typeof(SpriteAnimator))]
public class NPC : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject characterSprite;

    [Header("Follow Settings")]
    [Tooltip("Speed when following player")]
    [SerializeField] private float followSpeed = 2f;

    [Tooltip("Stop distance when following")]
    [SerializeField] private float followStopDistance = 0.1f;

    private SpriteAnimator spriteAnimator;
    private Transform followTarget;

    /// <summary>
    /// Whether NPC is currently following the player
    /// </summary>
    public bool followingPlayer { get; set; }

    private void Awake()
    {
        spriteAnimator = GetComponent<SpriteAnimator>();

        // Auto-assign character sprite if not set
        if (characterSprite == null)
            characterSprite = gameObject;

        // Configure SpriteAnimator target
        if (spriteAnimator != null)
        {
            spriteAnimator.SetTargetSprite(characterSprite);
        }
    }

    private void Update()
    {
        // Handle player following
        if (followingPlayer)
        {
            Player player = FindFirstObjectByType<Player>();
            if (player != null)
            {
                MoveTowards(player.transform);
            }
        }
    }

    /// <summary>
    /// Moves NPC towards a target transform
    /// Uses direct transform movement (not NavMesh)
    /// </summary>
    private void MoveTowards(Transform target)
    {
        if (target == null)
            return;

        float distance = Vector3.Distance(transform.position, target.position);

        if (distance > followStopDistance)
        {
            transform.position = Vector3.MoveTowards(transform.position, target.position, followSpeed * Time.deltaTime);
            spriteAnimator.IsAnimating = true;
        }
        else
        {
            spriteAnimator.IsAnimating = false;
        }
    }

    /// <summary>
    /// Start following the player
    /// </summary>
    public void StartFollowingPlayer()
    {
        followingPlayer = true;
    }

    /// <summary>
    /// Stop following the player
    /// </summary>
    public void StopFollowingPlayer()
    {
        followingPlayer = false;
        spriteAnimator.IsAnimating = false;
    }

    /// <summary>
    /// Manually set whether animation should play
    /// Useful when movement is controlled externally
    /// </summary>
    public void SetAnimating(bool animating)
    {
        if (spriteAnimator != null)
        {
            spriteAnimator.IsAnimating = animating;
        }
    }

    /// <summary>
    /// Triggers a brief animation for dialogue interactions
    /// Can be called externally via dialogue system events
    /// </summary>
    public void TriggerAnimation()
    {
        if (spriteAnimator != null)
        {
            spriteAnimator.IsAnimating = true;
        }
    }
}
