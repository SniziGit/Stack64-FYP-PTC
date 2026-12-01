using Unity.Cinemachine;
using UnityEngine;
using System.Collections;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// LevelDirectors is a base class for managing level-specific cutscenes and object visibility. It provides methods to play starting and ending cutscenes, as well as to hide objects that should not be visible during cutscenes.
/// Camera switching is handled through CinemachineCameraManager.
/// </summary>
public class LevelDirectors : MonoBehaviour
{
    [SerializeField] protected GameObject busObject;
    [SerializeField] protected Transform[] actorPositions;
    [SerializeField] protected GameObject[] cutsceneActors;
    [SerializeField] protected GameObject[] cutsceneProps;
    [SerializeField] protected GameObject[] objectsToHideCameraClip;

    [Header("Events")]
    [Tooltip("Invoked when the ending cutscene completes")]
    [SerializeField] protected UnityEvent onEndingCutsceneEnd;

    public virtual void PlayEndingCutscene()
    {
        // Optional: Initialization logic for the level director
        onEndingCutsceneEnd?.Invoke();
    }

    public virtual void PlayStartingCutscene()
    {
        // Optional: Initialization logic for the level director
    }
    public virtual void HideCameraClipObjects()
    {
        SetObjectsActive(objectsToHideCameraClip, false);
    }

    public virtual void HideCutsceneObjects()
    {
        SetObjectsActive(cutsceneProps, false);
    }

    public virtual void ShowCutsceneObjects()
    {
        SetObjectsActive(cutsceneProps, true);
    }

    /// <summary>
    /// Sets every non-null object in the array active or inactive
    /// </summary>
    protected void SetObjectsActive(GameObject[] objects, bool active)
    {
        if (objects == null)
            return;

        foreach (var obj in objects)
        {
            if (obj != null)
            {
                obj.SetActive(active);
            }
        }
    }
    public virtual void ShowActorObjects()
    {
        foreach (var actor in cutsceneActors)
        {
            if (actor != null)
            {
                actor.SetActive(true);
            }
        }
    }
    public virtual void SetupCutscene()
    {
        ShowActorObjects();
        HideCutsceneObjects();
        HideCameraClipObjects();


        // Move characters to actor positions
        if (actorPositions != null && actorPositions.Length > 0)
        {
            int characterIndex = 0;
            foreach (var position in actorPositions)
            {
                if (position != null && characterIndex < cutsceneActors.Length)
                {
                    // Move NPC to actor position
                    StartCoroutine(MoveCharacterToPosition(cutsceneActors[characterIndex].gameObject, position.position));
                    characterIndex++;
                }
            }
        }
    }

    /// <summary>
    /// Switch to a camera by index using CinemachineCameraManager
    /// </summary>
    protected void SwitchToCamera(int cameraIndex)
    {
        var cameraManager = CinemachineCameraManager.Find();
        if (cameraManager != null)
        {
            cameraManager.SwitchToCamera(cameraIndex);
        }
        else
        {
            Debug.LogWarning("LevelDirectors: CinemachineCameraManager not found");
        }
    }

    /// <summary>
    /// Switch to a camera by name using CinemachineCameraManager
    /// </summary>
    protected void SwitchToCamera(string cameraName)
    {
        var cameraManager = CinemachineCameraManager.Find();
        if (cameraManager != null)
        {
            cameraManager.SwitchToCamera(cameraName);
        }
        else
        {
            Debug.LogWarning("LevelDirectors: CinemachineCameraManager not found");
        }
    }

    /// <summary>
    /// Switch to a camera by reference using CinemachineCameraManager
    /// </summary>
    protected void SwitchToCamera(CinemachineCamera camera)
    {
        var cameraManager = CinemachineCameraManager.Find();
        if (cameraManager != null)
        {
            cameraManager.SwitchToCamera(camera);
        }
        else
        {
            Debug.LogWarning("LevelDirectors: CinemachineCameraManager not found");
        }
    }

    protected IEnumerator MoveCharacterToPosition(GameObject character, Vector3 targetPosition)
    {
        if (character == null)
            yield break;

        NavMeshAgent agent = character.GetComponent<NavMeshAgent>();
        if (agent != null && agent.isOnNavMesh)
        {
            agent.SetDestination(targetPosition);
            agent.isStopped = false;

            // Wait until character reaches destination
            while (agent.pathPending || agent.remainingDistance > 0.5f)
            {
                yield return null;
            }

            agent.isStopped = true;
        }
        else
        {
            // Direct movement if no NavMeshAgent
            float duration = 2f;
            float elapsedTime = 0f;
            Vector3 startPosition = character.transform.position;
            float originalY = startPosition.y;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                Vector3 currentPos = Vector3.Lerp(startPosition, targetPosition, elapsedTime / duration);
                currentPos.y = originalY; // Preserve original height
                character.transform.position = currentPos;
                yield return null;
            }

            Vector3 finalPos = targetPosition;
            finalPos.y = originalY; // Preserve original height
            character.transform.position = finalPos;
        }
    }
}
