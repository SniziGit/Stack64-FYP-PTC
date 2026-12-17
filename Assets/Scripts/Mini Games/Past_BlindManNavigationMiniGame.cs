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
    [SerializeField] private TMP_Text wrongTurnText;
    [SerializeField] private Button turnLeftButton;
    [SerializeField] private Button turnRightButton;

    [Header("Mini Game Specific GameObject References/Settings")]
    [SerializeField] private bool isPastBlindManScene;
    [SerializeField] private GameObject targetCamera;
    [SerializeField] private float targetCameraMoveSpeed = 5f;
    [SerializeField] private GameObject blindUncStick;
    [SerializeField] private BoxCollider blindUncleStickBoxCollider;
    [SerializeField] private GameObject[] junctionWaypoints;
    private Transform originalFollowTarget;
    private CinemachineCamera cinemachineCamera;
    [SerializeField] private float targetRotationZ = 0f;
    [SerializeField] private float rotationSpeed = 90f;

    [Header("Mini Game Specific VFX")]
    [SerializeField] private Volume volumeProfile; 
    private Vignette vignetteEffect;
    [SerializeField] private GameObject winVFX;
    [SerializeField] private GameObject loseVFX;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        base.Start();
        isPastBlindManScene = SceneManager.GetActiveScene().name == "Past_Blind Man Mini Game (Past)"; //Bool check if scene is Past version of Blind Man Scene (Can rename when scene is created)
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
        gameTime = isPastBlindManScene ? 30f : 90f; //Force set timer to 30s if its past scene, 90s if its present scene
        SetRemainingTime(gameTime); 

        if (tapLeftIcon != null)
            tapLeftIcon.gameObject.SetActive(true);
        if (tapRightIcon != null)
            tapRightIcon.gameObject.SetActive(true);

        if (tapLeftIcon != null)
        {
            Button leftButton = tapLeftIcon.GetComponent<Button>();
            if (leftButton == null) leftButton = tapLeftIcon.gameObject.AddComponent<Button>();
            leftButton.onClick.AddListener(OnTapLeft);
        }
        if (tapRightIcon != null)
        {
            Button rightButton = tapRightIcon.GetComponent<Button>();
            if (rightButton == null) rightButton = tapRightIcon.gameObject.AddComponent<Button>();
            rightButton.onClick.AddListener(OnTapRight);
        }

        // Get the CinemachineCamera and set its Follow target to blindUncPOV
        var cameraManager = CinemachineCameraManager.Find();
        if (cameraManager != null)
        {
            cinemachineCamera = cameraManager.GetCamera(miniGameCameraIndex);
        }

        if (cinemachineCamera != null && targetCamera != null)
        {
            originalFollowTarget = cinemachineCamera.Follow;
            cinemachineCamera.Follow = targetCamera.transform;
        }

        if (volumeProfile != null)
        {
            volumeProfile.profile.TryGet(out vignetteEffect);
        }
    }

    protected override void OnMinigameUpdate()
    {
        if (targetCamera != null)
        {
            targetCamera.transform.Translate(Vector3.forward * targetCameraMoveSpeed * Time.deltaTime, Space.World);
        }

        if (blindUncStick != null)
        {
            Vector3 currentRotation = blindUncStick.transform.rotation.eulerAngles;
            float currentZ = currentRotation.z;
            if (currentZ > 180f) currentZ -= 360f;
            float newZ = Mathf.Lerp(currentZ, targetRotationZ, rotationSpeed * Time.deltaTime);
            blindUncStick.transform.rotation = Quaternion.Euler(currentRotation.x, currentRotation.y, newZ);

            if (vignetteEffect != null)
            {
                float normalizedRotation = (newZ + 39f) / 78f;
                float centerX = 0.7f - normalizedRotation * 0.4f;
                vignetteEffect.center.value = new Vector2(centerX, 0.29f);
            }
        }
    }

    protected override void OnMinigameEnd()
    {
        if (instructionsText != null)
            instructionsText.gameObject.SetActive(false);

        if (vignetteEffect != null)
            vignetteEffect.active = false;

        if (blindUncStick != null)
            blindUncStick.transform.eulerAngles = new Vector3(19.33f, 0f, 0f); //Reset rotation back to starting values when minigame ends

        if (cinemachineCamera != null)
            cinemachineCamera.Follow = originalFollowTarget;
    }

    private void OnTapLeft()
    {
        targetRotationZ = 39f;
    }

    private void OnTapRight()
    {
        targetRotationZ = -39f;
    }
}
