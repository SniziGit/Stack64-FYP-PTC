using UnityEngine;
using Unity.Cinemachine;

/// <summary>
/// Fixes camera FollowOffset to maintain world-space offset regardless of target rotation.
/// Attach this to the same GameObject as the CinemachineFollow component.
/// </summary>
public class CameraOffsetFix : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The CinemachineFollow component to fix")]
    [SerializeField] private CinemachineFollow cinemachineFollow;

    [Tooltip("The follow target transform (if not using CinemachineFollow's target)")]
    [SerializeField] private Transform followTarget;

    [Header("World Space Offset")]
    [Tooltip("The desired world-space offset from the target")]
    [SerializeField] private Vector3 worldSpaceOffset = new Vector3(0, 5, -10);

    [Header("Settings")]
    [Tooltip("Should this update the offset every frame?")]
    [SerializeField] private bool updateEveryFrame = true;

    private void Awake()
    {
        if (cinemachineFollow == null)
        {
            cinemachineFollow = GetComponent<CinemachineFollow>();
        }

        if (cinemachineFollow == null)
        {
            Debug.LogError("[CameraOffsetFix] CinemachineFollow component not found!");
        }
    }

    private void Update()
    {
        if (!updateEveryFrame || cinemachineFollow == null)
            return;

        FixOffset();
    }

    /// <summary>
    /// Manually call this to fix the offset once (e.g., after vehicle relocation)
    /// </summary>
    public void FixOffset()
    {
        if (cinemachineFollow == null || followTarget == null)
            return;

        // Convert world-space offset to local space based on target's rotation
        Quaternion targetRotation = followTarget.transform.rotation;
        Vector3 localOffset = Quaternion.Inverse(targetRotation) * worldSpaceOffset;

        cinemachineFollow.FollowOffset = localOffset;
    }

    /// <summary>
    /// Set a new world-space offset and apply it immediately
    /// </summary>
    public void SetWorldSpaceOffset(Vector3 newOffset)
    {
        worldSpaceOffset = newOffset;
        FixOffset();
    }
}
