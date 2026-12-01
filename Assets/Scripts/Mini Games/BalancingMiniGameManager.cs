using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using TypewriterDialoguePackage.VisualEditor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine.Events;

public class BalancingMiniGameManager : MiniGameBase, IPointerDownHandler, IPointerUpHandler
{
    [Header("Mini Game Specific References")]
    [SerializeField] private GameObject playerSprite;

    [Header("Mini Game Specific References")]
    [SerializeField] private Image holdLeftIcon;
    [SerializeField] private Image holdRightIcon;
    [SerializeField] GameObject failVFX;
    [SerializeField] GameObject winVFX;
    //[SerializeField] private Level1Director level1Director;

    [Header("Balance Settings")]
    [Tooltip("Grandpa's balance - rotation speed when tilting")]
    [SerializeField] private float grandpasBalance = 10f;

    [Tooltip("Regain Balance - speed when counter-rotating")]
    [SerializeField] private float regainBalance = 15f;

    [Tooltip("Max rotation angle before falling")]
    [SerializeField] private float maxRotation = 55f;

    [Tooltip("Time between direction changes")]
    [SerializeField] private float directionChangeInterval = 5f;

    [Header("Fall Settings")]
    [Tooltip("Position where sprite falls to")]
    [SerializeField] private Vector3 fallPosition = new Vector3(-0.1139999f, -0.29f, -0.74f);

    [Tooltip("Duration in seconds to stay fallen before getting back up")]
    [SerializeField] private float fallDuration = 2f;

    [Header("Events")]
    [Tooltip("Invoked when the minigame ends. Configure in Inspector to call LevelDirector.ExecuteNextScene or other methods.")]
    [SerializeField] private UnityEvent onMinigameEnd;


    private bool shouldKeepPlayerActive = false;
    private Player playerScript;
    private SpriteAnimator playerSpriteAnimator;
    private SpriteRenderer playerSpriteRenderer;
    private UnityEngine.AI.NavMeshAgent playerAgent;
    private GameObject minigameCameraObj;
    private Vector3 cameraOffset;
    private float currentRotationY = 0f;
    private Collider triggerCollider;
    private int lastDirection = 0; // 0 = none, 1 = left, -1 = right

    private CinemachineBrain cinemachineBrain;
    private CinemachineBlendDefinition originalBlendDefinition;

    private float currentRotationZ = 0f;
    private int balanceDirection = 0; // 1 = rotate right (positive), -1 = rotate left (negative)
    private bool isHoldingLeft = false;
    private bool isHoldingRight = false;
    private float directionChangeTimer = 0f;
    private bool isFalling = false;
    private int fallDirection = 0; // Store direction when falling


    protected override void Start()
    {
        base.Start();
        shouldKeepPlayerActive = true;

        // Get CinemachineBrain reference and save original blend settings
        cinemachineBrain = FindAnyObjectByType<CinemachineBrain>();
        if (cinemachineBrain != null)
        {
            originalBlendDefinition = cinemachineBrain.DefaultBlend;
        }

        // Add pointer handlers to icons
        if (holdLeftIcon != null)
        {
            // Remove any existing handlers
            var existingHandler = holdLeftIcon.gameObject.GetComponent<PointerHandler>();
            if (existingHandler != null) Destroy(existingHandler);

            // Add new handler
            holdLeftIcon.gameObject.AddComponent<PointerHandler>().Initialize(this, true);
        }

        if (holdRightIcon != null)
        {
            // Remove any existing handlers
            var existingHandler = holdRightIcon.gameObject.GetComponent<PointerHandler>();
            if (existingHandler != null) Destroy(existingHandler);

            // Add new handler
            holdRightIcon.gameObject.AddComponent<PointerHandler>().Initialize(this, false);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // This will be called by the PointerHandler component
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        // This will be called by the PointerHandler component
    }

    // Called by PointerHandler for left button
    public void SetHoldingLeft(bool holding)
    {
        isHoldingLeft = holding;
    }

    // Called by PointerHandler for right button
    public void SetHoldingRight(bool holding)
    {
        isHoldingRight = holding;
    }

    protected override void Update()
    {
        base.Update();
    }

    protected override void OnMinigameStart()
    {
        // Set camera blend to Cut (instant snap)
        if (cinemachineBrain != null)
        {
            cinemachineBrain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.HardIn, 0f);
        }

        if (shouldKeepPlayerActive && player != null)
        {
            player.SetActive(true);
            playerScript = player.GetComponent<Player>();
            if (playerScript != null)
            {
                playerScript.canMove = false;
                playerScript.externalControl = true;
            }
        }

        if (holdLeftIcon != null)
            holdLeftIcon.gameObject.SetActive(true);
        if (holdRightIcon != null)
            holdRightIcon.gameObject.SetActive(true);

        // Ensure VFX is hidden on minigame start
        if (failVFX != null)
            failVFX.SetActive(false);
        if (winVFX != null)
            winVFX.SetActive(false);

        // Randomly choose initial balance direction
        balanceDirection = Random.value > 0.5f ? 1 : -1;
        currentRotationZ = 0f;
        directionChangeTimer = 0f;

        // Disable SpriteAnimator to prevent rotation interference
        if (playerSprite != null)
        {
            playerSpriteAnimator = playerSprite.GetComponent<SpriteAnimator>();
            playerSpriteRenderer = playerSprite.GetComponent<SpriteRenderer>();
            if (playerSpriteAnimator != null)
            {
                playerSpriteAnimator.enabled = false;
            }
        }

        OnTimeUp += HandleTimeUp;
    }

