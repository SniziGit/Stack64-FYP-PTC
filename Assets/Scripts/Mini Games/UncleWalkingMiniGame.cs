using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;
using TypewriterDialoguePackage.VisualEditor;
using Unity.Cinemachine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class UncleWalkingMiniGame : MiniGameBase
{
    [Header("Camera Settings")]
    [SerializeField] private UncleMinigameCameraController cameraController;
    [SerializeField] private GameObject playerSprite;

    [Header("Mini Game Specific References")]
    [SerializeField] private GameObject npcChild1;
    [SerializeField] private GameObject npcChild2;
    [SerializeField] private Image tapLeftIcon;
    [SerializeField] private Image tapRightIcon;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] GameObject endTrigger;

    private bool shouldKeepPlayerActive = false;
    private Player playerScript;
    private SpriteAnimator playerSpriteAnimator;
    private UnityEngine.AI.NavMeshAgent playerAgent;
    private float currentRotationY = 0f;
    private Collider triggerCollider;
    private int lastDirection = 0; // 0 = none, 1 = left, -1 = right
    private bool skipCameraRestore = false;

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject == player && gameObject.CompareTag("UncleGameManager"))
        {
            shouldKeepPlayerActive = true;
            StartMinigame();
        }
    }

    protected override void OnMinigameStart()
    {
        skipCameraRestore = false;

        if (shouldKeepPlayerActive && player != null)
        {
            player.SetActive(true);
            playerScript = player.GetComponent<Player>();
            if (playerScript != null)
            {
                playerScript.canMove = false;
                playerScript.externalControl = true;
            }

            // Disable SpriteAnimator rotation to allow Y-axis rotation during minigame
            playerSpriteAnimator = player.GetComponent<SpriteAnimator>();
            playerAgent = player.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (playerSpriteAnimator != null)
            {
                playerSpriteAnimator.DisableRotation = true;
                playerSpriteAnimator.SetMoving(false);
                playerSpriteAnimator.ForceReset();
            }

            player.transform.position = new Vector3(-14.31f, -0.483f, -2.35f);
            currentRotationY = 0f;
            lastDirection = 0;
            player.transform.rotation = Quaternion.Euler(0, 0, 0);
            tapLeftIcon.gameObject.SetActive(true);
            tapRightIcon.gameObject.SetActive(true);

            // Hide timer UI since there's no timer
            if (timerText != null)
                timerText.gameObject.SetActive(false);

            // Initialize camera controller
            if (cameraController != null)
            {
                cameraController.Initialize(player);
            }

            if (triggerCollider != null)
            {
                triggerCollider.enabled = false;
            }

            gameObject.SetActive(true);
        }
    }

    protected override void OnMinigameEnd()
    {
        shouldKeepPlayerActive = false;
        if (playerScript != null)
        {
            playerScript.canMove = true;
            playerScript.externalControl = false;
        }

        // Re-enable SpriteAnimator rotation after minigame ends
        if (playerSpriteAnimator != null)
        {
            playerSpriteAnimator.DisableRotation = false;
            playerSpriteAnimator.SetMoving(false);
        }

        tapLeftIcon.gameObject.SetActive(false);
        tapRightIcon.gameObject.SetActive(false);

        if (triggerCollider != null)
        {
            triggerCollider.enabled = true;
        }

        gameObject.SetActive(false);
    }

    /// <summary>
    /// Override to skip camera restoration when kids knock the player over
    /// </summary>
    public new void EndMinigame()
    {
        gameActive = false;

        // Invoke win/lose events based on gameWon state
        if (gameWon)
        {
            onMinigameWin?.Invoke();
        }
        else
        {
            onMinigameLose?.Invoke();
        }

        onMinigameEnd?.Invoke();

        if (!skipCameraRestore)
        {
            // Normal camera restoration
            var cameraManager = CinemachineCameraManager.Find();
            if (cameraManager != null)
            {
                cameraManager.SwitchToCamera(0);
            }

            if (player != null)
            {
                player.SetActive(true);
                Player playerScript = player.GetComponent<Player>();
                if (playerScript != null)
                {
                    playerScript.canMove = true;
                    playerScript.externalControl = false;
                }
            }

            if (interactionIndicator != null) interactionIndicator.SetActive(true);
            if (miniGameCanvas != null) miniGameCanvas.SetActive(false);
        }
        else
        {
            // Skip camera restoration but restore everything else
            if (player != null)
            {
                player.SetActive(true);
                Player playerScript = player.GetComponent<Player>();
                if (playerScript != null)
                {
                    playerScript.canMove = true;
                    playerScript.externalControl = false;
                }
            }

            if (interactionIndicator != null) interactionIndicator.SetActive(true);
            if (miniGameCanvas != null) miniGameCanvas.SetActive(false);
        }

        OnMinigameEnd();
    }

    /// <summary>
    /// Public method to end minigame and invoke UnityEvent without restoring camera
    /// </summary>
    public void EndMinigameWithKnockout()
    {
        skipCameraRestore = true;
        EndMinigame();
    }

    protected override void OnMinigameUpdate()
    {
        // Update camera position via camera controller
        if (cameraController != null)
        {
            cameraController.UpdateCameraPosition(player);
        }

        // Drive bounce animation and idle/walk sprite swaps while the
        // minigame controls the agent (Player.Update is bypassed)
        if (playerSpriteAnimator != null)
            playerSpriteAnimator.SetMovingFromAgent(playerAgent);
    }

    protected override void Start()
    {
        triggerCollider = GetComponent<Collider>();

        if (tapLeftIcon != null)
        {
            Button button = tapLeftIcon.GetComponent<Button>();
            if (button == null) button = tapLeftIcon.gameObject.AddComponent<Button>();
            button.onClick.AddListener(OnTapLeftIconClicked);
        }
        if (tapRightIcon != null)
        {
            Button button = tapRightIcon.GetComponent<Button>();
            if (button == null) button = tapRightIcon.gameObject.AddComponent<Button>();
            button.onClick.AddListener(OnTapRightIconClicked);
        }

        shouldKeepPlayerActive = true;
        StartMinigame();
    }

    protected override void Update()
    {
        // Skip base.Update() to disable timer
        OnMinigameUpdate();

        // Check for kid collisions
        CheckKidCollisions();

        if (endTrigger != null && player != null)
        {
            Collider endTriggerCollider = endTrigger.GetComponent<Collider>();
            if (endTriggerCollider != null && endTriggerCollider.bounds.Contains(player.transform.position))
            {
                tapLeftIcon.gameObject.SetActive(false);
                tapRightIcon.gameObject.SetActive(false);
                player.GetComponent<MonoBehaviour>().StartCoroutine(EndTriggerSequence());
                endTrigger = null;
            }
        }
    }

    private void CheckKidCollisions()
    {
        if (!IsGameActive || player == null)
            return;

        float collisionDistance = 3f;

        // Check child 1
        if (npcChild1 != null)
        {
            float distance1 = Vector3.Distance(player.transform.position, npcChild1.transform.position);
            if (distance1 < collisionDistance)
            {
                Debug.Log($"Kid 1 collision detected! Distance: {distance1}");
                if (cameraController != null)
                {
                    cameraController.TriggerCameraEffect(getBackUp: false);
                }
                StartCoroutine(EndMinigameAfterCameraEffect());
                return;
            }
        }

        // Check child 2
        if (npcChild2 != null)
        {
            float distance2 = Vector3.Distance(player.transform.position, npcChild2.transform.position);
            if (distance2 < collisionDistance)
            {
                Debug.Log($"Kid 2 collision detected! Distance: {distance2}");
                if (cameraController != null)
                {
                    cameraController.TriggerCameraEffect(getBackUp: false);
                }
                StartCoroutine(EndMinigameAfterCameraEffect());
                return;
            }
        }
    }

    private IEnumerator EndMinigameAfterCameraEffect()
    {
        // Wait for camera fall to complete
        float waitTime = cameraController != null ? 2.5f : 2.5f;
        yield return new WaitForSeconds(waitTime);
        gameWon = false;
        EndMinigameWithKnockout();
    }

    private void OnTapLeftIconClicked()
    {
        if (player != null)
        {
            if (lastDirection == 1)
            {
                TriggerFailState();
            }
            else
            {
                MovePlayer(moveSpeed, 40f);
                lastDirection = 1;
                if (cameraController != null)
                {
                    cameraController.RotateCameraLeft();
                }
            }
        }
    }

    private void OnTapRightIconClicked()
    {
        if (player != null)
        {
            if (lastDirection == -1)
            {
                TriggerFailState();
            }
            else
            {
                MovePlayer(moveSpeed, -40f);
                lastDirection = -1;
                if (cameraController != null)
                {
                    cameraController.RotateCameraRight();
                }
            }
        }
    }

    private void MovePlayer(float distance, float rotationY)
    {
        currentRotationY = rotationY;
        playerSprite.transform.rotation = Quaternion.Euler(0, currentRotationY, 0);

        if (currentRotationY > 50f || currentRotationY < -50f)
        {
            TriggerFailState();
            if (cameraController != null)
            {
                cameraController.TriggerCameraEffect(getBackUp: true);
            }
        }
        else
        {
            var agent = playerAgent;
            if (agent != null && agent.enabled)
            {
                Vector3 currentPos = player.transform.position;
                Vector3 targetPos = currentPos + Vector3.right * distance;
                agent.SetDestination(targetPos);
            }
            else
            {
                player.transform.position += Vector3.right * distance;
            }
        }

        if (cameraController != null && cameraController.MinigameCameraObj != null)
        {
            cameraController.MinigameCameraObj.transform.position = player.transform.position + cameraController.CameraOffset;
        }
    }

    private void TriggerFailState()
    {
        var agent = playerAgent;
        if (agent != null)
        {
            agent.enabled = false;
        }

        // Disable SpriteAnimator during fail state to prevent rotation interference
        if (playerSpriteAnimator != null)
        {
            playerSpriteAnimator.enabled = false;
        }

        // Rotate playerSprite and move Y positions to simulate falling
        playerSprite.transform.rotation = Quaternion.Euler(90, currentRotationY, 0);
        player.transform.position = new Vector3(player.transform.position.x, -0.128f, player.transform.position.z);
        playerSprite.transform.position = new Vector3(playerSprite.transform.position.x, -0.456f, playerSprite.transform.position.z);

        player.GetComponent<MonoBehaviour>().StartCoroutine(FallAndReset());
    }

    private IEnumerator FallAndReset()
    {
        yield return new WaitForSeconds(1f);
        player.transform.position = new Vector3(-14.31f, -0.483f, -2.35f);
        currentRotationY = 0f;
        lastDirection = 0;
        player.transform.rotation = Quaternion.Euler(0, 0, 0);
        playerSprite.transform.rotation = Quaternion.Euler(0, 0, 0);

        // Reset camera rotation
        if (cameraController != null)
        {
            cameraController.ResetCameraRotation();
        }

        // Re-enable SpriteAnimator after reset
        if (playerSpriteAnimator != null)
        {
            playerSpriteAnimator.enabled = true;
            playerSpriteAnimator.DisableRotation = true;
            playerSpriteAnimator.SetMoving(false);
            playerSpriteAnimator.ForceReset();
        }

        var agent = playerAgent;
        if (agent != null)
        {
            agent.enabled = true;
            agent.ResetPath();
        }
    }

    private IEnumerator EndTriggerSequence()
    {
        gameWon = true;
        yield return new WaitForSeconds(1.5f);
        player.transform.position = new Vector3(12.73918f, -0.197f, -3.443f);
        player.transform.rotation = Quaternion.Euler(0, 0, 0);
        currentRotationY = 0f;
        lastDirection = 0;

        // Restore camera before ending
        if (cameraController != null)
        {
            cameraController.RestoreCamera();
        }

        // Re-enable SpriteAnimator rotation when reaching end trigger
        if (playerSpriteAnimator != null)
        {
            playerSpriteAnimator.DisableRotation = false;
            playerSpriteAnimator.SetMoving(false);
        }

        var agent = playerAgent;
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (agent != null) agent.enabled = false;
        if (rb != null) rb.isKinematic = true;

        yield return new WaitForSeconds(4f);

        if (agent != null) agent.enabled = true;
        if (rb != null) rb.isKinematic = false;

        // Call LevelManager to conclude the level (same as when timer runs out)
        var levelManager = LevelManager.Find();
        if (levelManager != null)
        {
            levelManager.ConcludeLevel();
        }
        else
        {
            Debug.LogWarning("UncleWalkingMiniGame: LevelManager reference not set");
        }

        EndMinigame();
    }
}