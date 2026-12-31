using UnityEngine;
using TypewriterDialoguePackage.VisualEditor;
using Storyline;

/// <summary>
/// NPC dialogue interaction with self-contained dialogue state management.
/// Each NPC can have multiple dialogue graphs that can be swapped based on
/// game progress (e.g., greeting, after quest complete, final goodbye).
///
/// Interaction Modes:
/// - Scanner-based (default): NPC only accepts interaction while inside the
///   player's scanner radius AND is the closest detected target. The interaction
///   popup is managed centrally by the scanner.
/// - Trigger-based (optional): Set triggerOnEnter=true to auto-start dialogue
///   when player enters the NPC's trigger collider. Use triggerOnce=true to
///   prevent re-triggering after the first interaction.
///
/// The NPC needs a collider on a layer included in the scanner's Target Layers mask
/// for scanner-based interaction, or a trigger collider for trigger-based interaction.
/// </summary>
public class DialogueNPCTrigger : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DialogueGraphRunner dialogueRunner;

    [Header("Dialogue Graphs")]
    [Tooltip("Array of dialogue graphs for this NPC. Use dialogueIndex to swap between them.")]
    [SerializeField] private DialogueGraph[] dialogueGraphs;

    [Tooltip("Unique identifier for this NPC (used for dialogue history tracking)")]
    [SerializeField] private string npcId;

    [Header("Settings")]
    [SerializeField] private bool isInteractable = true;
    [SerializeField] private int currentDialogueIndex = 0;

    [Tooltip("If true, dialogue starts automatically when player enters trigger bounds.")]
    [SerializeField] private bool triggerOnEnter = false;

    [Tooltip("If true, NPC becomes uninteractable after being triggered once.")]
    [SerializeField] private bool triggerOnce = false;

    [Tooltip("Central scanner on the player. Auto-assigned from PlayerProximityScanner.Instance if empty.")]
    [SerializeField] private PlayerProximityScanner proximityScanner;

    private Player player;
    private bool isDialogueActive;
    private bool canMoveBeforeDialogue;
    private bool movementManaged;
    private bool hasTriggered;

    /// <summary>
    /// Public property to check or set if this NPC is interactable.
    /// </summary>
    public bool IsInteractable
    {
        get => isInteractable;
        set => isInteractable = value;
    }

    /// <summary>
    /// Current dialogue index being used.
    /// </summary>
    public int CurrentDialogueIndex => currentDialogueIndex;

    /// <summary>
    /// Get the currently active dialogue graph.
    /// </summary>
    public DialogueGraph CurrentDialogueGraph
    {
        get
        {
            if (dialogueGraphs == null || currentDialogueIndex < 0 || currentDialogueIndex >= dialogueGraphs.Length)
                return null;
            return dialogueGraphs[currentDialogueIndex];
        }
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
    /// False while the player is seated or otherwise movement-locked.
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
    /// True when PlayerInteractionManager suppresses NPC interaction.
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

        // Auto-generate npcId from GameObject name if not set
        if (string.IsNullOrEmpty(npcId))
            npcId = gameObject.name;
    }

    private void Start()
    {
        if (player == null)
            player = FindFirstObjectByType<Player>();

        if (proximityScanner == null)
            proximityScanner = PlayerProximityScanner.Instance;

        if (dialogueRunner == null)
        {
            Debug.LogWarning($"DialogueNPCTrigger on {gameObject.name} is missing DialogueGraphRunner reference.", this);
        }

        if (dialogueGraphs == null || dialogueGraphs.Length == 0)
        {
            Debug.LogWarning($"DialogueNPCTrigger on {gameObject.name} has no dialogue graphs assigned.", this);
        }

        if (proximityScanner == null)
        {
            Debug.LogWarning($"DialogueNPCTrigger on {gameObject.name} could not find a PlayerProximityScanner.", this);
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

    private void OnTriggerEnter(Collider other)
    {
        if (!triggerOnEnter)
            return;

        if (hasTriggered && triggerOnce)
            return;

        if (!other.CompareTag("Player"))
            return;

        StartDialogue();
        hasTriggered = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!triggerOnEnter)
            return;

        if (hasTriggered && triggerOnce)
            return;

        if (!other.CompareTag("Player"))
            return;

        StartDialogue();
        hasTriggered = true;
    }

    private void OnDialogStart()
    {
        if (player == null)
            player = FindFirstObjectByType<Player>();

        // Only the trigger that started this dialogue manages movement.
        if (isDialogueActive && player != null)
        {
            canMoveBeforeDialogue = player.canMove;
            player.canMove = false;
            movementManaged = true;
        }

        // Record that this dialogue was played
        if (GameStateTracker.Instance != null && !string.IsNullOrEmpty(npcId))
        {
            GameStateTracker.Instance.RecordDialoguePlayed(npcId, currentDialogueIndex);
        }
    }

    private void OnDialogEnd()
    {
        isDialogueActive = false;
        if (movementManaged && player != null)
            player.canMove = canMoveBeforeDialogue;
        movementManaged = false;
    }

    /// <summary>
    /// Set the dialogue index to use. Call this to swap dialogue states.
    /// </summary>
    public void SetDialogueIndex(int index)
    {
        if (dialogueGraphs == null || dialogueGraphs.Length == 0)
        {
            Debug.LogWarning($"No dialogue graphs assigned to {gameObject.name}", this);
            return;
        }

        if (index < 0 || index >= dialogueGraphs.Length)
        {
            Debug.LogWarning($"Invalid dialogue index {index} for {gameObject.name}. Valid range: 0-{dialogueGraphs.Length - 1}", this);
            return;
        }

        currentDialogueIndex = index;
        Debug.Log($"{gameObject.name} dialogue set to index {index}");
    }

    /// <summary>
    /// Set the dialogue graph directly (for dynamic assignment).
    /// </summary>
    public void SetDialogueGraph(DialogueGraph graph)
    {
        if (graph == null)
        {
            Debug.LogWarning($"Cannot set null dialogue graph on {gameObject.name}", this);
            return;
        }

        if (dialogueGraphs == null)
            dialogueGraphs = new DialogueGraph[1];
        else if (dialogueGraphs.Length == 0)
            dialogueGraphs = new DialogueGraph[1];
        else
            dialogueGraphs[0] = graph;

        currentDialogueIndex = 0;
    }

    /// <summary>
    /// Make this NPC interactable.
    /// </summary>
    public void SetInteractable(bool interactable)
    {
        isInteractable = interactable;
    }

    /// <summary>
    /// Reset the trigger state so it can be triggered again.
    /// </summary>
    public void ResetTrigger()
    {
        hasTriggered = false;
    }

    /// <summary>
    /// Check if a specific dialogue has been played before.
    /// </summary>
    public bool HasPlayedDialogue(int dialogueIndex)
    {
        if (GameStateTracker.Instance == null || string.IsNullOrEmpty(npcId))
            return false;
        return GameStateTracker.Instance.HasPlayedDialogue(npcId, dialogueIndex);
    }

    /// <summary>
    /// Get how many times the player has talked to this NPC.
    /// </summary>
    public int GetTimesTalkedTo()
    {
        if (GameStateTracker.Instance == null || string.IsNullOrEmpty(npcId))
            return 0;
        return GameStateTracker.Instance.GetTimesTalkedTo(npcId);
    }

    public void StartDialogue()
    {
        if (isDialogueActive)
            return;

        if (!isInteractable)
            return;

        if (!PlayerCanMove || InteractionBlocked)
            return;

        if (dialogueRunner == null)
            return;

        DialogueGraph graph = CurrentDialogueGraph;
        if (graph == null)
        {
            Debug.LogWarning($"No dialogue graph available for {gameObject.name} at index {currentDialogueIndex}", this);
            return;
        }

        isDialogueActive = true;
        dialogueRunner.SetDialogueGraph(graph);
        dialogueRunner.StartDialogue();
    }
}
