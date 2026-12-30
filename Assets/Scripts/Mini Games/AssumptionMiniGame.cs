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
    private bool[] deductionPressed = new bool[5];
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

        SetupDeductionButtons();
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

        RemoveDeductionButtonListeners();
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

            ShowDeductionButtonForNPC(currentNPCIndex);

            StartCoroutine(LockCameraOntoNPC(npcs[currentNPCIndex]));
        }
    }

    private void OnBackClicked()
    {
        isExamining = false;

        if (backButton != null)
            backButton.gameObject.SetActive(false);

        HideAllDeductionButtons();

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

    private void SetupDeductionButtons()
    {
        Button[] deductionButtons = { deductionButton1, deductionButton2, deductionButton3, deductionButton4, deductionButton5 };
        string[] deductionTexts = {
            "His leg is in a cast... He might have difficulty standing for long periods.",
            "He's busy looking at his phone. Maybe he's catching up on some work.",
            "She looks rather tired... Standing for too long might be difficult for her",
            "Oh, she has the 'May I have a seat' card, I shouldn't ask her then.",
            "He's asleep, wouldn't want to wake her up."
        };

        for (int i = 0; i < deductionButtons.Length; i++)
        {
            if (deductionButtons[i] != null)
            {
                deductionButtons[i].gameObject.SetActive(false);
                int index = i;
                string text = deductionTexts[i];
                deductionButtons[i].onClick.AddListener(() => OnDeductionButtonClicked(index, text));
            }
        }

        if (finishDeductionButton != null)
        {
            finishDeductionButton.gameObject.SetActive(false);
            finishDeductionButton.onClick.AddListener(OnFinishDeductionClicked);
        }
    }

    private void RemoveDeductionButtonListeners()
    {
        Button[] deductionButtons = { deductionButton1, deductionButton2, deductionButton3, deductionButton4, deductionButton5 };
        for (int i = 0; i < deductionButtons.Length; i++)
        {
            if (deductionButtons[i] != null)
            {
                deductionButtons[i].onClick.RemoveAllListeners();
            }
        }

        if (finishDeductionButton != null)
        {
            finishDeductionButton.onClick.RemoveAllListeners();
        }
    }

    private void ShowDeductionButtonForNPC(int npcIndex)
    {
        HideAllDeductionButtons();

        Button[] deductionButtons = { deductionButton1, deductionButton2, deductionButton3, deductionButton4, deductionButton5 };
        if (npcIndex >= 0 && npcIndex < deductionButtons.Length && deductionButtons[npcIndex] != null && !deductionPressed[npcIndex])
        {
            deductionButtons[npcIndex].gameObject.SetActive(true);
        }
    }

    private void HideAllDeductionButtons()
    {
        Button[] deductionButtons = { deductionButton1, deductionButton2, deductionButton3, deductionButton4, deductionButton5 };
        for (int i = 0; i < deductionButtons.Length; i++)
        {
            if (deductionButtons[i] != null)
            {
                deductionButtons[i].gameObject.SetActive(false);
            }
        }
    }

    private void OnDeductionButtonClicked(int index, string text)
    {
        deductionPressed[index] = true;

        Button[] deductionButtons = { deductionButton1, deductionButton2, deductionButton3, deductionButton4, deductionButton5 };
        if (deductionButtons[index] != null)
        {
            deductionButtons[index].gameObject.SetActive(false);
        }

        StartCoroutine(ShowDeductionThoughts(text));

        CheckAllDeductionsPressed();
    }

    private IEnumerator ShowDeductionThoughts(string text)
    {
        if (deductionThoughts != null)
        {
            deductionThoughts.text = text;
            deductionThoughts.gameObject.SetActive(true);
            deductionThoughts.alpha = 1f;

            yield return new WaitForSeconds(4f);

            float fadeSpeed = 2f;
            while (deductionThoughts.alpha > 0f)
            {
                deductionThoughts.alpha -= fadeSpeed * Time.deltaTime;
                yield return null;
            }

            deductionThoughts.gameObject.SetActive(false);
            deductionThoughts.alpha = 1f;
        }
    }

    private void CheckAllDeductionsPressed()
    {
        bool allPressed = true;
        for (int i = 0; i < deductionPressed.Length; i++)
        {
            if (!deductionPressed[i])
            {
                allPressed = false;
                break;
            }
        }

        if (allPressed && finishDeductionButton != null)
        {
            finishDeductionButton.gameObject.SetActive(true);
        }
    }

    private void OnFinishDeductionClicked()
    {
        gameWon = true;
        EndMinigame();
    }

}
