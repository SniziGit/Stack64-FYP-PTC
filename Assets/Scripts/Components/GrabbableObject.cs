using UnityEngine;
using System;

/// <summary>
/// Makes an object grabbable via mouse drag with physics-based interaction.
/// Uses ConfigurableJoint for realistic drag behavior with constraints.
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

    [Tooltip("Whether to make Rigidbody non-kinematic when grabbed")]
    [SerializeField] private bool enablePhysicsOnGrab = true;

    // Internal state
    private ConfigurableJoint grabJoint;
    private Rigidbody grabPivotBody;
    private GameObject grabPivot;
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
    /// Grabs the object and sets up physics joint
    /// </summary>
    private void Grab()
    {
        isGrabbed = true;

        // Disable NavMeshAgent navigation
        if (disableNavMeshOnGrab && navMeshAgent != null)
        {
            navMeshAgent.enabled = false;
        }

        // Enable physics
        if (enablePhysicsOnGrab && objectRigidbody != null)
        {
            objectRigidbody.isKinematic = false;
            objectRigidbody.constraints = RigidbodyConstraints.None;
        }

        // Create ConfigurableJoint for drag physics
        SetupGrabJoint();

        // Fire event
        OnGrabbed?.Invoke();
    }

    /// <summary>
    /// Sets up the ConfigurableJoint for realistic drag behavior
    /// Creates a pivot point that follows the mouse
    /// </summary>
    private void SetupGrabJoint()
    {
        grabJoint = gameObject.AddComponent<ConfigurableJoint>();
        grabJoint.autoConfigureConnectedAnchor = false;
        grabJoint.connectedAnchor = Vector3.zero;

        // Lock linear motion (controlled by pivot position)
        grabJoint.xMotion = ConfigurableJointMotion.Locked;
        grabJoint.yMotion = ConfigurableJointMotion.Locked;
        grabJoint.zMotion = ConfigurableJointMotion.Locked;

        // Allow only Z-axis rotation (for 2D feel)
        grabJoint.angularXMotion = ConfigurableJointMotion.Locked;
        grabJoint.angularYMotion = ConfigurableJointMotion.Locked;
        grabJoint.angularZMotion = ConfigurableJointMotion.Free;

        // Create pivot GameObject that will follow mouse
        grabPivot = new GameObject($"{name}_GrabPivot");

        // Position pivot at top of object's collider for natural grab point
        BoxCollider objectCollider = GetComponent<BoxCollider>();
        if (objectCollider != null)
        {
            Vector3 topEdgeLocal = objectCollider.center + Vector3.up * (objectCollider.size.y / 2f);
            grabPivot.transform.position = transform.TransformPoint(topEdgeLocal);
        }
        else
        {
            grabPivot.transform.position = transform.position;
        }

        // Add kinematic Rigidbody to pivot
        grabPivotBody = grabPivot.AddComponent<Rigidbody>();
        grabPivotBody.isKinematic = true;

        // Connect joint to pivot
        grabJoint.connectedBody = grabPivotBody;
    }

    /// <summary>
    /// Updates the pivot position based on mouse raycast
    /// Clamps position to defined bounds
    /// </summary>
    private void UpdateDragPosition()
    {
        if (grabPivot == null)
            return;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            Vector3 newPos = hit.point;

            // Apply grab offset (distance from camera)
            newPos.z = grabOffsetZ;

            // Clamp to defined bounds
            newPos.y = Mathf.Clamp(newPos.y, minY, maxY);
            newPos.x = Mathf.Clamp(newPos.x, minX, maxX);

            // Move pivot (object follows via joint)
            grabPivot.transform.position = newPos;
        }
    }

    /// <summary>
    /// Releases the object and cleans up physics
    /// </summary>
    private void Release()
    {
        if (!isGrabbed)
            return;

        isGrabbed = false;

        // Freeze rotation for stable drop
        if (objectRigidbody != null)
        {
            objectRigidbody.constraints = RigidbodyConstraints.FreezeRotation;
            transform.rotation = Quaternion.Euler(0, 0, 0);
        }

        // Clean up joint and pivot
        if (grabJoint != null)
        {
            if (grabJoint.connectedBody != null)
            {
                Destroy(grabJoint.connectedBody.gameObject);
            }
            Destroy(grabJoint);
            grabJoint = null;
        }

        grabPivot = null;
        grabPivotBody = null;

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

    private void OnDestroy()
    {
        // Clean up pivot if destroyed while grabbed
        if (grabPivot != null)
        {
            Destroy(grabPivot);
        }
    }
}
