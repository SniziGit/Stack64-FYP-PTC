using UnityEngine;
using TypewriterDialoguePackage.VisualEditor;

/// <summary>
/// Central interaction key dispatcher, attached to the player. On the
/// interaction key it asks PlayerProximityScanner for the single closest
/// target and routes the press:
///   1. If the player is seated -> stand up (nothing else is available)
///   2. Closest target has a DialogueNPCTrigger -> start dialogue
///   3. Closest target has a SitInteraction -> seat interaction
/// Attach alongside PlayerProximityScanner on the player.
/// </summary>
public class PlayerInteractionManager : MonoBehaviour
{
    /// <summary>Singleton instance — there should only be one (on the player)</summary>
    public static PlayerInteractionManager Instance { get; private set; }

    [Header("References")]
    [Tooltip("Central scanner on the player. Auto-assigned from PlayerProximityScanner.Instance if empty.")]
    [SerializeField] private PlayerProximityScanner proximityScanner;

    [Tooltip("Seat manager in the scene. Auto-found if empty.")]
    [SerializeField] private SeatManager seatManager;

    [Header("Settings")]
    [SerializeField] private KeyCode interactionKey = KeyCode.E;

    private void Awake()
    {
        Instance = this;

        if (proximityScanner == null)
            proximityScanner = PlayerProximityScanner.Instance;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        if (proximityScanner == null)
            proximityScanner = PlayerProximityScanner.Instance;

        if (seatManager == null)
            seatManager = FindFirstObjectByType<SeatManager>();

        if (proximityScanner == null)
            Debug.LogWarning($"PlayerInteractionManager on '{gameObject.name}' could not find a PlayerProximityScanner. Add one to the player.", this);
    }

    private void Update()
    {
        if (!Input.GetKeyDown(interactionKey))
            return;

        // Never interact while a dialogue is running
        if (DialogueGraphRunner.AnyDialogueRunning)
            return;

        if (proximityScanner == null)
            return;

        // Seated? E stands the player up — NPC/seat interaction is unavailable
        if (seatManager != null && seatManager.TryStandPlayer())
            return;

        // Resolve the nearest NPC and nearest seat independently, then let
        // distance decide — interactable colliders are huge trigger volumes,
        // so a seat is measured to its actual seat spot, not its pivot.
        Vector3 playerPosition = transform.position;

        DialogueNPCTrigger npc = proximityScanner.GetClosest<DialogueNPCTrigger>();
        SitInteraction seat = proximityScanner.GetClosest<SitInteraction>();

        float npcDistance = npc != null
            ? HorizontalDistance(playerPosition, npc.transform.position)
            : Mathf.Infinity;

        float seatDistance = (seat != null && seatManager != null)
            ? HorizontalDistance(playerPosition, seat.GetInteractionPoint(playerPosition))
            : Mathf.Infinity;

        if (npcDistance <= seatDistance && npc != null && !IsNPCInteractionBlocked(npc.transform) && npc.IsInteractable)
        {
            npc.StartDialogue();
            return;
        }

        if (seatDistance < npcDistance && seat != null && seatManager != null)
        {
            seatManager.TryInteract(seat);
        }
    }

    /// <summary>
    /// True when an NPC is following the player AND a seat is nearer to the
    /// player than the given NPC — NPC interaction is suppressed in that case
    /// so the seat interaction takes priority.
    /// </summary>
    public bool IsNPCInteractionBlocked(Transform npcTransform)
    {
        if (npcTransform == null || proximityScanner == null)
            return false;

        // Rule only applies while an NPC is following the player
        if (!AnyNPCFollowing())
            return false;

        SitInteraction seat = proximityScanner.GetClosest<SitInteraction>();
        if (seat == null)
            return false;

        Vector3 playerPosition = transform.position;
        float seatDistance = HorizontalDistance(
            playerPosition, seat.GetInteractionPoint(playerPosition));
        float npcDistance = HorizontalDistance(playerPosition, npcTransform.position);

        return seatDistance < npcDistance;
    }

    /// <summary>XZ-plane distance — pivot heights shouldn't affect prioritisation</summary>
    private static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    private bool AnyNPCFollowing()
    {
        foreach (NPCFollow follow in FindObjectsByType<NPCFollow>(FindObjectsSortMode.None))
        {
            if (follow.IsFollowing)
                return true;
        }
        return false;
    }
}
