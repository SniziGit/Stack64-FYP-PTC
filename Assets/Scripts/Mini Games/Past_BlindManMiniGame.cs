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
    private Transform originalLookAtTarget;
    private CinemachineCamera cinemachineCamera;
    private Vector3 originalTargetCameraPosition;
    private Quaternion originalTargetCameraRotation;
    [SerializeField] private float targetRotationZ = 0f;
    [Tooltip("Speed of the rotation of Blind Unc's Stick from left to right")]
    [SerializeField] private float rotationSpeed = 90f;
    [SerializeField] private float targetCameraMoveSpeed = 1f;
    [SerializeField] private float waypointTurnSpeed = 5f;
    [Tooltip("Set to true if the correct direction is left, false if right")]
    [SerializeField] private bool correctDirectionIsLeft = true;
    [Tooltip("Fixed X axis rotation for cinemachine camera")]
    [SerializeField] private float cinemachineCameraFixedX = 19.33f;
    private bool hasEndedMinigame = false;
    private int currentWaypointIndex = 0;
    private bool shouldMoveToWaypoints = false;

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
        currentWaypointIndex = 0;
        shouldMoveToWaypoints = false;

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
            goHereButton.onClick.RemoveAllListeners();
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
            originalLookAtTarget = cinemachineCamera.LookAt;
            cinemachineCamera.Follow = targetCamera.transform;
            cinemachineCamera.LookAt = null;
        }

        if (targetCamera != null)
        {
            originalTargetCameraPosition = targetCamera.transform.position;
            originalTargetCameraRotation = targetCamera.transform.rotation;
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

            if (goHereButton != null && !shouldMoveToWaypoints)
            {
                goHereButton.gameObject.SetActive(isPointingAtEither);
            }
        }

        if (shouldMoveToWaypoints && !hasEndedMinigame && targetCamera != null && pathWaypoint != null && pathWaypoint.Length > 0 && currentWaypointIndex < pathWaypoint.Length)
        {
            GameObject currentWaypoint = pathWaypoint[currentWaypointIndex];
            if (currentWaypoint != null)
            {
                Vector3 directionToWaypoint = (currentWaypoint.transform.position - targetCamera.transform.position).normalized;
                Quaternion targetRotation = Quaternion.LookRotation(directionToWaypoint);
                targetCamera.transform.rotation = Quaternion.Slerp(targetCamera.transform.rotation, targetRotation, waypointTurnSpeed * Time.deltaTime);

                if (Quaternion.Angle(targetCamera.transform.rotation, targetRotation) < 5f)
                {
                    targetCamera.transform.Translate(targetCamera.transform.forward * targetCameraMoveSpeed * Time.deltaTime, Space.World);
                }

                if (cinemachineCamera != null)
                {
                    Vector3 camEuler = targetCamera.transform.rotation.eulerAngles;
                    cinemachineCamera.transform.rotation = Quaternion.Euler(cinemachineCameraFixedX, camEuler.y, camEuler.z);
                }

                if (Vector3.Distance(targetCamera.transform.position, currentWaypoint.transform.position) < 0.5f)
                {
                    currentWaypointIndex++;
                    if (currentWaypointIndex >= pathWaypoint.Length)
                    {
                        StartCoroutine(WaitThenEndMinigame());
                    }
                }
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
        {
            cinemachineCamera.Follow = originalFollowTarget;
            cinemachineCamera.LookAt = originalLookAtTarget;
        }

        if (targetCamera != null)
        {
            targetCamera.transform.position = originalTargetCameraPosition;
            targetCamera.transform.rotation = originalTargetCameraRotation;
        }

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
        if (!hasEndedMinigame && !shouldMoveToWaypoints)
        {
            Vector3 currentRotation = blindUncStick.transform.rotation.eulerAngles;
            float currentZ = currentRotation.z;
            if (currentZ > 180f) currentZ -= 360f;

            bool isPointingLeft = Mathf.Abs(currentZ - 39f) < 5f;
            bool isPointingRight = Mathf.Abs(currentZ - (-39f)) < 5f;
            bool isPointingCorrect = correctDirectionIsLeft ? isPointingLeft : isPointingRight;

            if (isPointingCorrect)
            {
                if (pathWaypoint != null && pathWaypoint.Length > 0)
                {
                    shouldMoveToWaypoints = true;
                    if (goHereButton != null)
                        goHereButton.gameObject.SetActive(false);
                    if (soundRingLeft != null)
                        soundRingLeft.gameObject.SetActive(false);
                    if (soundRingRight != null)
                        soundRingRight.gameObject.SetActive(false);
                    if (blindUncStick != null)
                    {
                        Vector3 stickEuler = blindUncStick.transform.eulerAngles;
                        blindUncStick.transform.eulerAngles = new Vector3(stickEuler.x, stickEuler.y, 0f);
                        targetRotationZ = 0f;
                    }
                }
                else
                {
                    hasEndedMinigame = true;
                    if (goHereButton != null)
                        goHereButton.gameObject.SetActive(false);
                    EndMinigame();
                }
            }
            else
            {
                hasEndedMinigame = true;
                if (goHereButton != null)
                    goHereButton.gameObject.SetActive(false);
                EndMinigame();
            }
        }
    }

    private IEnumerator WaitThenEndMinigame()
    {
        yield return new WaitForSeconds(2f);
        hasEndedMinigame = true;
        EndMinigame();
    }
}
