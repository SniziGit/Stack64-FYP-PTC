using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages seat detection and interaction for player and NPCs.
/// Detects nearby seats within a radius and handles sit/stand interactions.
/// Can make NPCs follow the player or stop following.
/// </summary>
public class SeatManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Player GameObject")]
    [SerializeField] private GameObject player;

    [Tooltip("NPC GameObject (companion)")]
    [SerializeField] private GameObject npc;

    [Tooltip("Key to press for seat interaction")]
    [SerializeField] private KeyCode interactionKey = KeyCode.E;

    [Tooltip("Key to toggle NPC follow (debug)")]
    [SerializeField] private KeyCode toggleFollowKey = KeyCode.Q;

    [Tooltip("Child GameObject (unused currently, kept for future)")]
    [SerializeField] private GameObject Child;

    [Header("Settings")]
    [Tooltip("Radius to detect nearby seats")]
    [SerializeField] private float detectionRadius = 3f;

    [Tooltip("Layer mask for seat detection")]
    [SerializeField] private LayerMask seatLayer;

    // Internal state
    private List<SitInteraction> nearbySeats = new List<SitInteraction>();
    private SitInteraction selectedSeat;
    private bool showingSeatOptions = false;

    private void Update()
    {
        // Continuously detect nearby seats
        DetectNearbySeats();

        // Handle interaction key press
        if (Input.GetKeyDown(interactionKey))
        {
            HandleInteraction();
        }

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

    /// <summary>
    /// Detects all seats within detection radius
    /// Populates nearbySeats list with SitInteraction components
    /// </summary>
    private void DetectNearbySeats()
    {
        nearbySeats.Clear();
        Collider[] hits = Physics.OverlapSphere(transform.position, detectionRadius, seatLayer);

        foreach (Collider hit in hits)
        {
            SitInteraction seat = hit.GetComponent<SitInteraction>();
            if (seat != null)
            {
                nearbySeats.Add(seat);
            }
        }
    }

    /// <summary>
    /// Handles seat interaction when key is pressed
    /// Shows choice between sitting yourself or offering to NPC if NPC is following
    /// </summary>
    private void HandleInteraction()
    {
        if (nearbySeats.Count == 0)
            return;

        // Select closest seat
        selectedSeat = GetClosestSeat();

        if (selectedSeat == null)
            return;

        // Check if seat is occupied
        if (selectedSeat.IsOccupied)
        {
            Debug.Log("Seat is occupied by: " + selectedSeat.CurrentOccupant.name);
            return;
        }

        // Check if NPC is following
        bool npcIsFollowing = IsNPCFollowing();

        if (npcIsFollowing)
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
    /// Finds the closest seat from nearbySeats list
    /// </summary>
    private SitInteraction GetClosestSeat()
    {
        SitInteraction closest = null;
        float closestDistance = Mathf.Infinity;

        foreach (SitInteraction seat in nearbySeats)
        {
            float distance = Vector3.Distance(transform.position, seat.transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = seat;
            }
        }

        return closest;
    }

    /// <summary>
    /// Attempts to make the player sit in the specified seat
    /// </summary>
    public void OfferSeatToPlayer(SitInteraction seat)
    {
        if (player != null && seat.TrySit(player))
        {
            Debug.Log("Player sat on seat");
        }
    }

    /// <summary>
    /// Attempts to make the NPC sit in the specified seat
    /// </summary>
    public void OfferSeatToNPC(SitInteraction seat)
    {
        if (npc != null && seat.TrySit(npc))
        {
            Debug.Log("NPC sat on seat");
        }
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
    /// Checks if the NPC is currently following the player
    /// </summary>
    private bool IsNPCFollowing()
    {
        if (npc == null)
            return false;

        NPCFollow npcFollow = npc.GetComponent<NPCFollow>();
        if (npcFollow != null)
        {
            return npcFollow.IsFollowing;
        }

        return false;
    }

    /// <summary>
    /// Toggles NPC follow state (debug function)
    /// </summary>
    private void ToggleNPCFollow()
    {
        if (npc == null)
        {
            Debug.LogWarning("No NPC assigned to toggle follow");
            return;
        }

        if (player == null)
        {
            Debug.LogWarning("No player assigned for NPC to follow");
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

    /// <summary>
    /// Visualizes detection radius in editor
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}
