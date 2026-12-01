using UnityEngine;
using System;
using System.Collections.Generic;
using TypewriterDialoguePackage.VisualEditor;

/// <summary>
/// Central proximity scanner attached to the player. Uses Physics.OverlapSphere
/// with a configurable radius and LayerMask (same detection pattern as
/// SeatManager), tracks which colliders are in range, and exposes the closest
/// one. Other systems (DialogueNPCTrigger, SeatManager) query this instead of
/// keeping their own radius/trigger logic.
/// </summary>
public class PlayerProximityScanner : MonoBehaviour
{
    /// <summary>Singleton instance — there should only be one scanner (on the player)</summary>
    public static PlayerProximityScanner Instance { get; private set; }

    [Header("Detection")]
    [Tooltip("Radius around the player to scan for targets")]
    [SerializeField] private float detectionRadius = 5f;

    [Tooltip("Layers to scan for interactable targets")]
    [SerializeField] private LayerMask targetLayers;

    [Tooltip("Seconds between scans (0 = every frame)")]
    [SerializeField] private float scanInterval = 0.1f;

    [Header("Interaction Popup")]
    [Tooltip("Single world-space popup shown above the closest interactable target")]
    [SerializeField] private GameObject interactionPopup;

    [Tooltip("Height offset above the interactable target")]
    [SerializeField] private Vector3 interactionPopupOffset = new Vector3(0f, 2f, 0f);

    private readonly HashSet<Collider> targetsInRange = new HashSet<Collider>();
    private float scanTimer;
    private Player player;

    /// <summary>All colliders currently inside the detection radius</summary>
    public IReadOnlyCollection<Collider> TargetsInRange => targetsInRange;

    /// <summary>The closest collider in range, or null</summary>
    public Collider ClosestTarget { get; private set; }

    /// <summary>Fired when the closest target changes (null when none in range)</summary>
    public event Action<Collider> OnClosestChanged;

    public float DetectionRadius => detectionRadius;

