using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Storyline;
using NPC_Systems;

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
    /// Designer-controlled availability of an individual seat.
    ///  - Occupied:        reserved or currently occupied — never handed to an NPC.
    ///  - Vacant:          unoccupied and unavailable for NPC assignment (players may still use it).
    ///  - NPCAssignable:   available for NPCs to occupy (default for every seat).
    /// </summary>
    public enum SeatState
    {
        Occupied,
        Vacant,
        NPCAssignable
    }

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

        /// <summary>Designer-set availability (see <see cref="SeatManager.SeatState"/>).</summary>
        public SeatState State = SeatState.NPCAssignable;

        public bool IsOccupied => Occupant != null;

        /// <summary>Free and allowed to be taken by an NPC.</summary>
        public bool IsAvailableForNPC => !IsOccupied && State == SeatState.NPCAssignable;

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

    [Tooltip("Key to toggle NPC follow (debug)")]
    [SerializeField] private KeyCode toggleFollowKey = KeyCode.Q;

    // Registry of all live bench-level SitInteraction components
    private readonly List<SitInteraction> activeBenches = new List<SitInteraction>();

    // Flattened registry of every individual seat position
    private readonly List<Seat> seats = new List<Seat>();

    // NPCs currently following the player — maintained by NPCFollow itself
    private readonly HashSet<GameObject> followers = new HashSet<GameObject>();

    /// <summary>Every registered seat position across all benches</summary>
    public IReadOnlyList<Seat> Seats => seats;

    // Seat option selection state (sit yourself vs offer to NPC)
    private SitInteraction selectedSeat;
    private bool showingSeatOptions;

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

        if (Input.GetKeyDown(toggleFollowKey))
            ToggleNPCFollow();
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

        for (int i = 0; i < bench.TotalSeats; i++)
        {
            if (seats.Any(s => s.Bench == bench && s.SeatIndex == i))
                continue;

            Transform position = bench.GetSeatPosition(i);
            if (position != null)
                seats.Add(new Seat(bench, i, position));
        }
    }

    internal void UnregisterSeat(SitInteraction seat)
    {
        // Only bench-level scripts own registrations; seat markers never did.
        if (seat == null || seat.BenchRoot != seat)
            return;

        seats.RemoveAll(s => s.Bench == seat);
        activeBenches.Remove(seat);
    }

    private static SitInteraction GetBenchRoot(SitInteraction seat)
    {
        return seat != null ? seat.BenchRoot : null;
    }

    private bool IsRegisteredBench(SitInteraction bench)
    {
        return bench != null && activeBenches.Contains(bench);
    }

    private Seat FindSeat(SitInteraction bench, int seatIndex)
    {
        return seats.FirstOrDefault(s => s.Bench == bench && s.SeatIndex == seatIndex);
    }

    // ==================================================
    // SEAT STATE (NPC Level Director / seat management)
    // ==================================================

    /// <summary>Returns the designer-set state of a seat, or null if unknown.</summary>
    public SeatState? GetSeatState(SitInteraction bench, int seatIndex)
    {
        Seat seat = FindSeat(GetBenchRoot(bench), seatIndex);
        return seat?.State;
    }

    /// <summary>Sets the designer-set state of a seat (Occupied / Vacant / NPCAssignable).</summary>
    public void SetSeatState(SitInteraction bench, int seatIndex, SeatState state)
    {
        Seat seat = FindSeat(GetBenchRoot(bench), seatIndex);
        if (seat != null)
            seat.State = state;
    }

    /// <summary>Sets the designer-set state of a seat by its flattened Seat record.</summary>
    public void SetSeatState(Seat seat, SeatState state)
    {
        if (seat != null)
            seat.State = state;
    }

    /// <summary>Every seat that is free and allowed for NPC assignment.</summary>
    public IEnumerable<Seat> GetNPCAssignableSeats()
    {
        return seats.Where(s => s.IsAvailableForNPC);
    }

    /// <summary>The seat a character is currently sitting on, or null.</summary>
    public Seat GetSeatOf(GameObject character)
    {
        return character == null ? null : seats.FirstOrDefault(s => s.Occupant == character);
    }

    /// <summary>
    /// Stands up whichever character occupies the given seat (used when an NPC
    /// is reassigned away from a seat it is sitting in).
    /// </summary>
    public bool StandUpSeat(SitInteraction bench, int seatIndex)
    {
        return StandUp(bench, seatIndex);
    }

    private bool IsCharacterSeated(GameObject character)
    {
        return character != null && seats.Any(s => s.Occupant == character);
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
        if (!IsRegisteredBench(bench) || !bench.AllowPlayerSeating)
            return;

        // Check if the bench has any free seat
        if (!seats.Any(s => s.Bench == bench && !s.IsOccupied))
        {
            Debug.Log($"Bench is fully occupied ({seats.Count(s => s.Bench == bench && s.IsOccupied)}/{bench.TotalSeats})");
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

        Seat seat = seats.FirstOrDefault(s => s.Occupant == player);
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
            Debug.Log($"Player sat on seat (Occupied: {seats.Count(s => s.Bench == bench && s.IsOccupied)}/{bench.TotalSeats})");
        }
    }

    /// <summary>
    /// Attempts to make the nearest following NPC sit on the specified bench.
    /// </summary>
    public void OfferSeatToNPC(SitInteraction seat)
    {
        SitInteraction bench = GetBenchRoot(seat);
        GameObject target = FindFollowingNPC();

        if (target != null && TrySit(bench, target))
        {
            // NPC is seated — it must stop following the player. Clear the
            // NPC facade's wantsToFollow flag (otherwise it re-follows next
            // frame) and transition the storyline controller out of
            // FollowingPlayer so NPCFollow and the obstacle coroutine stop.
            target.GetComponent<NPC>()?.StopFollowingPlayer();
            target.GetComponent<NPCStorylineController>()?.StopFollowingPlayer();
            target.GetComponent<NPCFollow>()?.StopFollowing();

            Debug.Log($"NPC sat on seat (Occupied: {seats.Count(s => s.Bench == bench && s.IsOccupied)}/{bench.TotalSeats})");
        }
    }

    // ==================================================
    // SIT / STAND
    // ==================================================

    /// <summary>
    /// Sits the character on the nearest free seat of the given bench.
    /// </summary>
    public bool TrySit(SitInteraction seat, GameObject character)
    {
        SitInteraction bench = GetBenchRoot(seat);

        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player");

        if (!IsRegisteredBench(bench) || character == null || IsCharacterSeated(character) ||
            (character == player && !bench.AllowPlayerSeating))
            return false;

        int seatIndex = FindNearestAvailableSeatIndex(bench, character.transform.position);
        return seatIndex >= 0 && TrySit(bench, seatIndex, character);
    }

    /// <summary>
    /// Sits the character on the nearest seat of the given bench that is free
    /// AND marked <see cref="SeatState.NPCAssignable"/>. Used by NPC assignment;
    /// player seating keeps using <see cref="TrySit(SitInteraction, GameObject)"/>.
    /// </summary>
    public bool TrySitNPC(SitInteraction seat, GameObject character)
    {
        SitInteraction bench = GetBenchRoot(seat);

        if (!IsRegisteredBench(bench) || character == null || IsCharacterSeated(character))
            return false;

        Seat best = null;
        float bestDistance = Mathf.Infinity;

        foreach (Seat s in seats)
        {
            if (s.Bench != bench || !s.IsAvailableForNPC || s.Position == null)
                continue;

            float distance = Vector3.Distance(character.transform.position, s.Position.position);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = s;
            }
        }

        return best != null && TrySit(bench, best.SeatIndex, character);
    }

    /// <summary>
    /// Sits the character on a specific seat index of the given bench.
    /// </summary>
    public bool TrySit(SitInteraction seat, int seatIndex, GameObject character)
    {
        SitInteraction bench = GetBenchRoot(seat);

        if (!IsRegisteredBench(bench) || character == null || IsCharacterSeated(character))
            return false;

        Seat seatState = FindSeat(bench, seatIndex);

        // NPCs may only take seats explicitly marked assignable; players are unaffected.
        if (seatState == null || seatState.IsOccupied ||
            (character.GetComponent<NonPC>() != null && seatState.State != SeatState.NPCAssignable))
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

        Seat seatState = seats.FirstOrDefault(s => s.Bench == bench && s.Occupant == character);
        return seatState != null && TryStand(seatState);
    }

    /// <summary>
    /// Stands up the occupant of a specific registered seat.
    /// </summary>
    private bool TryStand(Seat seat)
    {
        if (seat == null || !seat.IsOccupied || seat.Bench == null || !seats.Contains(seat))
            return false;

        return seat.Bench.BeginStand(
            seat.SeatIndex,
            seat.Occupant,
            () => seat.Occupant = null);
    }

    /// <summary>
    /// Stands up the occupant of a specific bench seat index.
    /// </summary>
    public bool StandUp(SitInteraction seat, int seatIndex)
    {
        Seat seatState = FindSeat(GetBenchRoot(seat), seatIndex);
        return seatState != null && TryStand(seatState);
    }

    /// <summary>
    /// Starts stand-up animations for every occupied seat.
    /// </summary>
    public void StandUpAll()
    {
        foreach (Seat seat in seats.Where(s => s.IsOccupied).ToList())
            TryStand(seat);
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

    // ==================================================
    // NPC FOLLOW REGISTRY (called by NPCFollow)
    // ==================================================

    internal void RegisterFollower(GameObject follower)
    {
        if (follower != null)
            followers.Add(follower);
    }

    internal void UnregisterFollower(GameObject follower)
    {
        followers.Remove(follower);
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

        foreach (GameObject follower in followers)
        {
            if (follower == null)
                continue;

            float distance = Vector3.Distance(origin, follower.transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = follower;
            }
        }

        return closest;
    }

    /// <summary>
    /// Checks if any NPC is currently following the player
    /// </summary>
    private bool IsNPCFollowing()
    {
        return followers.Any(follower => follower != null);
    }

    /// <summary>
    /// Toggles follow state on the NPC nearest to the player (debug function)
    /// </summary>
    public void ToggleNPCFollow()
    {
        if (player == null)
        {
            Debug.LogWarning("SeatManager: no player assigned — assign the 'player' field to use the follow toggle.", this);
            return;
        }

        // Pick the NPCFollow nearest to the player
        NPCFollow nearest = null;
        float nearestDistance = Mathf.Infinity;

        foreach (NPCFollow follow in FindObjectsByType<NPCFollow>(FindObjectsSortMode.None))
        {
            float distance = Vector3.Distance(player.transform.position, follow.transform.position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = follow;
            }
        }

        if (nearest == null)
        {
            Debug.LogWarning("SeatManager: no NPCFollow component found in scene.", this);
            return;
        }

        if (nearest.IsFollowing)
        {
            nearest.StopFollowing();
            Debug.Log($"NPC '{nearest.name}' stopped following");
        }
        else
        {
            nearest.StartFollowing(player.transform);
            Debug.Log($"NPC '{nearest.name}' started following '{player.name}'");
        }
    }

    // ==================================================
    // GIZMOS — colour-code each seat by its assignable state
    // ==================================================

    private void OnDrawGizmos()
    {
        if (!Application.isPlaying || seats == null)
            return;

        foreach (Seat seat in seats)
        {
            if (seat?.Position == null)
                continue;

            Gizmos.color = seat.State switch
            {
                SeatState.Occupied => new Color(1f, 0.3f, 0.3f, 0.9f),
                SeatState.Vacant => new Color(0.6f, 0.6f, 0.6f, 0.5f),
                _ => new Color(0.3f, 1f, 0.5f, 0.8f),
            };

            Gizmos.DrawSphere(seat.Position.position + Vector3.up * 0.15f, 0.12f);
        }
    }
}
