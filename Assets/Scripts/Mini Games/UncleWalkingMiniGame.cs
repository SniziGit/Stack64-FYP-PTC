using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TypewriterDialoguePackage.VisualEditor;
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
    [SerializeField] private Image tapLeftIcon;
    [SerializeField] private Image tapRightIcon;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] GameObject endTrigger;
    [SerializeField] GameObject failVFX;
    [SerializeField] GameObject winVFX;
    [SerializeField] private Level1Director level1Director;


    private bool shouldKeepPlayerActive = false;
    private Player playerScript;
    private SpriteAnimator playerSpriteAnimator;
    private SpriteTo3D playerSpriteTo3D;
    private bool wasWalking;
    private GameObject minigameCameraObj;
    private Vector3 cameraOffset;
    private float currentRotationY = 0f;
    private Collider triggerCollider;
    private int lastDirection = 0; // 0 = none, 1 = left, -1 = right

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
            playerSpriteTo3D = player.GetComponentInChildren<SpriteTo3D>();
            wasWalking = false;
            if (playerSpriteAnimator != null)
            {
                playerSpriteAnimator.DisableRotation = true;
                playerSpriteAnimator.IsAnimating = false;
                playerSpriteAnimator.ForceReset();
            }

            player.transform.position = new Vector3(-14.31f, -0.483f, -2.35f);
            currentRotationY = 0f;
            lastDirection = 0;
            player.transform.rotation = Quaternion.Euler(0, 0, 0);
            tapLeftIcon.gameObject.SetActive(true);
            tapRightIcon.gameObject.SetActive(true);

            // Get minigame camera from CinemachineCameraManager
            if (CinemachineCameraManager.Instance != null)
            {
                var camera = CinemachineCameraManager.Instance.GetCamera(minigameCameraIndex);
                if (camera != null)
                {
                    minigameCameraObj = camera.gameObject;
                    cameraOffset = minigameCameraObj.transform.position - player.transform.position;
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
            playerSpriteAnimator.IsAnimating = false;
        }

        tapLeftIcon.gameObject.SetActive(false);
        tapRightIcon.gameObject.SetActive(false);

        if (triggerCollider != null)
        {
            triggerCollider.enabled = true;
        }

        gameObject.SetActive(false);
    }

    protected override void OnMinigameUpdate()
    {
        if (minigameCameraObj != null && player != null)
        {
            minigameCameraObj.transform.position = player.transform.position + cameraOffset;
        }

        // Drive bounce animation and idle/walk sprite swaps while the
        // minigame controls the agent (Player.Update is bypassed)
        UnityEngine.AI.NavMeshAgent agent = player != null
            ? player.GetComponent<UnityEngine.AI.NavMeshAgent>()
            : null;
        bool moving = agent != null && agent.enabled && agent.velocity.magnitude > 0.1f;

        if (playerSpriteAnimator != null)
            playerSpriteAnimator.IsAnimating = moving;

        if (moving != wasWalking)
        {
            wasWalking = moving;
            if (playerSpriteTo3D != null)
                playerSpriteTo3D.SetWalkMaterials(moving);
        }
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
    }

    protected override void Update()
    {
        base.Update();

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
        }
        else
        {
            UnityEngine.AI.NavMeshAgent agent = player.GetComponent<UnityEngine.AI.NavMeshAgent>();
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
        UnityEngine.AI.NavMeshAgent agent = player.GetComponent<UnityEngine.AI.NavMeshAgent>();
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

        // Instantiate and play fail VFX
        if (failVFX != null)
        {
            GameObject vfxInstance = Instantiate(failVFX, player.transform.position, Quaternion.identity);
            vfxInstance.SetActive(true);

            // Play particle system if present
            ParticleSystem ps = vfxInstance.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                ps.Play();
            }

            StartCoroutine(PlayAndDestroyVFX(vfxInstance));
        }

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
            playerSpriteAnimator.IsAnimating = false;
            playerSpriteAnimator.ForceReset();
        }

        UnityEngine.AI.NavMeshAgent agent = player.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null)
        {
            agent.enabled = true;
            agent.ResetPath();
        }
    }

    private IEnumerator PlayAndDestroyVFX(GameObject vfxInstance)
    {
        // Wait for VFX to play (adjust duration as needed)
        yield return new WaitForSeconds(1f);
        vfxInstance.SetActive(false);
        Destroy(vfxInstance, 0.5f);
    }

    private IEnumerator EndTriggerSequence()
    {
        yield return new WaitForSeconds(1.5f);
        player.transform.position = new Vector3(12.73918f, -0.197f, -3.443f);
        player.transform.rotation = Quaternion.Euler(0, 0, 0);
        currentRotationY = 0f;
        lastDirection = 0;

        // Instantiate win VFX
        if (winVFX != null)
        {
            GameObject vfxInstance = Instantiate(winVFX, new Vector3(12.73918f, -0.197f, -3.443f), Quaternion.identity);
            vfxInstance.SetActive(true);

            StartCoroutine(PlayAndDestroyVFX(vfxInstance));
        }

        // Re-enable SpriteAnimator rotation when reaching end trigger
        if (playerSpriteAnimator != null)
        {
            playerSpriteAnimator.DisableRotation = false;
            playerSpriteAnimator.IsAnimating = false;
        }

        UnityEngine.AI.NavMeshAgent agent = player.GetComponent<UnityEngine.AI.NavMeshAgent>();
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
}