    private void Awake()
    {
        player = GetComponent<Player>();

        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Debug.LogWarning($"Multiple PlayerProximityScanner instances found. Extra one on '{gameObject.name}' will be ignored.", this);
            enabled = false;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void OnEnable()
    {
        Scan();
    }

    private void Update()
    {
        scanTimer += Time.deltaTime;
        if (scanTimer >= scanInterval)
        {
            scanTimer = 0f;
            Scan();
        }
    }

    /// <summary>
    /// Positions the shared interaction popup above the closest interactable
    /// (NPC dialogue trigger or seat), using the same distance rules as
    /// PlayerInteractionManager. Hidden while the player can't interact.
    /// </summary>
    private void LateUpdate()
    {
        if (interactionPopup == null)
            return;

        Vector3 popupPosition;
        bool hasTarget = TryGetPopupTarget(out popupPosition);
        bool canInteract = hasTarget
            && (player == null || player.canMove)
            && !DialogueGraphRunner.AnyDialogueRunning;

        if (canInteract)
        {
            interactionPopup.transform.position = popupPosition;
            interactionPopup.SetActive(true);
        }
        else if (interactionPopup.activeSelf)
        {
            interactionPopup.SetActive(false);
        }
    }

    /// <summary>
    /// Resolves which interactable the popup should hover over and where.
    /// Mirrors PlayerInteractionManager's NPC-vs-seat distance comparison.
    /// </summary>
    private bool TryGetPopupTarget(out Vector3 position)
    {
        position = default;

        Vector3 playerPosition = transform.position;

        DialogueNPCTrigger npc = GetClosest<DialogueNPCTrigger>();
        SitInteraction seat = GetClosest<SitInteraction>();

        float npcDistance = npc != null
            ? HorizontalDistance(playerPosition, npc.transform.position)
            : Mathf.Infinity;

        float seatDistance = seat != null
            ? HorizontalDistance(playerPosition, seat.GetInteractionPoint(playerPosition))
            : Mathf.Infinity;

        // Seat wins when nearer — same rule as the interaction dispatcher
        if (seatDistance < npcDistance && seat != null)
        {
            position = seat.GetInteractionPoint(playerPosition) + interactionPopupOffset;
            return true;
        }

        if (npc != null)
        {
            // Respect the follow-vs-seat suppression rule
            PlayerInteractionManager manager = PlayerInteractionManager.Instance;
            if (manager != null && manager.IsNPCInteractionBlocked(npc.transform))
                return false;

            // Respect the NPC's interactable flag
            if (!npc.IsInteractable)
                return false;

            position = npc.transform.position + interactionPopupOffset;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Runs Physics.OverlapSphere around the player and rebuilds the target list.
    /// Colliders belonging to the player itself are ignored.
    /// </summary>
    private void Scan()
    {
        Collider previousClosest = ClosestTarget;
        targetsInRange.Clear();

        Collider[] hits = Physics.OverlapSphere(transform.position, detectionRadius, targetLayers);

        foreach (Collider hit in hits)
        {
            if (hit == null || hit.transform.IsChildOf(transform))
                continue;

            targetsInRange.Add(hit);
        }

        ClosestTarget = GetClosestCollider(targetsInRange);

        if (ClosestTarget != previousClosest)
            OnClosestChanged?.Invoke(ClosestTarget);
    }

    private Collider GetClosestCollider(IEnumerable<Collider> colliders)
    {
        Collider closest = null;
        float closestDistance = Mathf.Infinity;

        foreach (Collider collider in colliders)
        {
            // Measure to the collider's position, not its bounds — interactable
            // colliders are often huge trigger volumes, which would make
            // bounds-distance ~0 and always win "closest".
            float distance = HorizontalDistance(
                transform.position,
                collider.transform.position);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = collider;
            }
        }

        return closest;
    }

    /// <summary>Whether the given collider is currently inside the radius</summary>
    public bool IsInRange(Collider collider)
    {
        return collider != null && targetsInRange.Contains(collider);
    }

    /// <summary>Whether the given collider is the closest target in range</summary>
    public bool IsClosest(Collider collider)
    {
        return collider != null && ClosestTarget == collider;
    }

    /// <summary>
    /// Whether any collider under the given transform is the closest target.
    /// Use this when a target may have multiple colliders.
    /// </summary>
    public bool IsClosestTargetOf(Transform target)
    {
        if (ClosestTarget == null || target == null)
            return false;

        Transform closest = ClosestTarget.transform;
        return closest == target || closest.IsChildOf(target);
    }

    /// <summary>Whether any collider under the given transform is in range</summary>
    public bool IsInRangeOf(Transform target)
    {
        if (target == null)
            return false;

        foreach (Collider collider in targetsInRange)
        {
            if (collider.transform == target || collider.transform.IsChildOf(target))
                return true;
        }

        return false;
    }

    /// <summary>Returns the closest in-range collider that has component T (or a parent with T)</summary>
    public T GetClosest<T>() where T : Component
    {
        T closest = null;
        float closestDistance = Mathf.Infinity;
        HashSet<T> seen = new HashSet<T>();

        foreach (Collider collider in targetsInRange)
        {
            T component = collider.GetComponentInParent<T>();
            if (component == null || seen.Contains(component))
                continue;

            seen.Add(component);

            float distance = HorizontalDistance(
                transform.position,
                collider.transform.position);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = component;
            }
        }

        return closest;
    }

    /// <summary>Returns all distinct in-range components of type T</summary>
    public List<T> GetAll<T>() where T : Component
    {
        List<T> results = new List<T>();
        HashSet<T> seen = new HashSet<T>();

        foreach (Collider collider in targetsInRange)
        {
            T component = collider.GetComponentInParent<T>();
            if (component != null && seen.Add(component))
                results.Add(component);
        }

        return results;
    }

    /// <summary>XZ-plane distance — pivot heights shouldn't affect prioritisation</summary>
    private static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>
    /// Forces an immediate scan of the area around the player.
    /// Call this after changing collider states (e.g., after scene transitions).
    /// </summary>
    public void ForceScan()
    {
        scanTimer = scanInterval; // Reset timer to ensure immediate scan
        Scan();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}
