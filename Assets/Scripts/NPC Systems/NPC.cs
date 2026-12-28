using UnityEngine;
using NPC_Systems;


/// <summary>
/// Legacy NPC facade — now a <see cref="NonPC"/>, so every NPC automatically
/// gets the unified systems: personality traits, home zone, perception
/// (sensor), speech bubbles, queues and the SimpleNPCBrain decision loop.
///
/// Keeps the original follow-the-player behaviour via the NPCFollow
/// component (direct transform mode, preserving legacy behavior).
/// Uses SpriteAnimator component for bounce animation.
/// </summary>
[RequireComponent(typeof(SpriteAnimator))]
public class NPC : NonPC
{
    [Header("References")]
    [SerializeField] private GameObject characterSprite;

    [Header("Follow Settings")]
    [Tooltip("Speed when following player")]
    [SerializeField] private float followSpeed = 2f;

    [Tooltip("Stop distance when following")]
    [SerializeField] private float followStopDistance = 0.1f;

    private SpriteAnimator spriteAnimator;
    private NPCFollow follow;
    private bool wantsToFollow;

    /// <summary>
    /// Whether NPC is currently following the player
    /// </summary>
    public bool followingPlayer => follow != null && follow.IsFollowing;

    protected override void Awake()
    {
        base.Awake();

        spriteAnimator = GetComponent<SpriteAnimator>();

        // Auto-assign character sprite if not set
        if (characterSprite == null)
            characterSprite = gameObject;

        // Configure SpriteAnimator target
        if (spriteAnimator != null)
        {
            spriteAnimator.SetTargetSprite(characterSprite);
        }

        // Only configure NPCFollow when this NPC added it.
        // A pre-existing (scene-serialized or shared) NPCFollow keeps its
        // own inspector settings — e.g. objects also driven by
        // NPCStorylineController must not have their follow config stomped.
        // NPCFollow requires a NavMeshAgent (auto-added via RequireComponent).
        follow = GetComponent<NPCFollow>();
        if (follow == null)
        {
            follow = gameObject.AddComponent<NPCFollow>();
            follow.SetMoveSpeed(followSpeed);
            follow.SetFollowRange(followStopDistance, followStopDistance);
        }
    }

    private void Update()
    {
        // Acquire the player target lazily, matching legacy behavior
        if (wantsToFollow && (follow.Target == null || !follow.IsFollowing))
        {
            TryStartFollowing();
        }
    }

    private void TryStartFollowing()
    {
        Player player = FindFirstObjectByType<Player>();
        if (player != null)
        {
            follow.StartFollowing(player.transform);
        }
    }

    /// <summary>
    /// Start following the player
    /// </summary>
    public void StartFollowingPlayer()
    {
        wantsToFollow = true;
        TryStartFollowing();
    }

    /// <summary>
    /// Stop following the player
    /// </summary>
    public void StopFollowingPlayer()
    {
        wantsToFollow = false;
        if (follow != null)
        {
            follow.StopFollowing();
        }
        if (spriteAnimator != null)
        {
            spriteAnimator.SetMoving(false);
        }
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
