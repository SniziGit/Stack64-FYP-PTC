using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Storyline;

/// <summary>
/// Registry and occupancy tracker for seats. Maintains the list of active
/// SitInteraction components (self-registered by each seat) and answers
/// which seats are occupied. Proximity detection and interaction dispatch
/// are handled by PlayerProximityScanner / PlayerInteractionManager — this
/// class no longer does its own radius or key handling.
/// </summary>
public class SeatManager : MonoBehaviour
{
    /// <summary>Singleton instance — seats register themselves here</summary>
    public static SeatManager Instance { get; private set; }

    [Header("References")]
    [Tooltip("Player GameObject")]
    [SerializeField] private GameObject player;

    [Tooltip("NPC GameObject (companion)")]
    [SerializeField] private GameObject npc;

    [Tooltip("Key to toggle NPC follow (debug)")]
    [SerializeField] private KeyCode toggleFollowKey = KeyCode.Q;

    [Tooltip("Child GameObject (unused currently, kept for future)")]
    [SerializeField] private GameObject Child;

    // Registry of all live SitInteraction components in the scene
    private readonly List<SitInteraction> activeSeats = new List<SitInteraction>();

    /// <summary>All currently active SitInteraction components</summary>
    public IReadOnlyList<SitInteraction> ActiveSeats => activeSeats;

    /// <summary>Seats that currently have at least one occupant</summary>
    public IEnumerable<SitInteraction> OccupiedSeats =>
        activeSeats.Where(seat => seat != null && seat.OccupiedCount > 0);

    // Seat option selection state (sit yourself vs offer to NPC)
    private SitInteraction selectedSeat;
    private bool showingSeatOptions = false;

