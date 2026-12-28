using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using TypewriterDialoguePackage.VisualEditor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public class BlindManNavigationMiniGame : MiniGameBase
{
    [Header("Mini Game Specific UI References")]
    [SerializeField] private TMP_Text instructionsText;
    [SerializeField] private Image pointStickLeft;
    [SerializeField] private Image pointStickRight;
    [SerializeField] private TMP_Text wrongTurnText;
    [SerializeField] private Button turnLeftButton;
    [SerializeField] private Button turnRightButton;
    [SerializeField] private Button excuseMeButton;
    [SerializeField] private TMP_Text someoneInTheWayText;
    [SerializeField] private TMP_Text npcReplyText;
    [SerializeField] private TMP_Text npcBumpIntoText;

    [Header("Mini Game Specific GameObject References/Settings")]
    [SerializeField] private GameObject targetCamera;
    [SerializeField] private float targetCameraMoveSpeed = 5f;
    [SerializeField] private GameObject blindUncStick;
    [SerializeField] private BoxCollider blindUncleStickBoxCollider;
    [SerializeField] private GameObject[] junctionWaypoints;
    [Tooltip("When Checked True, Correct way is Turn Left. When Checked False, Correct way is Turn Right")]
    [SerializeField] private bool[] correctTurnsLeft;
    [SerializeField] private GameObject[] npcs;
    [SerializeField] private string[] npcReplyTexts;
    [SerializeField] private string[] npcBumpIntoTexts;
    [SerializeField] private GameObject endPoint;
    [SerializeField] private float npcReplyDuration = 3f;
    [SerializeField] private float npcMoveDistance = 2f;
    [SerializeField] private float npcMoveSpeed = 2f;
    [SerializeField] private float npcPointTimeout = 3f;
    [SerializeField] private float npcTimePenalty = 5f;
    [SerializeField] private float waypointDetectionRadius = 2f;
    [SerializeField] private float cameraTurnSpeed = 90f;
    private Transform originalFollowTarget;
    private CinemachineCamera cinemachineCamera;
    [SerializeField] private float targetRotationZ = 0f;
    [SerializeField] private float rotationSpeed = 90f;
    private int currentWaypointIndex = 0;
    private int currentNpcIndex = 0;
    private bool isAtNpc = false;
    private GameObject currentNpc;
    private float npcPointTimer;
    private float npcPointDirection;
    private bool npcPointed;
    private Coroutine wrongTurnFadeCoroutine;
    private bool isAtWaypoint = false;
    private bool isTurningCamera = false;
    private float targetCameraTurnY = 0f;
    private float targetCameraStartingY = 0f;
    private float cinemachineCameraStartingY = 0f;

    [Header("Mini Game Specific VFX")]
    [SerializeField] private Volume volumeProfile; 
    private Vignette vignetteEffect;
    [SerializeField] private GameObject winVFX;
    [SerializeField] private GameObject loseVFX;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        base.Start();
        StartCoroutine(StartMinigameSequence());
    }

    // Update is called once per frame
    void Update()
    {
        base.Update();
    }

    private IEnumerator StartMinigameSequence()
    {
        yield return new WaitForSeconds(4f);

        if (instructionsText != null)
            instructionsText.gameObject.SetActive(false);

        StartMinigame();
    }

    protected override void OnMinigameStart()
    {
        currentWaypointIndex = 0;
        currentNpcIndex = 0;
        isAtWaypoint = false;
        isAtNpc = false;
        currentNpc = null;
        npcPointed = false;
        isTurningCamera = false;
        timerPaused = false;

        OnTimeUp += HandleTimeUp;

        if (pointStickLeft != null)
            pointStickLeft.gameObject.SetActive(true);
        if (pointStickRight != null)
            pointStickRight.gameObject.SetActive(true);

        if (pointStickLeft != null)
        {
            Button leftButton = pointStickLeft.GetComponent<Button>();
            if (leftButton == null) leftButton = pointStickLeft.gameObject.AddComponent<Button>();
            leftButton.onClick.AddListener(OnTapLeft);
        }
        if (pointStickRight != null)
        {
            Button rightButton = pointStickRight.GetComponent<Button>();
            if (rightButton == null) rightButton = pointStickRight.gameObject.AddComponent<Button>();
            rightButton.onClick.AddListener(OnTapRight);
        }

        if (turnLeftButton != null)
        {
            turnLeftButton.onClick.AddListener(OnTurnLeft);
        }
        if (turnRightButton != null)
        {
            turnRightButton.onClick.AddListener(OnTurnRight);
        }
        if (wrongTurnText != null)
        {
            wrongTurnText.gameObject.SetActive(false);
        }
        if (excuseMeButton != null)
        {
            excuseMeButton.gameObject.SetActive(false);
            excuseMeButton.onClick.AddListener(OnExcuseMe);
        }
        if (npcReplyText != null)
        {
            npcReplyText.gameObject.SetActive(false);
        }
        if (npcBumpIntoText != null)
        {
            npcBumpIntoText.gameObject.SetActive(false);
        }
        if (someoneInTheWayText != null)
        {
            someoneInTheWayText.gameObject.SetActive(false);
        }
        if (turnLeftButton != null) turnLeftButton.gameObject.SetActive(false);
        if (turnRightButton != null) turnRightButton.gameObject.SetActive(false);

        // Get the CinemachineCamera and set its Follow target to blindUncPOV
        var cameraManager = CinemachineCameraManager.Find();
        if (cameraManager != null)
        {
            cinemachineCamera = cameraManager.GetCamera(miniGameCameraIndex);
        }

        if (cinemachineCamera != null && targetCamera != null)
        {
            originalFollowTarget = cinemachineCamera.Follow;
            cinemachineCamera.Follow = targetCamera.transform;
        }

        if (volumeProfile != null)
        {
            volumeProfile.profile.TryGet(out vignetteEffect);
        }
    }

    protected override void OnMinigameUpdate()
    {
        if (isTurningCamera)
        {
            TurnCamera();
        }
        else if (!isAtWaypoint && !isAtNpc && targetCamera != null)
        {
            targetCamera.transform.Translate(targetCamera.transform.forward * targetCameraMoveSpeed * Time.deltaTime, Space.World);
            WaypointJunction();
            NPCCollision();
            CheckEndPoint();
        }

        if (isAtNpc)
            UpdateNpcPointing();

        if (endPoint != null && blindUncStick != null &&
            Vector3.Distance(blindUncStick.transform.position, endPoint.transform.position) <= waypointDetectionRadius)
        {
            Debug.Log("End point reached during NPC/waypoint state - ending minigame");
            EndMinigame();
        }

        if (blindUncStick != null)
        {
            Vector3 currentRotation = blindUncStick.transform.rotation.eulerAngles;
            float currentZ = currentRotation.z;
            if (currentZ > 180f) currentZ -= 360f;
            float newZ = Mathf.Lerp(currentZ, targetRotationZ, rotationSpeed * Time.deltaTime);
            blindUncStick.transform.rotation = Quaternion.Euler(currentRotation.x, currentRotation.y, newZ);

            if (vignetteEffect != null)
            {
                float normalizedRotation = (newZ + 39f) / 78f;
                float centerX = 0.7f - normalizedRotation * 0.4f;
                vignetteEffect.center.value = new Vector2(centerX, 0.29f);
            }
        }
    }

    protected override void OnMinigameEnd()
    {
        if (instructionsText != null)
            instructionsText.gameObject.SetActive(false);

        if (vignetteEffect != null)
            vignetteEffect.active = false;

        if (blindUncStick != null)
        {
            Vector3 stickEuler = blindUncStick.transform.eulerAngles;
            blindUncStick.transform.eulerAngles = new Vector3(stickEuler.x, stickEuler.y, 0f); //Keep current X/Y rotation, only reset Z swing when minigame ends
            targetRotationZ = 0f;
        }

        if (turnLeftButton != null) turnLeftButton.gameObject.SetActive(false);
        if (turnRightButton != null) turnRightButton.gameObject.SetActive(false);
        if (wrongTurnText != null) wrongTurnText.gameObject.SetActive(false);
        if (excuseMeButton != null) excuseMeButton.gameObject.SetActive(false);
        if (npcReplyText != null) npcReplyText.gameObject.SetActive(false);
        if (npcBumpIntoText != null) npcBumpIntoText.gameObject.SetActive(false);
        if (someoneInTheWayText != null) someoneInTheWayText.gameObject.SetActive(false);

        currentWaypointIndex = 0;
        currentNpcIndex = 0;
        isAtWaypoint = false;
        isAtNpc = false;
        currentNpc = null;
        npcPointed = false;
        isTurningCamera = false;
        timerPaused = false;

        if (cinemachineCamera != null)
            cinemachineCamera.Follow = originalFollowTarget;

        OnTimeUp -= HandleTimeUp;
    }

    private void HandleTimeUp()
    {
        gameWon = false;
    }

    private void OnTapLeft()
    {
        targetRotationZ = 39f;
    }

    private void OnTapRight()
    {
        targetRotationZ = -39f;
    }

    private void WaypointJunction()
    {
        if (junctionWaypoints == null || junctionWaypoints.Length == 0 || currentWaypointIndex >= junctionWaypoints.Length)
            return;

        if (blindUncStick != null && junctionWaypoints[currentWaypointIndex] != null)
        {
            float distance = Vector3.Distance(blindUncStick.transform.position, junctionWaypoints[currentWaypointIndex].transform.position);
            if (distance <= waypointDetectionRadius)
            {
                isAtWaypoint = true;
                timerPaused = true;
                Vector3 stickEuler = blindUncStick.transform.eulerAngles;
                blindUncStick.transform.eulerAngles = new Vector3(stickEuler.x, stickEuler.y, 0f); //Keep current X/Y rotation, only reset Z swing when hitting a junction
                targetRotationZ = 0f;
                if (turnLeftButton != null) turnLeftButton.gameObject.SetActive(true);
                if (turnRightButton != null) turnRightButton.gameObject.SetActive(true);
                if (pointStickLeft != null) pointStickLeft.gameObject.SetActive(false);
                if (pointStickRight != null) pointStickRight.gameObject.SetActive(false);
            }
        }
    }

    private void NPCCollision()
    {
        if (npcs == null || npcs.Length == 0 || currentNpcIndex >= npcs.Length)
            return;

        if (blindUncStick != null && npcs[currentNpcIndex] != null)
        {
            float distance = Vector3.Distance(blindUncStick.transform.position, npcs[currentNpcIndex].transform.position);
            if (distance <= waypointDetectionRadius)
            {
                isAtNpc = true;
                timerPaused = true;
                currentNpc = npcs[currentNpcIndex];
                npcPointTimer = npcPointTimeout;
                npcPointed = false;
                Vector3 toNpc = currentNpc.transform.position - targetCamera.transform.position;
                float npcSide = Vector3.Dot(toNpc, targetCamera.transform.right);
                npcPointDirection = npcSide >= 0f ? -1f : 1f; //NPC on right requires pointing right (negative targetRotationZ), left requires positive
                Vector3 stickEuler = blindUncStick.transform.eulerAngles;
                blindUncStick.transform.eulerAngles = new Vector3(stickEuler.x, stickEuler.y, 0f); //Keep current X/Y rotation, only reset Z swing when hitting an NPC
                targetRotationZ = 0f;
                if (someoneInTheWayText != null) someoneInTheWayText.gameObject.SetActive(true);
            }
        }
    }

    private void CheckEndPoint()
    {
        if (endPoint != null && blindUncStick != null &&
            Vector3.Distance(blindUncStick.transform.position, endPoint.transform.position) <= waypointDetectionRadius)
        {
            Debug.Log("Reached end point - ending minigame");
            gameWon = true;
            EndMinigame();
        }
    }

    private void UpdateNpcPointing()
    {
        if (npcPointed) return;

        bool pointingCorrect = targetRotationZ * npcPointDirection > 0f;
        if (excuseMeButton != null) excuseMeButton.gameObject.SetActive(pointingCorrect);

        npcPointTimer -= Time.deltaTime;
        if (npcPointTimer <= 0f)
        {
            npcPointed = true;
            OnNpcBumpPenalty();
        }
    }

    private void OnNpcBumpPenalty()
    {
        if (npcBumpIntoText != null && npcBumpIntoTexts != null && npcBumpIntoTexts.Length > 0)
        {
            npcBumpIntoText.text = npcBumpIntoTexts[Random.Range(0, npcBumpIntoTexts.Length)];
            npcBumpIntoText.gameObject.SetActive(true);
            if (someoneInTheWayText != null) someoneInTheWayText.gameObject.SetActive(false);
        }
        if (excuseMeButton != null) excuseMeButton.gameObject.SetActive(false);
        SetRemainingTime(GetRemainingTime() - npcTimePenalty);
        SpawnTimePenaltyText();
        if (pointStickLeft != null) pointStickLeft.gameObject.SetActive(false);
        if (pointStickRight != null) pointStickRight.gameObject.SetActive(false);
        StartCoroutine(NPCMoveAsideSequence());
    }

    private IEnumerator NPCMoveAsideSequence()
    {
        yield return new WaitForSeconds(npcReplyDuration);
        if (npcBumpIntoText != null) npcBumpIntoText.gameObject.SetActive(false);

        if (currentNpc != null && targetCamera != null)
        {
            float direction = Random.value < 0.5f ? -1f : 1f;
            Vector3 startPos = currentNpc.transform.position;
            Vector3 endPos = startPos + targetCamera.transform.right * npcMoveDistance * direction;
            float elapsed = 0f;
            float duration = npcMoveDistance / npcMoveSpeed;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                currentNpc.transform.position = Vector3.Lerp(startPos, endPos, elapsed / duration);
                yield return null;
            }
            currentNpc.transform.position = endPos;
            currentNpc.gameObject.SetActive(false);
        }

        isAtNpc = false;
        currentNpcIndex++;
        currentNpc = null;
        timerPaused = false;
        if (someoneInTheWayText != null) someoneInTheWayText.gameObject.SetActive(false);
        if (pointStickLeft != null) pointStickLeft.gameObject.SetActive(true);
        if (pointStickRight != null) pointStickRight.gameObject.SetActive(true);
    }

    private void SpawnTimePenaltyText()
    {
        if (timerText == null) return;

        GameObject penaltyTextObj = new GameObject("TimePenaltyText");
        penaltyTextObj.transform.SetParent(timerText.transform.parent, false);
        RectTransform rect = penaltyTextObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.position = timerText.rectTransform.position + Vector3.down * 50f;

        TextMeshProUGUI penaltyText = penaltyTextObj.AddComponent<TextMeshProUGUI>();
        penaltyText.text = $"-{npcTimePenalty:0} seconds";
        penaltyText.font = timerText.font;
        penaltyText.fontSize = timerText.fontSize;
        penaltyText.alignment = TextAlignmentOptions.Center;
        penaltyText.enableAutoSizing = true;
        penaltyText.color = Color.red;

        StartCoroutine(FadePenaltyText(penaltyText));
    }

    private IEnumerator FadePenaltyText(TextMeshProUGUI penaltyText)
    {
        float elapsed = 0f;
        float duration = 1.5f;
        Color startColor = penaltyText.color;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            Color c = startColor;
            c.a = 1f - (elapsed / duration);
            penaltyText.color = c;
            yield return null;
        }
        Destroy(penaltyText.gameObject);
    }

    private void OnExcuseMe()
    {
        npcPointed = true;
        if (excuseMeButton != null) excuseMeButton.gameObject.SetActive(false);
        if (someoneInTheWayText != null) someoneInTheWayText.gameObject.SetActive(false);
        if (pointStickLeft != null) pointStickLeft.gameObject.SetActive(false);
        if (pointStickRight != null) pointStickRight.gameObject.SetActive(false);
        if (npcReplyText != null && npcReplyTexts != null && npcReplyTexts.Length > 0)
        {
            npcReplyText.text = npcReplyTexts[Random.Range(0, npcReplyTexts.Length)];
            npcReplyText.gameObject.SetActive(true);
        }
        StartCoroutine(NPCReplySequence());
    }

    private IEnumerator NPCReplySequence()
    {
        yield return new WaitForSeconds(npcReplyDuration);
        if (npcReplyText != null) npcReplyText.gameObject.SetActive(false);

        if (currentNpc != null && targetCamera != null)
        {
            float direction = Random.value < 0.5f ? -1f : 1f;
            Vector3 startPos = currentNpc.transform.position;
            Vector3 endPos = startPos + targetCamera.transform.right * npcMoveDistance * direction;
            float elapsed = 0f;
            float duration = npcMoveDistance / npcMoveSpeed;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                currentNpc.transform.position = Vector3.Lerp(startPos, endPos, elapsed / duration);
                yield return null;
            }
            currentNpc.transform.position = endPos;
            currentNpc.gameObject.SetActive(false);
        }

        isAtNpc = false;
        currentNpcIndex++;
        currentNpc = null;
        timerPaused = false;
        if (pointStickLeft != null) pointStickLeft.gameObject.SetActive(true);
        if (pointStickRight != null) pointStickRight.gameObject.SetActive(true);
    }

    private void OnTurnLeft()
    {
        bool isCorrect = currentWaypointIndex < correctTurnsLeft.Length && correctTurnsLeft[currentWaypointIndex];
        if (isCorrect)
        {
            StartTurningCamera(-90f);
        }
        else
        {
            ShowWrongTurnText();
        }
    }

    private void OnTurnRight()
    {
        bool isCorrect = currentWaypointIndex < correctTurnsLeft.Length && !correctTurnsLeft[currentWaypointIndex];
        if (isCorrect)
        {
            StartTurningCamera(90f);
        }
        else
        {
            ShowWrongTurnText();
        }
    }

    private void StartTurningCamera(float yRotation)
    {
        isTurningCamera = true;
        targetCameraTurnY = yRotation;
        targetCameraStartingY = targetCamera != null ? targetCamera.transform.eulerAngles.y : 0f;
        if (cinemachineCamera != null)
        {
            cinemachineCameraStartingY = cinemachineCamera.transform.eulerAngles.y;
            cinemachineCamera.Follow = null;
        }
    }

    private void TurnCamera()
    {
        if (targetCamera == null) return;

        float targetY = targetCameraStartingY + targetCameraTurnY;
        float currentY = targetCamera.transform.eulerAngles.y;
        float rotationStep = cameraTurnSpeed * Time.deltaTime * Mathf.Sign(targetCameraTurnY);

        float yDiff = Mathf.DeltaAngle(currentY, targetY);
        if (Mathf.Abs(yDiff) > Mathf.Abs(rotationStep))
        {
            currentY += rotationStep;
            targetCamera.transform.eulerAngles = new Vector3(targetCamera.transform.eulerAngles.x, currentY, targetCamera.transform.eulerAngles.z);

            if (cinemachineCamera != null)
            {
                float camTargetY = cinemachineCameraStartingY + targetCameraTurnY;
                float camCurrentY = cinemachineCamera.transform.eulerAngles.y;
                float camYDiff = Mathf.DeltaAngle(camCurrentY, camTargetY);
                if (Mathf.Abs(camYDiff) > Mathf.Abs(rotationStep))
                {
                    camCurrentY += rotationStep;
                    cinemachineCamera.transform.eulerAngles = new Vector3(cinemachineCamera.transform.eulerAngles.x, camCurrentY, cinemachineCamera.transform.eulerAngles.z);
                }
                else
                {
                    cinemachineCamera.transform.eulerAngles = new Vector3(cinemachineCamera.transform.eulerAngles.x, camTargetY, cinemachineCamera.transform.eulerAngles.z);
                }
            }
        }
        else
        {
            targetCamera.transform.eulerAngles = new Vector3(targetCamera.transform.eulerAngles.x, targetY, targetCamera.transform.eulerAngles.z);

            if (cinemachineCamera != null)
            {
                float camTargetY = cinemachineCameraStartingY + targetCameraTurnY;
                cinemachineCamera.transform.eulerAngles = new Vector3(cinemachineCamera.transform.eulerAngles.x, camTargetY, cinemachineCamera.transform.eulerAngles.z);
                cinemachineCamera.Follow = targetCamera.transform;
            }

            isTurningCamera = false;
            isAtWaypoint = false;
            timerPaused = false;
            currentWaypointIndex++;
            if (turnLeftButton != null) turnLeftButton.gameObject.SetActive(false);
            if (turnRightButton != null) turnRightButton.gameObject.SetActive(false);
            if (wrongTurnText != null) wrongTurnText.gameObject.SetActive(false);
            if (pointStickLeft != null) pointStickLeft.gameObject.SetActive(true);
            if (pointStickRight != null) pointStickRight.gameObject.SetActive(true);
        }
    }

    private void ShowWrongTurnText()
    {
        if (wrongTurnText != null)
        {
            if (wrongTurnFadeCoroutine != null) StopCoroutine(wrongTurnFadeCoroutine);
            wrongTurnText.gameObject.SetActive(true);
            CanvasGroup cg = wrongTurnText.GetComponent<CanvasGroup>();
            if (cg == null) cg = wrongTurnText.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 1f;
            wrongTurnFadeCoroutine = StartCoroutine(FadeOutWrongTurnText());
        }
    }

    private IEnumerator FadeOutWrongTurnText()
    {
        CanvasGroup cg = wrongTurnText.GetComponent<CanvasGroup>();
        float elapsed = 0f;
        while (elapsed < 2f)
        {
            elapsed += Time.deltaTime;
            if (cg != null) cg.alpha = 1f - (elapsed / 2f);
            yield return null;
        }
        if (wrongTurnText != null)
        {
            wrongTurnText.gameObject.SetActive(false);
        }
        wrongTurnFadeCoroutine = null;
    }

    private void OnDestroy()
    {
        OnTimeUp -= HandleTimeUp;
    }
}
