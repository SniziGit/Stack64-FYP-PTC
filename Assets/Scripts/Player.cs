using UnityEngine;
using UnityEngine.AI;
using TypewriterDialoguePackage.VisualEditor;

/// <summary>
/// Player controller handling navigation and input.
/// Uses SpriteAnimator component for bounce animation (extracted from this class).
/// Uses NavMeshAgent for movement.
/// </summary>
[RequireComponent(typeof(SpriteAnimator))]
public class Player : MonoBehaviour
{
    private NavMeshAgent agent;
    private SpriteAnimator spriteAnimator;
    private SpriteTo3D spriteTo3D;
    private bool isWalking;

    [Header("Movement Settings")]
    [SerializeField] private Joystick joystick;
    [SerializeField] private float arrivalThreshold = 0.1f;

    [Header("References")]
    [SerializeField] private GameObject characterSprite;

    /// <summary>
    /// Controls whether player can move
    /// Set by minigames or interactions
    /// </summary>
    public bool canMove = true;

    /// <summary>
    /// When true, Player.Update skips joystick input, path resets,
    /// and animation/material updates entirely.
    /// Used by minigames that drive the NavMeshAgent themselves.
    /// </summary>
    public bool externalControl;

    /// <summary>
    /// Singleton instance for easy access
    /// </summary>
    public Player Instance { get; private set; }

    private void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // Cache components
        agent = GetComponent<NavMeshAgent>();
        spriteAnimator = GetComponent<SpriteAnimator>();

        // Configure NavMeshAgent
        agent.updateRotation = false;

        // Configure SpriteAnimator target
        if (spriteAnimator != null && characterSprite != null)
        {
            spriteAnimator.SetTargetSprite(characterSprite);
            spriteTo3D = characterSprite.GetComponent<SpriteTo3D>();
        }
    }

    private void Update()
    {
        if (DialogueGraphRunner.AnyDialogueRunning || !canMove || !agent.enabled || !agent.isOnNavMesh || externalControl)
        {
            agent.ResetPath();
            DisableMovement();
        }
        else
        {
            EnableMovement();
        }

        // Get joystick input
        Vector2 joystickInput = Vector2.zero;
        if (joystick != null)
        {
            joystickInput = joystick.Direction;
        }

        // Move based on joystick input
        if (joystickInput.magnitude > 0.1f)
        {
            // Get camera forward direction (flattened to XZ plane)
            Vector3 cameraForward = Camera.main.transform.forward;
            cameraForward.y = 0f;
            cameraForward.Normalize();

            // Get camera right direction (flattened to XZ plane)
            Vector3 cameraRight = Camera.main.transform.right;
            cameraRight.y = 0f;
            cameraRight.Normalize();

            // Transform joystick input to world space based on camera orientation
            Vector3 moveDirection = (cameraForward * joystickInput.y + cameraRight * joystickInput.x).normalized;
            Vector3 targetPosition = transform.position + moveDirection * 1f;

            // Use NavMesh to move towards direction
            agent.SetDestination(targetPosition);
        }
        else
        {
            agent.ResetPath();
        }

        // Update sprite animation and materials based on movement state
        if (spriteAnimator != null)
        {
            spriteAnimator.IsAnimating = agent.enabled && agent.velocity.magnitude > 0.1f;
        }

        bool moving = agent.enabled && agent.velocity.magnitude > 0.1f;
        if (moving != isWalking)
        {
            isWalking = moving;
            if (spriteTo3D != null)
                spriteTo3D.SetWalkMaterials(moving);
        }
    }

    /// <summary>
    /// Force enable player movement (useful for debugging or recovery)
    /// </summary>
    public void EnableMovement()
    {
        canMove = true;
        externalControl = false;
        joystick.enabled = true;
        Debug.Log("Player movement force-enabled");
    }

    /// <summary>
    /// Force disable player movement
    /// </summary>
    public void DisableMovement()
    {
        canMove = false;
        externalControl = true;
        joystick.enabled = false;
        Debug.Log("Player movement force-disabled");
    }
}