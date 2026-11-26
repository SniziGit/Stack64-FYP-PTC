using UnityEngine;
using UnityEngine.AI;
using NPC_Systems;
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

    [Header("Movement Settings")]
    [SerializeField] private Joystick joystick;
    [SerializeField] private float arrivalThreshold = 0.1f;

    [Header("References")]
    [SerializeField] private GameObject characterSprite;
    [SerializeField] private GameObject npcChild1;
    [SerializeField] private GameObject npcChild2;
    [SerializeField] private UncleWalkingMiniGame uncleWalkingMiniGame;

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

        // Configure SpriteAnimator target (handles sprite/Animator animation)
        if (spriteAnimator != null && characterSprite != null)
        {
            spriteAnimator.SetTargetSprite(characterSprite);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Only trigger during UncleWalkingMiniGame
        if (uncleWalkingMiniGame == null || !uncleWalkingMiniGame.IsGameActive)
            return;

        // Check for npcChild triggers
        bool isNpcChild1 = npcChild1 != null && (other.gameObject == npcChild1 || other.transform.IsChildOf(npcChild1.transform));
        bool isNpcChild2 = npcChild2 != null && (other.gameObject == npcChild2 || other.transform.IsChildOf(npcChild2.transform));

        if (isNpcChild1 || isNpcChild2)
        {
            uncleWalkingMiniGame.TriggerCameraEffect();
        }
    }

    /// <summary>
    /// Broadcasts a noise that NPC sensors can hear.
    /// </summary>
    public void MakeNoise(NoiseInfo noiseInfo)
    {
        NoiseSystem.Instance?.MakeNoise(noiseInfo);
    }

    private void Update()
    {
        // V key whistle — emits a common noise NPCs can investigate
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.vKey.wasPressedThisFrame)
        {
            MakeNoise(new NoiseInfo
            {
                Position = transform.position,
                Radius = 10f,
                Type = NoiseType.Common
            });
        }

        // Movement is blocked by dialogue, permissions (canMove), minigame
        // control (externalControl), or an unavailable agent.
        // NOTE: do NOT call DisableMovement()/EnableMovement() here — those
        // force-set the flags and would latch the blocked state permanently.
        bool inputBlocked = DialogueGraphRunner.AnyDialogueRunning
            || !canMove
            || !agent.enabled
            || !agent.isOnNavMesh
            || externalControl;

        if (externalControl)
        {
            // An external system (minigame, cutscene director) owns the
            // NavMeshAgent — do NOT ResetPath or it will fight their
            // SetDestination calls every frame.
            SetJoystickVisible(false);
        }
        else if (inputBlocked)
        {
            agent.ResetPath();
            SetJoystickVisible(false);
        }
        else
        {
            SetJoystickVisible(true);
        }

        // Get joystick input and move — skipped entirely while blocked or
        // under external control, otherwise the else-branch ResetPath below
        // would wipe paths set by minigames/cutscenes every frame.
        if (!inputBlocked)
        {
            Vector2 joystickInput = joystick.Direction;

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
        }

        // Update sprite animation and walk/idle state based on movement
        if (spriteAnimator != null)
        {
            spriteAnimator.SetMovingFromAgent(agent);
        }
    }

    /// <summary>
    /// Shows or hides the joystick without touching movement flags
    /// </summary>
    private void SetJoystickVisible(bool visible)
    {
        if (joystick != null && joystick.gameObject.activeSelf != visible)
        {
            joystick.gameObject.SetActive(visible);
        }
    }

    /// <summary>
    /// Force enable player movement (useful for debugging or recovery)
    /// </summary>
    public void EnableMovement()
    {
        canMove = true;
        externalControl = false;
        joystick.gameObject.SetActive(true);
        Debug.Log("Player movement force-enabled");
    }

    /// <summary>
    /// Force disable player movement
    /// </summary>
    public void DisableMovement()
    {
        canMove = false;
        externalControl = true;
        if (agent != null)
            agent.ResetPath();
        joystick.gameObject.SetActive(false);
        Debug.Log("Player movement force-disabled");
    }
}