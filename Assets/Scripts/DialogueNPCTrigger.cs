using UnityEngine;
using TypewriterDialoguePackage.VisualEditor;

public class DialogueNPCTrigger : PlayerProximityTrigger
{
    [Header("References")]
    [SerializeField] private DialogueGraphRunner dialogueRunner;
    [SerializeField] private DialogueGraph dialogueGraph;
    [SerializeField] private GameObject interactionPopup;

    [SerializeField]
    private Vector3 interactionPopupOffset = new Vector3(0f, 2f, 0f);

    [Header("Settings")]
    [SerializeField] private KeyCode interactionKey = KeyCode.Space;

    private bool isDialogueActive;
    private bool waitForKeyRelease;
    private bool canMoveBeforeDialogue;

    private void Start()
    {
        // Check for old legacy references and clear them to prevent errors
        if (dialogueRunner == null)
        {
            Debug.LogWarning($"DialogueNPCTrigger on {gameObject.name} is missing DialogueGraphRunner reference. Please assign it in the inspector.", this);
        }

        if (dialogueGraph == null)
        {
            Debug.LogWarning($"DialogueNPCTrigger on {gameObject.name} is missing DialogueGraph reference. Please assign it in the inspector.", this);
        }

        if (dialogueRunner != null)
        {
            dialogueRunner.OnDialogueStart += OnDialogStart;
            dialogueRunner.OnDialogueEnd += OnDialogEnd;
        }
    }

    private void Update()
    {
        if (waitForKeyRelease)
        {
            if (!Input.GetKey(interactionKey))
            {
                waitForKeyRelease = false;
            }
            return;
        }

        if (playerInRange && !isDialogueActive && Input.GetKeyDown(interactionKey))
        {
            StartDialogue();
        }
    }

    private void LateUpdate()
    {
        if (interactionPopup == null || !playerInRange)
            return;

        if (isDialogueActive || DialogueGraphRunner.AnyDialogueRunning)
        {
            interactionPopup.SetActive(false);
            return;
        }

        ShowInteractionPopup();
    }

    private void ShowInteractionPopup()
    {
        if (interactionPopup == null || isDialogueActive || DialogueGraphRunner.AnyDialogueRunning)
            return;

        interactionPopup.transform.position =
            transform.position + interactionPopupOffset;
        interactionPopup.SetActive(true);
    }

    protected override void OnPlayerEnterRange()
    {
        ShowInteractionPopup();
    }

    protected override void OnPlayerExitRange()
    {
        if (interactionPopup != null)
            interactionPopup.SetActive(false);
    }

    private void OnDestroy()
    {
        if (dialogueRunner != null)
        {
            dialogueRunner.OnDialogueStart -= OnDialogStart;
            dialogueRunner.OnDialogueEnd -= OnDialogEnd;
        }
    }

    private void OnDialogStart()
    {
        if (player != null)
        {
            canMoveBeforeDialogue = player.canMove;
            player.canMove = false;
        }
        if (interactionPopup != null)
            interactionPopup.SetActive(false);
    }

    private void OnDialogEnd()
    {
        isDialogueActive = false;
        // Restore the movement permission the player had before the dialogue
        // (a seated/locked player keeps canMove = false)
        if (player != null)
            player.canMove = canMoveBeforeDialogue;
        if (playerInRange)
            ShowInteractionPopup();
    }


    public void StartDialogue()
    {
        if (isDialogueActive)
        {
            return;
        }

        if (dialogueRunner == null || dialogueGraph == null)
            return;

        isDialogueActive = true;
        waitForKeyRelease = true;

        // Set the dialogue graph and start
        dialogueRunner.SetDialogueGraph(dialogueGraph);
        dialogueRunner.StartDialogue();
    }

}
