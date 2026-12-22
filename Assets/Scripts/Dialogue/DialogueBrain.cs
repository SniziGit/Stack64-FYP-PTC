using UnityEngine;
using TypewriterDialoguePackage.VisualEditor;
using System;

/// <summary>
/// A central dialogue bank that manages dialogue sets for multiple NPCs.
/// Each NPC can have multiple dialogue graphs, and the brain can swap
/// which dialogue graph is currently active for an NPC.
/// </summary>
public class DialogueBrain : MonoBehaviour
{
    [Serializable]
    public class NPCDialogueSet
    {
        [Tooltip("The NPC's trigger component")]
        [SerializeField] string npcName;
        public DialogueNPCTrigger npcTrigger;

        [Tooltip("Array of dialogue graphs available for this NPC")]
        public DialogueGraph[] dialogueGraphs;

        [Tooltip("Current active dialogue index")]
        public int currentDialogueIndex = 0;
    }

    [Header("Dialogue Sets")]
    [SerializeField] private NPCDialogueSet[] npcDialogueSets;

    // Currently selected NPC for Unity event calls
    private DialogueNPCTrigger targetNPC;

    /// <summary>
    /// Set the target NPC for subsequent dialogue operations.
    /// Use this in Unity events before calling SetNPCDialogue(int).
    /// </summary>
    /// <param name="npcTrigger">The NPC's trigger component to target</param>
    public void SetTargetNPC(DialogueNPCTrigger npcTrigger)
    {
        if (npcTrigger == null)
        {
            Debug.LogWarning("NPC Trigger is null", this);
            return;
        }

        targetNPC = npcTrigger;
    }

    /// <summary>
    /// Swap the dialogue graph for the currently targeted NPC by index.
    /// Use this in Unity events after calling SetTargetNPC.
    /// </summary>
    /// <param name="dialogueIndex">The index of the dialogue graph to use</param>
    public void SetNPCDialogue(int dialogueIndex)
    {
        if (targetNPC == null)
        {
            Debug.LogWarning("No target NPC set. Call SetTargetNPC first.", this);
            return;
        }

        SetNPCDialogue(targetNPC, dialogueIndex);
    }

    /// <summary>
    /// Swap the dialogue graph for a specific NPC by index.
    /// </summary>
    /// <param name="npcTrigger">The NPC's trigger component</param>
    /// <param name="dialogueIndex">The index of the dialogue graph to use</param>
    public void SetNPCDialogue(DialogueNPCTrigger npcTrigger, int dialogueIndex)
    {
        if (npcTrigger == null)
        {
            Debug.LogWarning("NPC Trigger is null", this);
            return;
        }

        NPCDialogueSet dialogueSet = FindDialogueSet(npcTrigger);
        if (dialogueSet == null)
        {
            Debug.LogWarning($"No dialogue set found for NPC {npcTrigger.gameObject.name}", this);
            return;
        }

        if (dialogueSet.dialogueGraphs == null || dialogueSet.dialogueGraphs.Length == 0)
        {
            Debug.LogWarning($"No dialogue graphs assigned for NPC {npcTrigger.gameObject.name}", this);
            return;
        }

        if (dialogueIndex < 0 || dialogueIndex >= dialogueSet.dialogueGraphs.Length)
        {
            Debug.LogWarning($"Invalid dialogue index {dialogueIndex} for NPC {npcTrigger.gameObject.name}. Valid range: 0-{dialogueSet.dialogueGraphs.Length - 1}", this);
            return;
        }

        dialogueSet.currentDialogueIndex = dialogueIndex;
        npcTrigger.SetDialogueGraph(dialogueSet.dialogueGraphs[dialogueIndex]);
    }

    /// <summary>
    /// Get the current dialogue index for an NPC.
    /// </summary>
    public int GetCurrentDialogueIndex(DialogueNPCTrigger npcTrigger)
    {
        NPCDialogueSet dialogueSet = FindDialogueSet(npcTrigger);
        if (dialogueSet == null)
        {
            Debug.LogWarning($"No dialogue set found for NPC {npcTrigger.gameObject.name}", this);
            return 0;
        }

        return dialogueSet.currentDialogueIndex;
    }

    /// <summary>
    /// Get the dialogue graph at a specific index for an NPC.
    /// </summary>
    public DialogueGraph GetDialogueGraph(DialogueNPCTrigger npcTrigger, int dialogueIndex)
    {
        NPCDialogueSet dialogueSet = FindDialogueSet(npcTrigger);
        if (dialogueSet == null)
        {
            Debug.LogWarning($"No dialogue set found for NPC {npcTrigger.gameObject.name}", this);
            return null;
        }

        if (dialogueSet.dialogueGraphs == null || dialogueIndex < 0 || dialogueIndex >= dialogueSet.dialogueGraphs.Length)
        {
            return null;
        }

        return dialogueSet.dialogueGraphs[dialogueIndex];
    }

    /// <summary>
    /// Find the dialogue set for a specific NPC trigger.
    /// </summary>
    private NPCDialogueSet FindDialogueSet(DialogueNPCTrigger npcTrigger)
    {
        if (npcDialogueSets == null)
        {
            return null;
        }

        foreach (NPCDialogueSet dialogueSet in npcDialogueSets)
        {
            if (dialogueSet != null && dialogueSet.npcTrigger == npcTrigger)
            {
                return dialogueSet;
            }
        }

        return null;
    }

    /// <summary>
    /// Initialize all NPCs with their first dialogue graph on start.
    /// </summary>
    private void Start()
    {
        if (npcDialogueSets == null)
        {
            return;
        }

        foreach (NPCDialogueSet dialogueSet in npcDialogueSets)
        {
            if (dialogueSet != null && dialogueSet.npcTrigger != null)
            {
                if (dialogueSet.dialogueGraphs != null && dialogueSet.dialogueGraphs.Length > 0)
                {
                    dialogueSet.currentDialogueIndex = 0;
                    dialogueSet.npcTrigger.SetDialogueGraph(dialogueSet.dialogueGraphs[0]);
                }
            }
        }
    }

    /// <summary>
    /// Set an NPC's interactability.
    /// </summary>
    public void SetNPCInteractable(DialogueNPCTrigger npcTrigger, bool interactable)
    {
        if (npcTrigger == null)
        {
            Debug.LogWarning("NPC Trigger is null", this);
            return;
        }

        npcTrigger.SetInteractable(interactable);
    }

    /// <summary>
    /// Set an NPC's interactability using GameObject reference.
    /// </summary>
    public void SetNPCInteractable(GameObject npcGameObject, bool interactable)
    {
        if (npcGameObject == null)
        {
            Debug.LogWarning("NPC GameObject is null", this);
            return;
        }

        DialogueNPCTrigger trigger = npcGameObject.GetComponent<DialogueNPCTrigger>();
        if (trigger == null)
        {
            Debug.LogWarning($"No DialogueNPCTrigger found on {npcGameObject.name}", this);
            return;
        }

        trigger.SetInteractable(interactable);
    }
}
