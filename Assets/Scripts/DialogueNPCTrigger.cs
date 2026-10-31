using UnityEngine;
using TypewriterDialoguePackage.VisualEditor;

public class DialogueNPCTrigger : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DialogueGraphRunner dialogueRunner;
    [SerializeField] private DialogueGraph dialogueGraph;
    [SerializeField] private GameObject interactionPopup;
    [SerializeField] private Player player;

    [SerializeField]
    private Vector3 interactionPopupOffset = new Vector3(0f, 2f, 0f);

    [Header("Settings")]
    [SerializeField] private KeyCode interactionKey = KeyCode.Space;

    private bool playerInRange;
    private bool isDialogueActive;
    private bool waitForKeyRelease;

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

        // Follow the NPC's position with the configured offset
        interactionPopup.transform.position =
            transform.position + interactionPopupOffset;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            if (player == null)
                player = other.GetComponent<Player>();
            if (interactionPopup != null)
            {
                interactionPopup.transform.position =
                    transform.position + interactionPopupOffset;

                interactionPopup.SetActive(true);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            if (interactionPopup != null)
                interactionPopup.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = true;
            if (player == null)
                player = collision.GetComponent<Player>();
            if (interactionPopup != null)
            {
                interactionPopup.transform.position =
                    transform.position + interactionPopupOffset;

                interactionPopup.SetActive(true);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = false;
            if (interactionPopup != null)
                interactionPopup.SetActive(false);
        }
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
            player.canMove = false;
        if (interactionPopup != null)
            interactionPopup.SetActive(false);
    }

    private void OnDialogEnd()
    {
        isDialogueActive = false;
        if (player != null)
            player.canMove = true;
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
