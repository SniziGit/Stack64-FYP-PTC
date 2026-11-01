using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Central manager for controlling Cinemachine cameras.
/// Provides easy camera switching through priority-based system.
/// Any script that needs to switch cameras should use this manager.
/// </summary>
public class CinemachineCameraManager : MonoBehaviour
{
    public static CinemachineCameraManager Instance { get; private set; }

    [Header("Camera Configuration")]
    [Tooltip("All Cinemachine cameras in the scene")]
    [SerializeField] private CinemachineCamera[] allCameras;

    [Header("Default Settings")]
    [Tooltip("Default priority for inactive cameras")]
    [SerializeField] private int inactivePriority = 0;
    [Tooltip("Default priority for active camera")]
    [SerializeField] private int activePriority = 10;

    private CinemachineCamera currentActiveCamera;

    private void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // Initialize cameras
        InitializeCameras();
    }

    private void InitializeCameras()
    {
        if (allCameras == null || allCameras.Length == 0)
        {
            Debug.LogWarning("CinemachineCameraManager: No cameras assigned!");
            return;
        }

        // Set initial priorities
        for (int i = 0; i < allCameras.Length; i++)
        {
            if (allCameras[i] != null)
            {
                // First camera is active by default
                if (i == 0)
                {
                    allCameras[i].Priority = activePriority;
                    allCameras[i].enabled = true;
                    currentActiveCamera = allCameras[i];
                }
                else
                {
                    allCameras[i].Priority = inactivePriority;
                    allCameras[i].enabled = false;
                }
            }
        }
    }

    /// <summary>
    /// Switch to a camera by index
    /// </summary>
    public void SwitchToCamera(int cameraIndex)
    {
        if (allCameras == null || cameraIndex < 0 || cameraIndex >= allCameras.Length)
        {
            Debug.LogWarning($"CinemachineCameraManager: Invalid camera index {cameraIndex}");
            return;
        }

        SwitchToCamera(allCameras[cameraIndex]);
    }

    /// <summary>
    /// Switch to a specific camera by reference
    /// </summary>
    public void SwitchToCamera(CinemachineCamera targetCamera)
    {
        if (targetCamera == null)
        {
            Debug.LogWarning("CinemachineCameraManager: Target camera is null");
            return;
        }

        // Lower priority of current active camera
        if (currentActiveCamera != null)
        {
            currentActiveCamera.Priority = inactivePriority;
            currentActiveCamera.enabled = false;
        }

        // Raise priority of target camera
        targetCamera.Priority = activePriority;
        targetCamera.enabled = true;
        currentActiveCamera = targetCamera;

        Debug.Log($"CinemachineCameraManager: Switched to {targetCamera.name}");
    }

    /// <summary>
    /// Switch to camera by name
    /// </summary>
    public void SwitchToCamera(string cameraName)
    {
        if (allCameras == null)
        {
            Debug.LogWarning("CinemachineCameraManager: No cameras assigned");
            return;
        }

        foreach (var cam in allCameras)
        {
            if (cam != null && cam.name == cameraName)
            {
                SwitchToCamera(cam);
                return;
            }
        }

        Debug.LogWarning($"CinemachineCameraManager: Camera '{cameraName}' not found");
    }

    /// <summary>
    /// Get a camera by index
    /// </summary>
    public CinemachineCamera GetCamera(int index)
    {
        if (allCameras == null || index < 0 || index >= allCameras.Length)
            return null;

        return allCameras[index];
    }

    /// <summary>
    /// Get a camera by name
    /// </summary>
    public CinemachineCamera GetCamera(string name)
    {
        if (allCameras == null)
            return null;

        foreach (var cam in allCameras)
        {
            if (cam != null && cam.name == name)
                return cam;
        }

        return null;
    }

    /// <summary>
    /// Get the currently active camera
    /// </summary>
    public CinemachineCamera GetCurrentCamera()
    {
        return currentActiveCamera;
    }

    /// <summary>
    /// Get the total number of cameras
    /// </summary>
    public int GetCameraCount()
    {
        return allCameras != null ? allCameras.Length : 0;
    }

    /// <summary>
    /// Add a camera to the manager dynamically
    /// </summary>
    public void AddCamera(CinemachineCamera camera)
    {
        if (camera == null)
            return;

        // Create new array if null
        if (allCameras == null)
        {
            allCameras = new CinemachineCamera[1];
            allCameras[0] = camera;
        }
        else
        {
            // Expand array
            CinemachineCamera[] newArray = new CinemachineCamera[allCameras.Length + 1];
            for (int i = 0; i < allCameras.Length; i++)
            {
                newArray[i] = allCameras[i];
            }
            newArray[allCameras.Length] = camera;
            allCameras = newArray;
        }

        // Set initial priority
        camera.Priority = inactivePriority;
        camera.enabled = false;

        Debug.Log($"CinemachineCameraManager: Added camera {camera.name}");
    }
}