    protected override void OnMinigameEnd()
    {
        // Restore original camera blend settings
        if (cinemachineBrain != null)
        {
            cinemachineBrain.DefaultBlend = originalBlendDefinition;
        }

        holdLeftIcon.gameObject.SetActive(false);
        holdRightIcon.gameObject.SetActive(false);

        if (playerScript != null)
        {
            playerScript.canMove = true;
            playerScript.externalControl = false;
        }

        // Reset rotation
        if (playerSprite != null)
        {
            playerSprite.transform.rotation = Quaternion.Euler(0, 0, 0);
        }

        // Re-enable SpriteAnimator when minigame ends
        if (playerSpriteAnimator != null)
        {
            playerSpriteAnimator.enabled = true;
        }

        // Play win VFX if game was won (timer ran out without failing)
        if (gameWon && winVFX != null)
        {
            winVFX.SetActive(true);
        }

        // Invoke the end event
        onMinigameEnd?.Invoke();
    }

    protected override void OnMinigameUpdate()
    {
        if (playerSprite == null || isFalling) return;

        // Change direction at fixed interval (alternating between left and right)
        directionChangeTimer += Time.deltaTime;
        if (directionChangeTimer >= directionChangeInterval)
        {
            directionChangeTimer = 0f;
            balanceDirection *= -1; // Alternate between 1 and -1
        }

        float rotationSpeed = grandpasBalance;
        int rotationDirection = balanceDirection;

        // Right icon turns sprite right (positive Z), Left icon turns sprite left (negative Z)
        // If player is holding, override natural balance direction
        if (isHoldingLeft)
        {
            rotationSpeed = regainBalance;
            rotationDirection = -1;
        }
        else if (isHoldingRight)
        {
            rotationSpeed = regainBalance;
            rotationDirection = 1;
        }

        // Apply rotation
        currentRotationZ += rotationDirection * rotationSpeed * Time.deltaTime;
        currentRotationZ = Mathf.Clamp(currentRotationZ, -maxRotation, maxRotation);

        playerSprite.transform.rotation = Quaternion.Euler(0, 0, currentRotationZ);

        if (playerSpriteRenderer != null)
        {
            playerSpriteRenderer.flipX = currentRotationZ > 0f;
        }

        // Check for fail condition
        if (Mathf.Abs(currentRotationZ) >= maxRotation && !isFalling)
        {
            TriggerFailState();
        }
    }

    private void TriggerFailState()
    {
        StartCoroutine(FallAndReset());
    }

    private IEnumerator FallAndReset()
    {
        isFalling = true;

        // Store the direction when falling
        fallDirection = currentRotationZ > 0 ? 1 : -1;

        // Disable SpriteAnimator during fail state to prevent rotation interference
        if (playerSpriteAnimator != null)
        {
            playerSpriteAnimator.enabled = false;
        }

        yield return null; // Wait one frame to ensure SpriteAnimator is fully disabled

        // Rotate playerSprite and set specific fall position
        if (playerSprite != null)
        {
            playerSprite.transform.localPosition = fallPosition;
            playerSprite.transform.localRotation = Quaternion.Euler(90, 0, 0);
        }

        // Show fail VFX
        if (failVFX != null)
        {
            failVFX.SetActive(true);
        }

        // Keep applying the fall rotation and position each frame to prevent overrides
        float fallTimer = 0f;
        while (fallTimer < fallDuration)
        {
            if (playerSprite != null)
            {
                playerSprite.transform.localPosition = fallPosition;
                playerSprite.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            fallTimer += Time.deltaTime;
            yield return null;
        }

        // Reset rotation and timer
        currentRotationZ = 0f;
        directionChangeTimer = 0f;
        if (playerSprite != null)
        {
            playerSprite.transform.localRotation = Quaternion.Euler(0, 0, 0);
        }

        // Set balance direction to opposite of fall direction
        balanceDirection = -fallDirection;
        fallDirection = 0;

        // Hide fail VFX
        if (failVFX != null)
        {
            failVFX.SetActive(false);
        }

        // Re-enable SpriteAnimator after reset
        if (playerSpriteAnimator != null)
        {
            playerSpriteAnimator.enabled = true;
        }

        isFalling = false;
    }

    private void HandleTimeUp()
    {
        gameWon = true;
    }

    private void OnDestroy()
    {
        OnTimeUp -= HandleTimeUp;
    }
}

// Helper class to handle pointer events for individual buttons
class PointerHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private BalancingMiniGameManager manager;
    private bool isLeftButton;

    public void Initialize(BalancingMiniGameManager manager, bool isLeftButton)
    {
        this.manager = manager;
        this.isLeftButton = isLeftButton;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isLeftButton)
            manager?.SetHoldingLeft(true);
        else
            manager?.SetHoldingRight(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (isLeftButton)
            manager?.SetHoldingLeft(false);
        else
            manager?.SetHoldingRight(false);
    }
}

