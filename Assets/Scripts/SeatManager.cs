using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Storyline;

/// <summary>
/// Registry and occupancy tracker for seats. SitInteraction benches register
/// themselves here; SeatManager flattens every seatPositions entry into Seat
/// records so it can answer which individual seat is free or occupied.
/// Proximity detection and interaction dispatch are handled by
/// PlayerProximityScanner / PlayerInteractionManager.
/// </summary>
public class SeatManager : MonoBehaviour
{
    /// <summary>Singleton instance — benches register themselves here</summary>
    public static SeatManager Instance { get; private set; }

    /// <summary>
    /// A single sit spot on a bench. Occupancy is owned by SeatManager; the
    /// SitInteraction bench only performs the hop animation.
    /// </summary>
    public class Seat
    {
        public SitInteraction Bench { get; }
        public int SeatIndex { get; }
        public Transform Position { get; }
        public GameObject Occupant { get; internal set; }

        public bool IsOccupied => Occupant != null;

        internal Seat(SitInteraction bench, int seatIndex, Transform position)
        {
            Bench = bench;
            SeatIndex = seatIndex;
            Position = position;
        }
    }

    [Header("References")]
    [Tooltip("Player GameObject")]
    [SerializeField] private GameObject player;

    [Tooltip("NPC GameObject (companion)")]
    [SerializeField] private GameObject npc;

    [Tooltip("Key to toggle NPC follow (debug)")]
    [SerializeField] private KeyCode toggleFollowKey = KeyCode.Q;

    [Tooltip("Child GameObject (unused currently, kept for future)")]
    [SerializeField] private GameObject Child;

    // Registry of all live bench-level SitInteraction components
    private readonly List<SitInteraction> activeBenches = new List<SitInteraction>();

    // Flattened registry of every individual seat position
    private readonly List<Seat> seats = new List<Seat>();

    /// <summary>All currently active bench-level SitInteraction components</summary>
    public IReadOnlyList<SitInteraction> ActiveBenches => activeBenches;

    /// <summary>Legacy alias for ActiveBenches</summary>
    public IReadOnlyList<SitInteraction> ActiveSeats => activeBenches;

    /// <summary>Every registered seat position across all benches</summary>
    public IReadOnlyList<Seat> Seats => seats;

    /// <summary>Benches that currently have at least one occupant</summary>
    public IEnumerable<SitInteraction> OccupiedBenches =>
        activeBenches.Where(bench => bench != null && bench.OccupiedCount > 0);

    /// <summary>Individual seats that are currently occupied</summary>
    public IEnumerable<Seat> OccupiedSeatPositions =>
        seats.Where(seat => seat.IsOccupied);

    public int TotalSeatCount => seats.Count;

    public int OccupiedSeatCount => seats.Count(seat => seat.IsOccupied);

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
        SitInteraction bench = GetBenchRoot(seat);
        if (bench == null)
            return;

        if (!activeBenches.Contains(bench))
            activeBenches.Add(bench);

