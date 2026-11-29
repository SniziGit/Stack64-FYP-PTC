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
    [Header("Camera Indices")]
    [Tooltip("Index of minigame camera in CinemachineCameraManager")]
    [SerializeField] private int minigameCameraIndex = 1;
    [SerializeField] private GameObject playerSprite;

    [Header("Mini Game Specific References")]
    [SerializeField] private GameObject npcChild1;
    [SerializeField] private GameObject npcChild2;
    [SerializeField] private Image tapLeftIcon;
    [SerializeField] private Image tapRightIcon;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] GameObject endTrigger;
    [SerializeField] private Level1Director level1Director;
    [SerializeField] private float cameraFallDuration = 2f;

    [Header("Events")]
    [SerializeField] private UnityEvent onMinigameEnd;


    private bool shouldKeepPlayerActive = false;
    private Player playerScript;
    private SpriteAnimator playerSpriteAnimator;
    private UnityEngine.AI.NavMeshAgent playerAgent;
    private GameObject minigameCameraObj;
    public CinemachineCamera minigameCamera;
    private CinemachineFollow minigameCameraFollow;
    private Vector3 cameraOffset;
    private Vector3 originalCameraOffset;
    private Quaternion originalCameraRotation;
    private float currentRotationY = 0f;
    private Collider triggerCollider;
    private int lastDirection = 0; // 0 = none, 1 = left, -1 = right
    private bool cameraEffectTriggered = false;
    private bool skipCameraRestore = false;
    private Vector3 originalFollowOffset;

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
        cameraEffectTriggered = false;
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

            // Get minigame camera from CinemachineCameraManager
            if (CinemachineCameraManager.Instance != null)
            {
                var camera = CinemachineCameraManager.Instance.GetCamera(minigameCameraIndex);
                if (camera != null)
                {
                    minigameCameraObj = camera.gameObject;
                    minigameCamera = camera.GetComponent<CinemachineCamera>();
                    minigameCameraFollow = camera.GetComponent<CinemachineFollow>();
                    cameraOffset = minigameCameraObj.transform.position - player.transform.position;
                    originalCameraOffset = cameraOffset;
                    originalCameraRotation = minigameCameraObj.transform.rotation;
                    if (minigameCameraFollow != null)
                    {
                        originalFollowOffset = minigameCameraFollow.FollowOffset;
                    }
                }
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

        // Invoke UnityEvent
        onMinigameEnd?.Invoke();

        // Don't set GameObject inactive so external scripts can still call methods
    }

    /// <summary>
    /// Override to skip camera restoration when kids knock the player over
    /// </summary>
    public new void EndMinigame()
    {
        gameActive = false;

        if (!skipCameraRestore)
        {
            // Normal camera restoration
            if (CinemachineCameraManager.Instance != null)
            {
                CinemachineCameraManager.Instance.SwitchToCamera(0);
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
        // Skip camera position update during camera effect
        if (!cameraEffectTriggered && minigameCameraObj != null && player != null)
        {
            minigameCameraObj.transform.position = player.transform.position + cameraOffset;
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
                TriggerCameraEffect(getBackUp: false);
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
                TriggerCameraEffect(getBackUp: false);
                StartCoroutine(EndMinigameAfterCameraEffect());
                return;
            }
        }
    }

    private IEnumerator EndMinigameAfterCameraEffect()
    {
        // Wait for camera fall to complete
        yield return new WaitForSeconds(cameraFallDuration + 0.5f);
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
            TriggerCameraEffect(getBackUp: true);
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

        if (minigameCameraObj != null)
        {
            minigameCameraObj.transform.position = player.transform.position + cameraOffset;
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
        yield return new WaitForSeconds(1.5f);
        player.transform.position = new Vector3(12.73918f, -0.197f, -3.443f);
        player.transform.rotation = Quaternion.Euler(0, 0, 0);
        currentRotationY = 0f;
        lastDirection = 0;

        // Restore camera before ending
        if (minigameCameraObj != null)
        {
            minigameCameraObj.transform.rotation = originalCameraRotation;
        }
        if (minigameCameraFollow != null)
        {
            minigameCameraFollow.FollowOffset = originalFollowOffset;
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
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.ConcludeLevel();
        }
        else
        {
            Debug.LogWarning("UncleWalkingMiniGame: LevelManager reference not set");
        }

        EndMinigame();
    }

    public void TriggerCameraEffect(bool getBackUp = true)
    {
        if (!cameraEffectTriggered)
        {
            cameraEffectTriggered = true;
            StartCoroutine(CameraFallEffect(getBackUp));
        }
    }

    private IEnumerator CameraFallEffect(bool getBackUp)
    {
        yield return StartCoroutine(CameraFall());
        yield return new WaitForSeconds(cameraFallDuration);
        if (getBackUp)
        {
            yield return StartCoroutine(CameraGetUp());
        }
    }

    private IEnumerator CameraFall()
    {
        // Store original values
        originalCameraOffset = cameraOffset;
        Vector3 originalCameraPosition = minigameCameraObj != null ? minigameCameraObj.transform.position : Vector3.zero;
        if (minigameCameraObj != null)
        {
            originalCameraRotation = minigameCameraObj.transform.rotation;
        }

        // Store original Cinemachine Follow offset
        if (minigameCameraFollow != null)
        {
            originalFollowOffset = minigameCameraFollow.FollowOffset;
        }

        // Rotate camera X to 90 quickly and set Follow offset Y to -0.15
        float targetRotationX = 90f;
        float targetFollowOffsetY = -0.15f;
        float rotationDuration = 0.3f; // Fast rotation

        float elapsedTime = 0f;
        while (elapsedTime < rotationDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / rotationDuration;

            if (minigameCameraObj != null)
            {
                Quaternion currentRot = minigameCameraObj.transform.rotation;
                Quaternion targetRot = Quaternion.Euler(targetRotationX, currentRot.eulerAngles.y, currentRot.eulerAngles.z);
                minigameCameraObj.transform.rotation = Quaternion.Slerp(currentRot, targetRot, t);
            }

            // Lerp Cinemachine Follow offset Y to -0.15
            if (minigameCameraFollow != null)
            {
                Vector3 currentOffset = minigameCameraFollow.FollowOffset;
                Vector3 targetOffset = new Vector3(currentOffset.x, targetFollowOffsetY, currentOffset.z);
                minigameCameraFollow.FollowOffset = Vector3.Lerp(currentOffset, targetOffset, t);
            }

            yield return null;
        }

        // Ensure final values are set
        if (minigameCameraObj != null)
        {
            Quaternion currentRot = minigameCameraObj.transform.rotation;
            minigameCameraObj.transform.rotation = Quaternion.Euler(targetRotationX, currentRot.eulerAngles.y, currentRot.eulerAngles.z);
        }

        if (minigameCameraFollow != null)
        {
            Vector3 currentOffset = minigameCameraFollow.FollowOffset;
            minigameCameraFollow.FollowOffset = new Vector3(currentOffset.x, targetFollowOffsetY, currentOffset.z);
        }
    }

    private IEnumerator CameraGetUp()
    {
        float rotationDuration = 0.3f; // Fast rotation

        // Revert to original rotation and Follow offset quickly
        float elapsedTime = 0f;
        while (elapsedTime < rotationDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / rotationDuration;

            if (minigameCameraObj != null)
            {
                minigameCameraObj.transform.rotation = Quaternion.Slerp(minigameCameraObj.transform.rotation, originalCameraRotation, t);
            }

            // Lerp Follow offset back to original
            if (minigameCameraFollow != null)
            {
                minigameCameraFollow.FollowOffset = Vector3.Lerp(minigameCameraFollow.FollowOffset, this.originalFollowOffset, t);
            }

            yield return null;
        }

        // Ensure original values are restored
        if (minigameCameraObj != null)
        {
            minigameCameraObj.transform.rotation = originalCameraRotation;
        }

        if (minigameCameraFollow != null)
        {
            minigameCameraFollow.FollowOffset = this.originalFollowOffset;
        }
    }
}