    private void Awake()
    {
        Instance = this;

        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player");
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        // Handle seat option selection when showing options
        if (showingSeatOptions)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                OfferSeatToPlayer(selectedSeat);
                showingSeatOptions = false;
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                OfferSeatToNPC(selectedSeat);
                showingSeatOptions = false;
            }
        }

        // Handle toggle follow key (debug)
        if (Input.GetKeyDown(toggleFollowKey))
        {
            ToggleNPCFollow();
        }
    }

    // ==================================================
    // REGISTRY
    // ==================================================

    internal void RegisterSeat(SitInteraction seat)
    {
        if (seat != null && !activeSeats.Contains(seat))
            activeSeats.Add(seat);
    }

    internal void UnregisterSeat(SitInteraction seat)
    {
        activeSeats.Remove(seat);
    }

    // ==================================================
    // INTERACTION (called by PlayerInteractionManager)
    // ==================================================

    /// <summary>
    /// Handles a seat interaction for the seat the dispatcher resolved as
    /// nearest. Shows the sit/offer choice when an NPC is following.
    /// </summary>
    public void TryInteract(SitInteraction seat)
    {
        if (seat == null || !activeSeats.Contains(seat))
            return;

        // Check if seat is fully occupied
        if (seat.IsFullyOccupied)
        {
            Debug.Log($"Seat is fully occupied ({seat.OccupiedCount}/{seat.TotalSeats})");
            return;
        }

        selectedSeat = seat;

        // Check if an NPC is following
        if (IsNPCFollowing())
        {
            // Show choice (for now using Debug.Log, replace with UI later)
            showingSeatOptions = true;
            Debug.Log("Seat Options:");
            Debug.Log("1. Sit yourself");
            Debug.Log("2. Offer seat to NPC");
            Debug.Log("Press 1 to sit yourself, Press 2 to offer to NPC");
        }
        else
        {
            // No NPC following, just sit yourself
            OfferSeatToPlayer(selectedSeat);
        }
    }

    /// <summary>
    /// Stands the player up if they are currently sitting on any registered
    /// seat. Returns true if a stand-up was triggered.
    /// </summary>
    public bool TryStandPlayer()
    {
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
            return false;

        foreach (SitInteraction seat in activeSeats)
        {
            if (seat != null && seat.IsCharacterSeated(player))
            {
                seat.TryStand(player);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Attempts to make the player sit in the specified seat
    /// </summary>
    public void OfferSeatToPlayer(SitInteraction seat)
    {
        if (player != null && seat.TrySit(player))
        {
            Debug.Log($"Player sat on seat (Total occupied: {seat.OccupiedCount}/{seat.TotalSeats})");
        }
    }

    /// <summary>
    /// Attempts to make the NPC sit in the specified seat.
    /// Uses the serialized npc reference, or auto-detects whichever NPC is
    /// currently following the player.
    /// </summary>
    public void OfferSeatToNPC(SitInteraction seat)
    {
        GameObject target = npc != null ? npc : FindFollowingNPC();

        if (target != null && seat.TrySit(target))
        {
            // NPC is seated — it must stop following the player. Clear the
            // NPC facade's wantsToFollow flag (otherwise it re-follows next
            // frame) and transition the storyline controller out of
            // FollowingPlayer so NPCFollow and the obstacle coroutine stop.
            target.GetComponent<NPC>()?.StopFollowingPlayer();
            target.GetComponent<NPCStorylineController>()?.StopFollowingPlayer();
            target.GetComponent<NPCFollow>()?.StopFollowing();

            Debug.Log($"NPC sat on seat (Total occupied: {seat.OccupiedCount}/{seat.TotalSeats})");
        }
    }

    /// <summary>
    /// Finds the NPC currently following the player (nearest one if several).
    /// Returns null when no NPCFollow is actively following.
    /// </summary>
    private GameObject FindFollowingNPC()
    {
        Vector3 origin = player != null
            ? player.transform.position
            : transform.position;

        GameObject closest = null;
        float closestDistance = Mathf.Infinity;

        foreach (NPCFollow follow in FindObjectsByType<NPCFollow>(FindObjectsSortMode.None))
        {
            if (!follow.IsFollowing)
                continue;

            float distance = Vector3.Distance(origin, follow.transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = follow.gameObject;
            }
        }

        return closest;
    }

    /// <summary>
    /// Makes the NPC start following the player
    /// Adds NPCFollow component if not present
    /// </summary>
    public void MakeNPCFollowPlayer()
    {
        if (npc != null)
        {
            NPCFollow npcFollow = npc.GetComponent<NPCFollow>();
            if (npcFollow == null)
            {
                npcFollow = npc.AddComponent<NPCFollow>();
            }

            npcFollow.StartFollowing(player.transform);
            Debug.Log("NPC is now following the player");
        }
    }

    /// <summary>
    /// Makes the NPC stop following the player
    /// </summary>
    public void StopNPCFollowing()
    {
        if (npc != null)
        {
            NPCFollow npcFollow = npc.GetComponent<NPCFollow>();
            if (npcFollow != null)
            {
                npcFollow.StopFollowing();
                Debug.Log("NPC stopped following");
            }
        }
    }

    /// <summary>
    /// Checks if an NPC is currently following the player
    /// </summary>
    private bool IsNPCFollowing()
    {
        if (npc != null)
        {
            NPCFollow npcFollow = npc.GetComponent<NPCFollow>();
            if (npcFollow != null && npcFollow.IsFollowing)
            {
                return true;
            }
        }

        // Fall back to auto-detecting any follower when no npc is assigned
        return FindFollowingNPC() != null;
    }

    /// <summary>
    /// Toggles NPC follow state (debug function)
    /// </summary>
    public void ToggleNPCFollow()
    {
        if (npc == null)
        {
            Debug.LogWarning("SeatManager: no NPC assigned — assign the 'npc' field to use the follow toggle.", this);
            return;
        }

        // Safety check: make sure NPC is not the same as player
        if (npc == player)
        {
            Debug.LogError("NPC reference is the same as Player! This will cause issues. Please assign the correct NPC GameObject.");
            return;
        }

        NPCFollow npcFollow = npc.GetComponent<NPCFollow>();
        if (npcFollow == null)
        {
            // NPC doesn't have follow component, add it and start following
            npcFollow = npc.AddComponent<NPCFollow>();
            npcFollow.StartFollowing(player.transform);
            Debug.Log($"NPC '{npc.name}' started following '{player.name}' (added component)");
        }
        else
        {
            // Toggle follow state
            if (npcFollow.IsFollowing)
            {
                npcFollow.StopFollowing();
                Debug.Log($"NPC '{npc.name}' stopped following");
            }
            else
            {
                npcFollow.StartFollowing(player.transform);
                Debug.Log($"NPC '{npc.name}' started following '{player.name}'");
            }
        }
    }
}
