using UnityEngine;

/// <summary>
/// Level1Director handles Level 1 specific cutscenes
/// </summary>
public class Level1Director : LevelDirectors
{
    [Header("Level 1 Specific Settings")]
    [Tooltip("Index of the ending cutscene camera in CinemachineCameraManager")]
    [SerializeField] private int endingCameraIndex = 0;

    public override void PlayEndingCutscene()
    {
        // Switch to the ending cutscene camera
        SwitchToCamera(endingCameraIndex);

        // Move the bus into the scene
        if (busObject != null)
        {
            busObject.SetActive(true);
        }
    }
}
