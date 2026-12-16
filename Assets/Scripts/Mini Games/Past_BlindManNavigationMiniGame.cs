using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using TypewriterDialoguePackage.VisualEditor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public class BlindManNavigationMiniGame : MiniGameBase
{
    [Header("Mini Game Specific UI References")]
    [SerializeField] private TMP_Text instructionsText;
    [SerializeField] private Image tapLeftIcon;
    [SerializeField] private Image tapRightIcon;

    [Header("Mini Game Specific GameObject References/Settings")]
    [SerializeField] private bool isPastBlindManScene;
    [SerializeField] private GameObject blindUncPOV;
    [SerializeField] private float blindUncPOVMoveSpeed = 5f;
    [SerializeField] private BoxCollider blindUncStick;
    [SerializeField] private GameObject[] junctionWaypoints;

    [Header("Mini Game Specific VFX")]
    [SerializeField] private Volume postProcessingVolume;
    [SerializeField] private Vignette vignetteEffect;
    [SerializeField] private GameObject winVFX;
    [SerializeField] private GameObject loseVFX;

    private Transform originalFollowTarget;
    private CinemachineCamera cinemachineCamera;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        base.Start();
        isPastBlindManScene = SceneManager.GetActiveScene().name == "Past_Blind Man Mini Game (Past)"; //Check if scene is Past version of Blind Man Scene
        StartCoroutine(StartMinigameSequence());
    }

    // Update is called once per frame
    void Update()
    {
        base.Update();
    }

    private IEnumerator StartMinigameSequence()
    {
        yield return new WaitForSeconds(4f);

        if (instructionsText != null)
            instructionsText.gameObject.SetActive(false);

        StartMinigame();
    }

    protected override void OnMinigameStart()
    {
        if (tapLeftIcon != null)
            tapLeftIcon.gameObject.SetActive(true);
        if (tapRightIcon != null)
            tapRightIcon.gameObject.SetActive(true);

        // Get the CinemachineCamera and clear its Follow target to allow manual movement
        var cameraManager = CinemachineCameraManager.Find();
        if (cameraManager != null)
        {
            cinemachineCamera = cameraManager.GetCamera(miniGameCameraIndex);
        }
        else if (blindUncPOV != null)
        {
            cinemachineCamera = blindUncPOV.GetComponent<CinemachineCamera>();
        }

        if (cinemachineCamera != null)
        {
            originalFollowTarget = cinemachineCamera.Follow;
            cinemachineCamera.Follow = null;
        }
    }

    protected override void OnMinigameUpdate()
    {
        Transform cameraTransform = null;

        var cameraManager = CinemachineCameraManager.Find();
        if (cameraManager != null)
        {
            var camera = cameraManager.GetCamera(miniGameCameraIndex);
            if (camera != null)
            {
                cameraTransform = camera.transform;
            }
        }

        if (cameraTransform == null && blindUncPOV != null)
        {
            cameraTransform = blindUncPOV.transform;
        }

        if (cameraTransform != null)
        {
            cameraTransform.Translate(Vector3.forward * blindUncPOVMoveSpeed * Time.deltaTime, Space.World);
        }
    }

    protected override void OnMinigameEnd()
    {
        if (instructionsText != null)
            instructionsText.gameObject.SetActive(false);

        // Restore the original Follow target
        if (cinemachineCamera != null)
        {
            cinemachineCamera.Follow = originalFollowTarget;
        }
    }
}
