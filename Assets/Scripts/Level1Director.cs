using UnityEngine;
using System.Collections;

/// <summary>
/// Level1Director handles Level 1 specific cutscenes
/// </summary>
public class Level1Director : LevelDirectors
{
    [Header("Level 1 Specific Settings")]
    [Tooltip("Index of the ending cutscene camera in CinemachineCameraManager")]
    [SerializeField] private int endingCameraIndex = 0;
    public Transform busBoardingPoint; // Reference to the bus GameObject

    public override void PlayEndingCutscene()
    {
        // Switch to the ending cutscene camera
        SwitchToCamera(endingCameraIndex);

        // Move the bus into the scene
        if (busObject != null)
        {
            busObject.SetActive(true);
        }

        StartCoroutine(WaitForAnimation(busObject.GetComponent<Animator>()));
    }

    IEnumerator WaitForAnimation(Animator animator)
    {
        // 1. Wait a frame to ensure the animator has updated and transitioned
        yield return null;

        // 2. Wait while the animation is still playing (normalizedTime < 1)
        yield return new WaitWhile(() =>
            animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1 &&
            !animator.IsInTransition(0)
        );

        // 3. Code below here runs AFTER the animation finishes
        Debug.Log("Animation has finished playing!");
        OnAnimationComplete();
    }

    private void OnAnimationComplete()
    {
        SwitchToCamera(3);
    }
}
