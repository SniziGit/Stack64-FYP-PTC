using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using TypewriterDialoguePackage.VisualEditor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class Past_BlindManMiniGame : MiniGameBase
{
    [Header("Mini Game Specific UI References")]
    [SerializeField] private TMP_Text instructionsText;
    [SerializeField] private Image pointStickLeft;
    [SerializeField] private Image pointStickRight;
    [SerializeField] private Button goHereButton;

    [Header("Mini Game Specific GameObject References/Settings")]
    [SerializeField] private GameObject targetCamera;
    [SerializeField] private GameObject blindUncStick;
    [SerializeField] private ParticleSystem soundRingLeft;
    [SerializeField] private ParticleSystem soundRingRight;
    [SerializeField] private GameObject[] pathWaypoint;
    private Transform originalFollowTarget;
    private CinemachineCamera cinemachineCamera;
    [SerializeField] private float targetRotationZ = 0f;
    [Tooltip("Speed of the rotation of Blind Unc's Stick from left to right")]
    [SerializeField] private float rotationSpeed = 90f;
    private bool hasEndedMinigame = false;

    [Header("Mini Game Specific VFX")]
    [SerializeField] private Volume volumeProfile;
    private Vignette vignetteEffect;

    void Start()
    {
        base.Start();
        StartCoroutine(StartMinigameSequence());
    }

    protected override void Update()
    {
        base.Update();
    }

    private IEnumerator StartMinigameSequence()
    {
        yield return new WaitForSeconds(4f);

        if (instructionsText != null)
            instructionsText.gameObject.SetActive(false);

        if (soundRingLeft != null)
            soundRingLeft.gameObject.SetActive(true);
        if (soundRingRight != null)
            soundRingRight.gameObject.SetActive(true);

        StartMinigame();
    }

    protected override void OnMinigameStart()
    {
        hasEndedMinigame = false;

        if (pointStickLeft != null)
            pointStickLeft.gameObject.SetActive(true);
        if (pointStickRight != null)
            pointStickRight.gameObject.SetActive(true);

        if (pointStickLeft != null)
        {
            Button leftButton = pointStickLeft.GetComponent<Button>();
            if (leftButton == null) leftButton = pointStickLeft.gameObject.AddComponent<Button>();
            leftButton.onClick.AddListener(OnTapLeft);
        }
        if (pointStickRight != null)
        {
            Button rightButton = pointStickRight.GetComponent<Button>();
            if (rightButton == null) rightButton = pointStickRight.gameObject.AddComponent<Button>();
            rightButton.onClick.AddListener(OnTapRight);
        }

        if (goHereButton != null)
        {
            goHereButton.gameObject.SetActive(false);
            goHereButton.onClick.AddListener(OnGoHere);
        }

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

            bool isPointingLeft = Mathf.Abs(newZ - 39f) < 5f;
            bool isPointingRight = Mathf.Abs(newZ - (-39f)) < 5f;
            bool isPointingAtEither = isPointingLeft || isPointingRight;

            if (goHereButton != null)
            {
                goHereButton.gameObject.SetActive(isPointingAtEither);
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
        {
            Vector3 stickEuler = blindUncStick.transform.eulerAngles;
            blindUncStick.transform.eulerAngles = new Vector3(stickEuler.x, stickEuler.y, 0f);
            targetRotationZ = 0f;
        }

        if (cinemachineCamera != null)
            cinemachineCamera.Follow = originalFollowTarget;

        if (soundRingLeft != null)
            soundRingLeft.gameObject.SetActive(false);
        if (soundRingRight != null)
            soundRingRight.gameObject.SetActive(false);
        if (goHereButton != null)
            goHereButton.gameObject.SetActive(false);
    }

    private void OnTapLeft()
    {
        targetRotationZ = 39f;
    }

    private void OnTapRight()
    {
        targetRotationZ = -39f;
    }

    private void OnGoHere()
    {
        if (!hasEndedMinigame)
        {
            hasEndedMinigame = true;
            EndMinigame();
        }
    }
}
