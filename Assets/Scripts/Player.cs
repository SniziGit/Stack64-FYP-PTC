using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

/// <summary>
/// Player controller handling navigation and input.
/// Uses SpriteAnimator component for bounce animation (extracted from this class).
/// Uses NavMeshAgent for movement.
/// </summary>
[RequireComponent(typeof(SpriteAnimator))]
public class Player : MonoBehaviour
{
    private NavMeshAgent agent;
    private PlayerInputActions inputActions;
    private SpriteAnimator spriteAnimator;
    private SpriteTo3D spriteTo3D;
    private bool hasValidDestination;
    private bool isWalking;

    [Header("Movement Settings")]
    [SerializeField] private LayerMask pointMask;
    [SerializeField] private float arrivalThreshold = 0.1f;

    [Header("References")]
    [SerializeField] private GameObject characterSprite;

    /// <summary>
    /// Controls whether player can move
    /// Set by minigames or interactions
    /// </summary>
    public bool canMove = true;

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

        // Initialize input actions
        inputActions = new PlayerInputActions();
        inputActions.Player.Newaction.performed += OnClick;
        inputActions.Enable();
    }

    private void OnDestroy()
    {
        // Clean up input actions
        if (inputActions != null)
        {
            inputActions.Player.Newaction.performed -= OnClick;
            inputActions.Disable();
            inputActions.Dispose();
        }
    }

    private void Update()
    {

        // Check if agent has reached destination and stop if so
        if (hasValidDestination && agent.enabled && agent.isOnNavMesh)
        {
            if (!agent.pathPending && agent.remainingDistance <= arrivalThreshold)
            {
                agent.ResetPath();
                hasValidDestination = false;
            }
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
    /// Handles click input for movement
    /// Raycasts to ground and sets NavMesh destination
    /// </summary>
    private void OnClick(InputAction.CallbackContext context)
    {
        if (!canMove)
            return;

        if (!gameObject.activeInHierarchy || !agent.enabled || !agent.isOnNavMesh)
            return;

        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 100f, pointMask))
        {
            agent.destination = hit.point;
            hasValidDestination = true;
        }
    }

    /// <summary>
    /// Force enable player movement (useful for debugging or recovery)
    /// </summary>
    public void EnableMovement()
    {
        canMove = true;
        Debug.Log("Player movement force-enabled");
    }

    /// <summary>
    /// Force disable player movement
    /// </summary>
    public void DisableMovement()
    {
        canMove = false;
        Debug.Log("Player movement force-disabled");
    }
}