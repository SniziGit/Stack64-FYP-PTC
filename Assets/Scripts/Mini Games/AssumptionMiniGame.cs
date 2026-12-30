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
using TMPro.EditorUtilities;
using UnityEngine.AI;
public class AssumptionMiniGame : MiniGameBase
{
    [Header("Mini Game Specific UI References")]
    [SerializeField] private TMP_Text instructionsText;
    [SerializeField] private Joystick joystick;
    [SerializeField] private Button examineButton;
    [SerializeField] private Button backButton;
    [SerializeField] private Button deductionButton1, deductionButton2, deductionButton3, deductionButton4, deductionButton5;
    [SerializeField] private TMP_Text deductionThoughts;
    [SerializeField] private Button finishDeductionButton;

    [Header("Mini Game Specific GameObject References/Settings")]
    [SerializeField] private GameObject camera;
    [SerializeField] private GameObject[] npcs;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private CinemachineCamera cinemachineCamera;
    [SerializeField] private float verticalMoveSpeed = 3f;
    [SerializeField] private float minVerticalLimit = -2f;
    [SerializeField] private float maxVerticalLimit = 2f;
    [SerializeField] private float npcHoverDistance = 5f;
    [SerializeField] private float fovTransitionSpeed = 5f;
    [SerializeField] private float zoomInZOffset = -1f;

    private bool movementAllowed = false;
    private bool isExamining = false;
    private int currentNPCIndex = -1;
    private float baseFOV;
    private float originalCameraY;
    private float originalCameraZ;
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

    protected override void OnMinigameStart()
    {
        if (examineButton != null)
        {
            examineButton.gameObject.SetActive(false);
            examineButton.onClick.AddListener(OnExamineClicked);
        }

        if (backButton != null)
        {
            backButton.gameObject.SetActive(false);
            backButton.onClick.AddListener(OnBackClicked);
        }
    }

    private IEnumerator StartMinigameSequence()
    {
        // Hide game elements initially
        if (camera != null)
            camera.SetActive(false);

        yield return new WaitForSeconds(5f);

        // Hide instructions text
        if (instructionsText != null)
            instructionsText.gameObject.SetActive(false);

        // Allow movement after instructions are hidden
        movementAllowed = true;

        // Start the minigame (this starts the timer)
        StartMinigame();

        // Show game elements
        if (camera != null)
        {
            camera.SetActive(true);
            originalCameraY = camera.transform.position.y;
            originalCameraZ = camera.transform.position.z;
        }

        // Set base FOV to 60
        baseFOV = 60f;
    }

    protected override void OnMinigameEnd()
    {
        if (examineButton != null)
            examineButton.onClick.RemoveListener(OnExamineClicked);
        if (backButton != null)
            backButton.onClick.RemoveListener(OnBackClicked);
    }

    protected override void OnMinigameUpdate()
    {
        if (movementAllowed)
        {
            ViewNPC();

            if (isExamining)
            {
                if (joystick != null && camera != null)
                {
                    float verticalInput = joystick.Direction.y;
                    Vector3 newPosition = camera.transform.position;
                    newPosition.y += verticalInput * verticalMoveSpeed * Time.deltaTime;
                    newPosition.y = Mathf.Clamp(newPosition.y, minVerticalLimit, maxVerticalLimit);
                    camera.transform.position = newPosition;
                }
            }
            else
            {
                if (joystick != null && camera != null)
                {
                    float horizontalInput = joystick.Direction.x;
                    Vector3 newPosition = camera.transform.position;
                    newPosition.x += horizontalInput * moveSpeed * Time.deltaTime;
                    camera.transform.position = newPosition;
                }
            }
        }
    }

    private void ViewNPC()
    {
        if (isExamining || npcs == null || npcs.Length == 0 || camera == null)
            return;

        bool hoveringOverNPC = false;
        int closestNPCIndex = -1;
        float closestDistance = npcHoverDistance;

        for (int i = 0; i < npcs.Length; i++)
        {
            if (npcs[i] == null)
                continue;

            float distance = Vector3.Distance(camera.transform.position, npcs[i].transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestNPCIndex = i;
                hoveringOverNPC = true;
            }
        }

        if (examineButton != null)
        {
            examineButton.gameObject.SetActive(hoveringOverNPC);
        }

        currentNPCIndex = closestNPCIndex;
    }

    private void OnExamineClicked()
    {
        if (currentNPCIndex >= 0 && currentNPCIndex < npcs.Length && npcs[currentNPCIndex] != null)
        {
            isExamining = true;

            if (examineButton != null)
                examineButton.gameObject.SetActive(false);

            if (backButton != null)
                backButton.gameObject.SetActive(true);

            StartCoroutine(LockCameraOntoNPC(npcs[currentNPCIndex]));
        }
    }

    private void OnBackClicked()
    {
        isExamining = false;

        if (backButton != null)
            backButton.gameObject.SetActive(false);

        if (cinemachineCamera != null)
        {
            StartCoroutine(RestoreFOV());
        }
    }

    private IEnumerator LockCameraOntoNPC(GameObject targetNPC)
    {
        if (camera == null || targetNPC == null)
            yield break;

        Vector3 targetPosition = targetNPC.transform.position;
        targetPosition.z += zoomInZOffset;

        while (Vector3.Distance(camera.transform.position, targetPosition) > 0.05f)
        {
            camera.transform.position = Vector3.Lerp(camera.transform.position, targetPosition, Time.deltaTime * fovTransitionSpeed);
            yield return null;
        }

        camera.transform.position = targetPosition;
    }

    private IEnumerator RestoreFOV()
    {
        if (camera == null)
            yield break;

        float targetY = originalCameraY;
        float targetZ = -4.131f;

        while (Mathf.Abs(camera.transform.position.y - targetY) > 0.05f ||
               Mathf.Abs(camera.transform.position.z - targetZ) > 0.05f)
        {
            Vector3 newPosition = camera.transform.position;
            newPosition.y = Mathf.Lerp(newPosition.y, targetY, Time.deltaTime * fovTransitionSpeed);
            newPosition.z = Mathf.Lerp(newPosition.z, targetZ, Time.deltaTime * fovTransitionSpeed);
            camera.transform.position = newPosition;

            yield return null;
        }

        camera.transform.position = new Vector3(camera.transform.position.x, targetY, targetZ);
    }

}
