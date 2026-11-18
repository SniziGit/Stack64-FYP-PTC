using UnityEngine;
using System;

/// <summary>
/// Makes an object grabbable via mouse drag.
/// Simple direct positioning without complex physics.
///
/// Events are provided for integration with game logic (e.g., drop zones, scoring).
/// </summary>
public class GrabbableObject : MonoBehaviour
{
    [Header("Drag Settings")]
    [Tooltip("Z-axis offset for grabbed object (controls distance from camera)")]
    [SerializeField] private float grabOffsetZ = 1.3f;

    [Tooltip("Minimum Y position when dragging")]
    [SerializeField] private float minY = 0.4f;

    [Tooltip("Maximum Y position when dragging")]
    [SerializeField] private float maxY = 2.05f;

    [Tooltip("Minimum X position when dragging")]
    [SerializeField] private float minX = 1.70f;

    [Tooltip("Maximum X position when dragging")]
    [SerializeField] private float maxX = 16.0f;

    [Header("Physics Settings")]
    [Tooltip("Whether to disable NavMeshAgent when grabbed")]
    [SerializeField] private bool disableNavMeshOnGrab = true;

    [Tooltip("Whether to make Rigidbody kinematic when grabbed")]
    [SerializeField] private bool makeKinematicOnGrab = true;

    // Internal state
    private bool isGrabbed;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private UnityEngine.AI.NavMeshAgent navMeshAgent;
    private Rigidbody objectRigidbody;

    // Events for game logic integration
    public event Action OnGrabbed;
    public event Action OnReleased;
    public event Action<Vector3> OnDropped;

    /// <summary>
    /// Whether the object is currently being grabbed
    /// </summary>
    public bool IsGrabbed => isGrabbed;

    private void Awake()
    {
        // Cache components
        navMeshAgent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        objectRigidbody = GetComponent<Rigidbody>();

        // Store original transform for potential reset
        originalPosition = transform.position;
        originalRotation = transform.rotation;
    }

    private void Update()
    {
        if (isGrabbed && Input.GetMouseButton(0))
        {
            UpdateDragPosition();
        }
        else if (isGrabbed && !Input.GetMouseButton(0))
        {
            Release();
        }
    }

    /// <summary>
    /// Attempt to grab the object
    /// Returns true if successful, false if already grabbed
    /// </summary>
    public bool TryGrab()
    {
        if (isGrabbed)
            return false;

        Grab();
        return true;
    }

    /// <summary>
    /// Grabs the object
    /// </summary>
    private void Grab()
    {
        isGrabbed = true;

        // Disable NavMeshAgent navigation
        if (disableNavMeshOnGrab && navMeshAgent != null)
        {
            navMeshAgent.enabled = false;
        }

        // Make Rigidbody kinematic for direct control
        if (makeKinematicOnGrab && objectRigidbody != null)
        {
            objectRigidbody.isKinematic = true;
        }

        // Fire event
        OnGrabbed?.Invoke();
    }

    /// <summary>
    /// Updates the object position based on mouse raycast
    /// Clamps position to defined bounds
    /// </summary>
    private void UpdateDragPosition()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            Vector3 newPos = hit.point;

            // Apply grab offset (distance from camera) based on hit point's Z
            newPos.z = hit.point.z + grabOffsetZ;

            // Clamp to defined bounds
            newPos.y = Mathf.Clamp(newPos.y, minY, maxY);
            newPos.x = Mathf.Clamp(newPos.x, minX, maxX);

            // Move this object (which should be the pivot)
            transform.position = newPos;
        }
    }

    /// <summary>
    /// Releases the object
    /// </summary>
    private void Release()
    {
        if (!isGrabbed)
            return;

        isGrabbed = false;

        // Restore Rigidbody physics
        if (objectRigidbody != null)
        {
            objectRigidbody.isKinematic = false;
            objectRigidbody.constraints = RigidbodyConstraints.FreezeRotation;
            transform.rotation = Quaternion.Euler(0, 0, 0);
        }

        // Fire event with drop position
        OnDropped?.Invoke(transform.position);
        OnReleased?.Invoke();
    }

    /// <summary>
    /// Manually release the object (useful for external triggers)
    /// </summary>
    public void ForceRelease()
    {
        if (isGrabbed)
        {
            Release();
        }
    }

    /// <summary>
    /// Restore object to original position and rotation
    /// Useful for resetting after minigame
    /// </summary>
    public void ResetToOriginalTransform()
    {
        transform.position = originalPosition;
        transform.rotation = originalRotation;
    }

    /// <summary>
    /// Re-enable NavMeshAgent after release
    /// Call this when you want the object to resume navigation
    /// </summary>
    public void ReenableNavigation()
    {
        if (navMeshAgent != null)
        {
            navMeshAgent.enabled = true;
        }

        if (objectRigidbody != null)
        {
            objectRigidbody.isKinematic = false;
        }
    }
}
