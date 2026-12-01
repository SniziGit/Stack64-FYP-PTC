using UnityEngine;
using Unity.Cinemachine;
using System.Collections;

public class UncleMinigameCameraController : MonoBehaviour
{
    [Header("Camera Settings")]
    [SerializeField] private int minigameCameraIndex = 1;
    [SerializeField] private float cameraFallDuration = 2f;
    [SerializeField] private float cameraRotationLerpDuration = 0.2f;

    private GameObject minigameCameraObj;
    private CinemachineCamera minigameCamera;
    private CinemachineFollow minigameCameraFollow;
    private Vector3 cameraOffset;
    private Vector3 originalCameraOffset;
    private Quaternion originalCameraRotation;
    private Vector3 originalFollowOffset;
    private bool cameraEffectTriggered = false;
    private float currentCameraRotationZ = 0f;
    private Coroutine rotationCoroutine;

    public bool CameraEffectTriggered => cameraEffectTriggered;
    public GameObject MinigameCameraObj => minigameCameraObj;
    public Vector3 CameraOffset => cameraOffset;

    public void Initialize(GameObject player)
    {
        cameraEffectTriggered = false;
        currentCameraRotationZ = 0f;

        var cameraManager = CinemachineCameraManager.Find();
        if (cameraManager != null)
        {
            var camera = cameraManager.GetCamera(minigameCameraIndex);
            if (camera != null)
            {
                minigameCameraObj = camera.gameObject;
                minigameCamera = camera.GetComponent<CinemachineCamera>();
                minigameCameraFollow = camera.GetComponent<CinemachineFollow>();
                cameraOffset = minigameCameraObj.transform.position - player.transform.position;
                originalCameraOffset = cameraOffset;
                originalCameraRotation = minigameCameraObj.transform.rotation;
                if (minigameCameraFollow != null)
                {
                    originalFollowOffset = minigameCameraFollow.FollowOffset;
                }
            }
        }
    }

    public void UpdateCameraPosition(GameObject player)
    {
        if (!cameraEffectTriggered && minigameCameraObj != null && player != null)
        {
            minigameCameraObj.transform.position = player.transform.position + cameraOffset;
        }
    }

    public void RestoreCamera()
    {
        currentCameraRotationZ = 0f;
        if (minigameCameraObj != null)
        {
            minigameCameraObj.transform.rotation = originalCameraRotation;
        }
        if (minigameCameraFollow != null)
        {
            minigameCameraFollow.FollowOffset = originalFollowOffset;
        }
    }

    public void ResetCameraRotation()
    {
        if (rotationCoroutine != null)
        {
            StopCoroutine(rotationCoroutine);
            rotationCoroutine = null;
        }

        currentCameraRotationZ = 0f;
        if (minigameCameraObj != null)
        {
            minigameCameraObj.transform.rotation = Quaternion.Euler(
                minigameCameraObj.transform.rotation.eulerAngles.x,
                minigameCameraObj.transform.rotation.eulerAngles.y,
                0f
            );
        }
    }

    public void RotateCameraLeft()
    {
        if (rotationCoroutine != null)
        {
            StopCoroutine(rotationCoroutine);
        }
        rotationCoroutine = StartCoroutine(LerpCameraRotation(-2f));
    }

    public void RotateCameraRight()
    {
        if (rotationCoroutine != null)
        {
            StopCoroutine(rotationCoroutine);
        }
        rotationCoroutine = StartCoroutine(LerpCameraRotation(2f));
    }

    private IEnumerator LerpCameraRotation(float targetRotationZ)
    {
        if (minigameCameraObj == null) yield break;

        float startRotationZ = currentCameraRotationZ;
        float elapsedTime = 0f;

        while (elapsedTime < cameraRotationLerpDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / cameraRotationLerpDuration;
            currentCameraRotationZ = Mathf.Lerp(startRotationZ, targetRotationZ, t);

            minigameCameraObj.transform.rotation = Quaternion.Euler(
                minigameCameraObj.transform.rotation.eulerAngles.x,
                minigameCameraObj.transform.rotation.eulerAngles.y,
                currentCameraRotationZ
            );

            yield return null;
        }

        currentCameraRotationZ = targetRotationZ;
        minigameCameraObj.transform.rotation = Quaternion.Euler(
            minigameCameraObj.transform.rotation.eulerAngles.x,
            minigameCameraObj.transform.rotation.eulerAngles.y,
            currentCameraRotationZ
        );
    }

