
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[DisallowMultipleComponent]
public class Billboard : MonoBehaviour
{
    [Header("Billboard Settings")]
    [SerializeField] private Camera targetCamera;

    [Tooltip("Keeps the object upright by only rotating around the Y axis.")]
    [SerializeField] private bool lockY = true;

    private void LateUpdate()
    {
        UpdateBillboard();
    }

    private void UpdateBillboard()
    {
        Camera cam = GetTargetCamera();

        if (cam == null)
            return;

        // Direction from object towards camera
        Vector3 direction = -(cam.transform.position - transform.position);

        // Keep object upright
        if (lockY)
        {
            direction.y = 0f;
        }

        if (direction.sqrMagnitude < 0.0001f)
            return;

        // Rotate object to face camera
        Vector3 upDirection = lockY ? Vector3.up : cam.transform.up;

        transform.rotation = Quaternion.LookRotation(
            direction.normalized,
            upDirection
        );
    }

    private Camera GetTargetCamera()
    {
        // Use manually assigned camera first
        if (targetCamera != null)
            return targetCamera;

        // Runtime camera
        if (Application.isPlaying)
            return Camera.main;

        // Editor Scene View camera
#if UNITY_EDITOR
        if (SceneView.lastActiveSceneView != null)
            return SceneView.lastActiveSceneView.camera;
#endif

        return Camera.main;
    }
}
