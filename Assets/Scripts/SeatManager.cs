using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// SeatManager handles the logic for detecting nearby seats, offering seat choices to the player or NPC, and managing interactions with those seats.
/// </summary>
public class SeatManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject player;
    [SerializeField] private GameObject npc;
    [SerializeField] private KeyCode interactionKey = KeyCode.E;
    [SerializeField] private GameObject Child;

    [Header("Settings")]
    [SerializeField] private float detectionRadius = 3f;
    [SerializeField] private LayerMask seatLayer;

    private List<SitInteraction> nearbySeats = new List<SitInteraction>();
    private SitInteraction selectedSeat;

    private void Update()
    {
        DetectNearbySeats();

        if (Input.GetKeyDown(interactionKey))
        {
            HandleInteraction();
        }
    }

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

    private void HandleInteraction()
    {
        if (nearbySeats.Count == 0)
            return;

        // Simple logic: if only one seat, offer choice. If multiple, use closest.
        selectedSeat = GetClosestSeat();

        if (selectedSeat == null)
            return;

        if (selectedSeat.IsOccupied)
        {
            // Seat is occupied, maybe offer to swap or stand up
            Debug.Log("Seat is occupied by: " + selectedSeat.CurrentOccupant.name);
            return;
        }

        // Offer seat choice (this would be expanded with UI)
        // For now, default to player sitting
        OfferSeatToPlayer(selectedSeat);
    }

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

    public void OfferSeatToPlayer(SitInteraction seat)
    {
        if (player != null && seat.TrySit(player))
        {
            Debug.Log("Player sat on seat");
        }
    }

    public void OfferSeatToNPC(SitInteraction seat)
    {
        if (npc != null && seat.TrySit(npc))
        {
            Debug.Log("NPC sat on seat");
        }
    }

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

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}