        AddSeatPositions(bench);
    }

    internal void UnregisterSeat(SitInteraction seat)
    {
        // Only bench-level scripts own registrations; seat markers never did.
        if (seat == null || seat.BenchRoot != seat)
            return;

        seats.RemoveAll(seatPosition => seatPosition.Bench == seat);
        activeBenches.Remove(seat);
    }

    private void AddSeatPositions(SitInteraction bench)
    {
        for (int i = 0; i < bench.TotalSeats; i++)
        {
            if (seats.Any(seat => seat.Bench == bench && seat.SeatIndex == i))
                continue;

            Transform position = bench.GetSeatPosition(i);
            if (position == null)
                continue;

            seats.Add(new Seat(bench, i, position));
        }
    }

    private static SitInteraction GetBenchRoot(SitInteraction seat)
    {
        return seat != null ? seat.BenchRoot : null;
    }

    private bool IsRegisteredBench(SitInteraction bench)
    {
        return bench != null && activeBenches.Contains(bench);
    }

    // ==================================================
    // INTERACTION (called by PlayerInteractionManager)
    // ==================================================

    /// <summary>
    /// Handles a seat interaction for the bench the dispatcher resolved as
    /// nearest. Shows the sit/offer choice when an NPC is following.
    /// </summary>
    public void TryInteract(SitInteraction seat)
    {
        SitInteraction bench = GetBenchRoot(seat);
        if (!IsRegisteredBench(bench))
            return;

        // Check if the bench has any free seat
        if (!HasAvailableSeat(bench))
        {
            Debug.Log($"Bench is fully occupied ({CountOccupiedSeats(bench)}/{bench.TotalSeats})");
            return;
        }

        selectedSeat = bench;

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

        Seat seat = seats.FirstOrDefault(seatPosition => seatPosition.Occupant == player);
        return seat != null && TryStand(seat);
    }

    /// <summary>
    /// Attempts to make the player sit on the specified bench.
    /// </summary>
    public void OfferSeatToPlayer(SitInteraction seat)
    {
        SitInteraction bench = GetBenchRoot(seat);

        if (player != null && TrySit(bench, player))
        {
            Debug.Log($"Player sat on seat (Occupied: {CountOccupiedSeats(bench)}/{bench.TotalSeats})");
        }
    }

    /// <summary>
    /// Attempts to make the NPC sit on the specified bench.
    /// Uses the serialized npc reference, or auto-detects whichever NPC is
    /// currently following the player.
    /// </summary>
    public void OfferSeatToNPC(SitInteraction seat)
    {
        SitInteraction bench = GetBenchRoot(seat);
        GameObject target = npc != null ? npc : FindFollowingNPC();

        if (target != null && TrySit(bench, target))
        {
            // NPC is seated — it must stop following the player. Clear the
            // NPC facade's wantsToFollow flag (otherwise it re-follows next
            // frame) and transition the storyline controller out of
            // FollowingPlayer so NPCFollow and the obstacle coroutine stop.
            target.GetComponent<NPC>()?.StopFollowingPlayer();
            target.GetComponent<NPCStorylineController>()?.StopFollowingPlayer();
            target.GetComponent<NPCFollow>()?.StopFollowing();

            Debug.Log($"NPC sat on seat (Occupied: {CountOccupiedSeats(bench)}/{bench.TotalSeats})");
        }
    }

    /// <summary>
    /// Whether the character already occupies any registered seat.
    /// </summary>
    public bool IsCharacterSeated(GameObject character)
    {
        return character != null && seats.Any(seat => seat.Occupant == character);
    }

    /// <summary>
    /// Sits the character on the nearest free seat of the given bench.
    /// </summary>
    public bool TrySit(SitInteraction seat, GameObject character)
    {
        SitInteraction bench = GetBenchRoot(seat);

        if (!IsRegisteredBench(bench) || character == null)
            return false;

        if (IsCharacterSeated(character))
        {
            Debug.Log("Character is already seated!");
            return false;
        }

        int seatIndex = FindNearestAvailableSeatIndex(bench, character.transform.position);
        return seatIndex >= 0 && TrySit(bench, seatIndex, character);
    }

    /// <summary>
    /// Sits the character on a specific seat index of the given bench.
    /// </summary>
    public bool TrySit(SitInteraction seat, int seatIndex, GameObject character)
    {
        SitInteraction bench = GetBenchRoot(seat);

        if (!IsRegisteredBench(bench) || character == null)
            return false;

        if (IsCharacterSeated(character))
            return false;

        Seat seatState = seats.FirstOrDefault(
            seatPosition => seatPosition.Bench == bench && seatPosition.SeatIndex == seatIndex);

        if (seatState == null || seatState.IsOccupied)
            return false;

        if (!bench.BeginSit(character, seatIndex))
            return false;

        seatState.Occupant = character;
        return true;
    }

    /// <summary>
    /// Stands up the character if they occupy a seat on the given bench.
    /// </summary>
    public bool TryStand(SitInteraction seat, GameObject character)
    {
        SitInteraction bench = GetBenchRoot(seat);

        if (!IsRegisteredBench(bench) || character == null)
            return false;

        Seat seatState = seats.FirstOrDefault(
            seatPosition => seatPosition.Bench == bench && seatPosition.Occupant == character);

        return seatState != null && TryStand(seatState);
    }

    /// <summary>
    /// Stands up the occupant of a specific registered seat.
    /// </summary>
    public bool TryStand(Seat seat)
    {
        if (seat == null || !seat.IsOccupied || seat.Bench == null || !seats.Contains(seat))
            return false;

        return seat.Bench.BeginStand(
            seat.SeatIndex,
            () => seat.Occupant = null);
    }

    /// <summary>
    /// Stands up the occupant of a specific bench seat index.
    /// </summary>
    public bool StandUp(SitInteraction seat, int seatIndex)
    {
        SitInteraction bench = GetBenchRoot(seat);

        Seat seatState = seats.FirstOrDefault(
            seatPosition => seatPosition.Bench == bench && seatPosition.SeatIndex == seatIndex);

        return seatState != null && TryStand(seatState);
    }

    /// <summary>
    /// Starts stand-up animations for every occupied seat.
    /// </summary>
    public void StandUpAll()
    {
        foreach (Seat seat in seats.Where(seatPosition => seatPosition.IsOccupied).ToList())
        {
            TryStand(seat);
        }
    }

    /// <summary>
    /// Disables every registered bench-level SitInteraction.
    /// </summary>
    public void DisableAllBenches()
    {
        foreach (SitInteraction bench in activeBenches.ToArray())
        {
            if (bench != null)
                bench.enabled = false;
        }
    }

    private bool HasAvailableSeat(SitInteraction bench)
    {
        if (seats.Any(seat => seat.Bench == bench))
            return seats.Any(seat => seat.Bench == bench && !seat.IsOccupied);

        return !bench.IsFullyOccupied;
    }

    private int CountOccupiedSeats(SitInteraction bench)
    {
        if (seats.Any(seat => seat.Bench == bench))
            return seats.Count(seat => seat.Bench == bench && seat.IsOccupied);

        return bench.OccupiedCount;
    }

    private int FindNearestAvailableSeatIndex(SitInteraction bench, Vector3 position)
    {
        int nearestSeatIndex = -1;
        float nearestDistance = Mathf.Infinity;

        foreach (Seat seat in seats)
        {
            if (seat.Bench != bench || seat.IsOccupied || seat.Position == null)
                continue;

            float distance = Vector3.Distance(position, seat.Position.position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestSeatIndex = seat.SeatIndex;
            }
        }

        return nearestSeatIndex;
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
