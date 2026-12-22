using UnityEngine;
using TypewriterDialoguePackage.VisualEditor;

/// <summary>
/// NPC dialogue interaction driven by the player's central
/// PlayerProximityScanner. The NPC only accepts interaction while it is
/// inside the scanner radius AND is the closest detected target — the
/// interaction popup is managed centrally by the scanner.
/// The NPC still needs a collider on a layer included in the scanner's
/// Target Layers mask.
/// </summary>
public class DialogueNPCTrigger : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DialogueGraphRunner dialogueRunner;
    [SerializeField] private DialogueGraph dialogueGraph;

    [Header("Settings")]
    [SerializeField] private bool isInteractable = true;
    // Interaction key is handled centrally by PlayerInteractionManager (E).

    [Tooltip("Central scanner on the player. Auto-assigned from PlayerProximityScanner.Instance if empty.")]
    [SerializeField] private PlayerProximityScanner proximityScanner;

    private Player player;
    private bool isDialogueActive;
    private bool canMoveBeforeDialogue;
    private bool movementManaged;

    /// <summary>
    /// Public property to check or set if this NPC is interactable.
    /// </summary>
    public bool IsInteractable
    {
        get => isInteractable;
        set => isInteractable = value;
    }

    /// <summary>True while this NPC is inside the scanner radius</summary>
    private bool PlayerInRange =>
        proximityScanner != null &&
        proximityScanner.IsInRangeOf(transform);

    /// <summary>True while this NPC is the closest target to the player</summary>
    private bool IsClosestTarget =>
        proximityScanner != null &&
        proximityScanner.IsClosestTargetOf(transform);

    /// <summary>
    /// False while the player is seated or otherwise movement-locked —
    /// NPC interaction is unavailable in that state.
    /// </summary>
    private bool PlayerCanMove
    {
        get
        {
            if (player == null)
                player = FindFirstObjectByType<Player>();
            return player == null || player.canMove;
        }
    }

    /// <summary>
    /// True when PlayerInteractionManager suppresses NPC interaction —
    /// an NPC is following and a seat is nearer to the player.
    /// </summary>
    private bool InteractionBlocked
    {
        get
        {
            PlayerInteractionManager manager = PlayerInteractionManager.Instance
                ?? FindFirstObjectByType<PlayerInteractionManager>();
            return manager != null && manager.IsNPCInteractionBlocked(transform);
        }
    }

    private void Awake()
    {
        if (proximityScanner == null)
            proximityScanner = PlayerProximityScanner.Instance;
    }

    private void Start()
    {
        if (player == null)
            player = FindFirstObjectByType<Player>();

        if (proximityScanner == null)
            proximityScanner = PlayerProximityScanner.Instance;

        // Check for old legacy references and clear them to prevent errors
        if (dialogueRunner == null)
        {
            Debug.LogWarning($"DialogueNPCTrigger on {gameObject.name} is missing DialogueGraphRunner reference. Please assign it in the inspector.", this);
        }

        if (dialogueGraph == null)
        {
            Debug.LogWarning($"DialogueNPCTrigger on {gameObject.name} is missing DialogueGraph reference. Please assign it in the inspector.", this);
        }

        if (proximityScanner == null)
        {
            Debug.LogWarning($"DialogueNPCTrigger on {gameObject.name} could not find a PlayerProximityScanner. Add one to the player.", this);
        }

        if (dialogueRunner != null)
        {
            dialogueRunner.OnDialogueStart += OnDialogStart;
            dialogueRunner.OnDialogueEnd += OnDialogEnd;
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
        if (player == null)
            player = FindFirstObjectByType<Player>();

        // Only the trigger that started this dialogue manages movement.
        // Other triggers sharing the same DialogueGraphRunner must not
        // capture/restore canMove — their snapshot would be the already-
        // locked value and would re-lock the player on dialogue end.
        if (isDialogueActive && player != null)
        {
            canMoveBeforeDialogue = player.canMove;
            player.canMove = false;
            movementManaged = true;
        }
    }

    private void OnDialogEnd()
    {
        isDialogueActive = false;
        // Restore the movement permission the player had before the dialogue
        // (a seated/locked player keeps canMove = false)
        if (movementManaged && player != null)
            player.canMove = canMoveBeforeDialogue;
        movementManaged = false;
    }

    /// <summary>
    /// Set the dialogue graph for this NPC. Called by DialogueBrain.
    /// </summary>
    public void SetDialogueGraph(DialogueGraph graph)
    {
        dialogueGraph = graph;
    }

    /// <summary>
    /// Make this NPC interactable.
    /// </summary>
    public void SetInteractable(bool interactable)
    {
        isInteractable = interactable;
    }

    public void StartDialogue()
    {
        if (isDialogueActive)
        {
            return;
        }

        if (!isInteractable)
            return;

        if (!PlayerCanMove || InteractionBlocked)
            return;

        if (dialogueRunner == null || dialogueGraph == null)
            return;

        isDialogueActive = true;

        // Set the dialogue graph and start
        dialogueRunner.SetDialogueGraph(dialogueGraph);
        dialogueRunner.StartDialogue();
    }

}
