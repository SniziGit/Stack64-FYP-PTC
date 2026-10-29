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

    private void Update()
    {
        // Continuously detect nearby seats
        DetectNearbySeats();

        // Handle interaction key press
        if (Input.GetKeyDown(interactionKey))
        {
            HandleInteraction();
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
    /// Selects closest seat and attempts to sit player
    /// </summary>
    private void HandleInteraction()
    {
        if (nearbySeats.Count == 0)
            return;

        // Select closest seat (simple logic for now)
        selectedSeat = GetClosestSeat();

        if (selectedSeat == null)
            return;

        // Check if seat is occupied
        if (selectedSeat.IsOccupied)
        {
            Debug.Log("Seat is occupied by: " + selectedSeat.CurrentOccupant.name);
            return;
        }

        // Offer seat to player (could be expanded with UI for choice)
        OfferSeatToPlayer(selectedSeat);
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
    /// Visualizes detection radius in editor
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}