    public void TriggerCameraEffect(bool getBackUp = true)
    {
        if (!cameraEffectTriggered)
        {
            cameraEffectTriggered = true;
            StartCoroutine(CameraFallEffect(getBackUp));
        }
    }

    private IEnumerator CameraFallEffect(bool getBackUp)
    {
        yield return StartCoroutine(CameraFall());
        yield return new WaitForSeconds(cameraFallDuration);
        if (getBackUp)
        {
            yield return StartCoroutine(CameraGetUp());
        }
    }

    public void TriggerCameraFall()
    {
        StartCoroutine("CameraFall");
    }

    public void TriggerCameraGetUp()
    {
        StartCoroutine("CameraGetUp");
    }

    private IEnumerator CameraFall()
    {
        originalCameraOffset = cameraOffset;
        Vector3 originalCameraPosition = minigameCameraObj != null ? minigameCameraObj.transform.position : Vector3.zero;
        if (minigameCameraObj != null)
        {
            originalCameraRotation = minigameCameraObj.transform.rotation;
        }

        if (minigameCameraFollow != null)
        {
            originalFollowOffset = minigameCameraFollow.FollowOffset;
        }

        float targetRotationX = 90f;
        float targetFollowOffsetY = -0.15f;
        float rotationDuration = 0.3f;

        float elapsedTime = 0f;
        while (elapsedTime < rotationDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / rotationDuration;

            if (minigameCameraObj != null)
            {
                Quaternion currentRot = minigameCameraObj.transform.rotation;
                Quaternion targetRot = Quaternion.Euler(targetRotationX, currentRot.eulerAngles.y, currentRot.eulerAngles.z);
                minigameCameraObj.transform.rotation = Quaternion.Slerp(currentRot, targetRot, t);
            }

            if (minigameCameraFollow != null)
            {
                Vector3 currentOffset = minigameCameraFollow.FollowOffset;
                Vector3 targetOffset = new Vector3(currentOffset.x, targetFollowOffsetY, currentOffset.z);
                minigameCameraFollow.FollowOffset = Vector3.Lerp(currentOffset, targetOffset, t);
            }

            yield return null;
        }

        if (minigameCameraObj != null)
        {
            Quaternion currentRot = minigameCameraObj.transform.rotation;
            minigameCameraObj.transform.rotation = Quaternion.Euler(targetRotationX, currentRot.eulerAngles.y, currentRot.eulerAngles.z);
        }

        if (minigameCameraFollow != null)
        {
            Vector3 currentOffset = minigameCameraFollow.FollowOffset;
            minigameCameraFollow.FollowOffset = new Vector3(currentOffset.x, targetFollowOffsetY, currentOffset.z);
        }
    }

    private IEnumerator CameraGetUp()
    {
        float rotationDuration = 0.3f;

        float elapsedTime = 0f;
        while (elapsedTime < rotationDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / rotationDuration;

            if (minigameCameraObj != null)
            {
                minigameCameraObj.transform.rotation = Quaternion.Slerp(minigameCameraObj.transform.rotation, originalCameraRotation, t);
            }

            if (minigameCameraFollow != null)
            {
                minigameCameraFollow.FollowOffset = Vector3.Lerp(minigameCameraFollow.FollowOffset, this.originalFollowOffset, t);
            }

            yield return null;
        }

        if (minigameCameraObj != null)
        {
            minigameCameraObj.transform.rotation = originalCameraRotation;
        }

        if (minigameCameraFollow != null)
        {
            minigameCameraFollow.FollowOffset = this.originalFollowOffset;
        }
    }
}
