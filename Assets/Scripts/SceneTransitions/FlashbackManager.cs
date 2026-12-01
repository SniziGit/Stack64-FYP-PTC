using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages flashback scene transitions using additive scene loading.
/// This allows returning to the original scene after a flashback without saving/loading.
/// Ideal for WebGL where serialization can be problematic.
/// </summary>
public class FlashbackManager : Singleton<FlashbackManager>
{
    protected override bool PersistAcrossScenes => true;

    [Header("Flashback Configuration")]
    [SerializeField] private float fadeInDelay = 0.5f;

    [Header("Events")]
    [Tooltip("Invoked after successfully exiting flashback and returning to the original scene")]
    [SerializeField] private UnityEvent onFlashbackExit;

    // Scene tracking
    private Scene originalScene;
    private Scene flashbackScene;
    private GameObject[] originalSceneRoots;
    private bool[] originalActiveStates;
    private Camera[] originalCameras;
    private bool[] originalCameraStates;
    private AudioListener[] originalAudioListeners;
    private bool[] originalAudioListenerStates;
    private Behaviour[] cameraControlComponents;
    private bool[] cameraControlStates;
    private Collider[] colliders;
    private bool[] colliderStates;
    private DialogueNPCTrigger[] dialogueTriggers;
    private bool[] dialogueTriggerStates;
    private bool[] dialogueTriggerInteractableStates;
    private TypewriterDialoguePackage.VisualEditor.DialogueGraphRunner[] dialogueRunners;
    private bool[] dialogueRunnerStates;
    private bool isInFlashback = false;
    private bool isTransitioning = false;

    /// <summary>
    /// Event fired after exiting flashback and returning to the original scene.
    /// Use this to restore NPC interactability or reset scene state.
    /// </summary>
    public UnityEvent OnFlashbackExit => onFlashbackExit;

    #region Public Methods (UnityEvent Friendly)

    /// <summary>
    /// Enter flashback mode with a specific scene name.
    /// </summary>
    public void EnterFlashback(string sceneName)
    {
        if (isTransitioning || isInFlashback)
        {
            Debug.LogWarning("FlashbackManager: Already in flashback or transitioning");
            return;
        }

        StartCoroutine(EnterFlashbackCoroutine(sceneName));
    }

    /// <summary>
    /// Exit flashback mode and return to the original scene.
    /// Call this from UnityEvent to end a flashback.
    /// </summary>
    public void ExitFlashback()
    {
        if (isTransitioning || !isInFlashback)
        {
            Debug.LogWarning("FlashbackManager: Not in flashback or already transitioning");
            return;
        }

        StartCoroutine(ExitFlashbackCoroutine());
    }

    /// <summary>
    /// Check if currently in a flashback scene.
    /// </summary>
    public bool IsInFlashback()
    {
        return isInFlashback;
    }

    #endregion

    #region Coroutines

    private IEnumerator EnterFlashbackCoroutine(string sceneName)
    {
        isTransitioning = true;

        // Save current scene state
        originalScene = SceneManager.GetActiveScene();
        originalSceneRoots = originalScene.GetRootGameObjects();
        originalActiveStates = new bool[originalSceneRoots.Length];

        // Save the active state of each root GameObject
        for (int i = 0; i < originalSceneRoots.Length; i++)
        {
            if (originalSceneRoots[i] != null)
            {
                originalActiveStates[i] = originalSceneRoots[i].activeSelf;
            }
        }

        // Find and save cameras in original scene (before disabling anything)
        var cameraList = new System.Collections.Generic.List<Camera>();
        foreach (var root in originalSceneRoots)
        {
            if (root != null)
            {
                cameraList.AddRange(root.GetComponentsInChildren<Camera>(true));
            }
        }
        originalCameras = cameraList.ToArray();
        originalCameraStates = new bool[originalCameras.Length];

        // Find and save audio listeners in original scene (before disabling anything)
        var audioListenerList = new System.Collections.Generic.List<AudioListener>();
        foreach (var root in originalSceneRoots)
        {
            if (root != null)
            {
                audioListenerList.AddRange(root.GetComponentsInChildren<AudioListener>(true));
            }
        }
        originalAudioListeners = audioListenerList.ToArray();
        originalAudioListenerStates = new bool[originalAudioListeners.Length];

        // Find and save camera control components (CinemachineBrain, etc.)
        var cameraControlList = new System.Collections.Generic.List<Behaviour>();
        foreach (var root in originalSceneRoots)
        {
            if (root != null)
            {
                // Disable CinemachineBrain if present
                var cinemachineBrains = root.GetComponentsInChildren<Unity.Cinemachine.CinemachineBrain>(true);
                foreach (var brain in cinemachineBrains)
                {
                    if (brain != null)
                        cameraControlList.Add(brain);
                }
            }
        }
        cameraControlComponents = cameraControlList.ToArray();
        cameraControlStates = new bool[cameraControlComponents.Length];

        // Find and save colliders in original scene (these handle interactions)
        var colliderList = new System.Collections.Generic.List<Collider>();
        foreach (var root in originalSceneRoots)
        {
            if (root != null)
            {
                colliderList.AddRange(root.GetComponentsInChildren<Collider>(true));
            }
        }
        colliders = colliderList.ToArray();
        colliderStates = new bool[colliders.Length];

        // Find and save DialogueNPCTrigger components (important for NPC interactions)
        var dialogueTriggerList = new System.Collections.Generic.List<DialogueNPCTrigger>();
        foreach (var root in originalSceneRoots)
        {
            if (root != null)
            {
                dialogueTriggerList.AddRange(root.GetComponentsInChildren<DialogueNPCTrigger>(true));
            }
        }
        dialogueTriggers = dialogueTriggerList.ToArray();
        dialogueTriggerStates = new bool[dialogueTriggers.Length];
        dialogueTriggerInteractableStates = new bool[dialogueTriggers.Length];

        // Find and save DialogueGraphRunner components
        var dialogueRunnerList = new System.Collections.Generic.List<TypewriterDialoguePackage.VisualEditor.DialogueGraphRunner>();
        foreach (var root in originalSceneRoots)
        {
            if (root != null)
            {
                dialogueRunnerList.AddRange(root.GetComponentsInChildren<TypewriterDialoguePackage.VisualEditor.DialogueGraphRunner>(true));
            }
        }
        dialogueRunners = dialogueRunnerList.ToArray();
        dialogueRunnerStates = new bool[dialogueRunners.Length];

        Debug.Log($"FlashbackManager: Entering flashback from '{originalScene.name}' to '{sceneName}'");

        // Fade out using existing FadeOutLoading system
        if (FadeOutLoading.Instance != null)
        {
            FadeOutLoading.Instance.FadeOut();
            yield return new WaitForSecondsRealtime(0.3f); // Wait for fade to complete
        }

        // Disable cameras from original scene
        for (int i = 0; i < originalCameras.Length; i++)
        {
            if (originalCameras[i] != null)
            {
                originalCameraStates[i] = originalCameras[i].enabled;
                originalCameras[i].enabled = false;
            }
        }

        // Disable audio listeners from original scene
        for (int i = 0; i < originalAudioListeners.Length; i++)
        {
            if (originalAudioListeners[i] != null)
            {
                originalAudioListenerStates[i] = originalAudioListeners[i].enabled;
                originalAudioListeners[i].enabled = false;
            }
        }

        // Disable camera control components from original scene
        for (int i = 0; i < cameraControlComponents.Length; i++)
        {
            if (cameraControlComponents[i] != null)
            {
                cameraControlStates[i] = cameraControlComponents[i].enabled;
                cameraControlComponents[i].enabled = false;
            }
        }

        // Disable colliders from original scene (save their enabled state)
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
            {
                colliderStates[i] = colliders[i].enabled;
                colliders[i].enabled = false;
            }
        }

        // Disable DialogueNPCTrigger components (save their enabled state and IsInteractable)
        for (int i = 0; i < dialogueTriggers.Length; i++)
        {
            if (dialogueTriggers[i] != null)
            {
                dialogueTriggerStates[i] = dialogueTriggers[i].enabled;
                dialogueTriggerInteractableStates[i] = dialogueTriggers[i].IsInteractable;
                dialogueTriggers[i].enabled = false;
            }
        }

        // Disable DialogueGraphRunner components (save their enabled state)
        for (int i = 0; i < dialogueRunners.Length; i++)
        {
            if (dialogueRunners[i] != null)
            {
                dialogueRunnerStates[i] = dialogueRunners[i].enabled;
                // Force stop any running dialogue to reset the static counter
                if (dialogueRunners[i].IsRunning)
                {
                    dialogueRunners[i].StopDialogue();
                    Debug.Log($"FlashbackManager: Force-stopped dialogue in {dialogueRunners[i].name}");
                }
                dialogueRunners[i].enabled = false;
            }
        }

        // Disable all root objects in original scene
        foreach (var root in originalSceneRoots)
        {
            if (root != null)
            {
                root.SetActive(false);
            }
        }

        // Load flashback scene additively
        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        while (!loadOperation.isDone)
        {
            yield return null;
        }

        // Get reference to flashback scene
        flashbackScene = SceneManager.GetSceneByName(sceneName);
        if (!flashbackScene.IsValid())
        {
            Debug.LogError($"FlashbackManager: Failed to load scene '{sceneName}'");
            isTransitioning = false;
            yield break;
        }

        // Set flashback scene as active
        SceneManager.SetActiveScene(flashbackScene);

        // Wait a moment for scene to initialize
        yield return new WaitForSecondsRealtime(fadeInDelay);

        // Fade in
        if (FadeOutLoading.Instance != null)
        {
            FadeOutLoading.Instance.FadeIn();
        }

        isInFlashback = true;
        isTransitioning = false;

        Debug.Log($"FlashbackManager: Flashback entered successfully");
    }

    private IEnumerator ExitFlashbackCoroutine()
    {
        isTransitioning = true;

        Debug.Log($"FlashbackManager: Exiting flashback, returning to '{originalScene.name}'");

        // Fade out
        if (FadeOutLoading.Instance != null)
        {
            FadeOutLoading.Instance.FadeOut();
            yield return new WaitForSecondsRealtime(0.3f); // Wait for fade to complete
        }

        // Unload flashback scene
        if (flashbackScene.IsValid())
        {
            AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(flashbackScene);
            while (!unloadOperation.isDone)
            {
                yield return null;
            }
        }

        // Re-enable original scene (restore original active states)
        for (int i = 0; i < originalSceneRoots.Length; i++)
        {
            if (originalSceneRoots[i] != null)
            {
                originalSceneRoots[i].SetActive(originalActiveStates[i]);
            }
        }

        // Restore camera states
        for (int i = 0; i < originalCameras.Length; i++)
        {
            if (originalCameras[i] != null)
            {
                originalCameras[i].enabled = originalCameraStates[i];
            }
        }

        // Restore audio listener states
        for (int i = 0; i < originalAudioListeners.Length; i++)
        {
            if (originalAudioListeners[i] != null)
            {
                originalAudioListeners[i].enabled = originalAudioListenerStates[i];
            }
        }

        // Restore camera control component states
        for (int i = 0; i < cameraControlComponents.Length; i++)
        {
            if (cameraControlComponents[i] != null)
            {
                cameraControlComponents[i].enabled = cameraControlStates[i];
            }
        }

        // Restore collider states (important for interactions)
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
            {
                colliders[i].enabled = colliderStates[i];
            }
        }

        // Restore DialogueNPCTrigger component states (important for NPC interactions)
        for (int i = 0; i < dialogueTriggers.Length; i++)
        {
            if (dialogueTriggers[i] != null)
            {
                dialogueTriggers[i].enabled = dialogueTriggerStates[i];
                dialogueTriggers[i].IsInteractable = dialogueTriggerInteractableStates[i];
            }
        }

        // Restore DialogueGraphRunner component states
        for (int i = 0; i < dialogueRunners.Length; i++)
        {
            if (dialogueRunners[i] != null)
            {
                dialogueRunners[i].enabled = dialogueRunnerStates[i];
                Debug.Log($"FlashbackManager: Restored DialogueGraphRunner {dialogueRunners[i].name} enabled={dialogueRunners[i].enabled}");
            }
        }

        // Debug: Check if any dialogue is stuck as running
        Debug.Log($"FlashbackManager: AnyDialogueRunning={TypewriterDialoguePackage.VisualEditor.DialogueGraphRunner.AnyDialogueRunning}");

        // Set original scene as active
        if (originalScene.IsValid())
        {
            SceneManager.SetActiveScene(originalScene);
        }

        // Wait one frame to ensure Unity has processed the collider state changes
        yield return null;

        // Force PlayerProximityScanner to rescan after restoring colliders
        var proximityScanner = PlayerProximityScanner.Instance;
        if (proximityScanner != null)
        {
            proximityScanner.ForceScan();
        }

        // Wait a moment for scene to initialize
        yield return new WaitForSecondsRealtime(fadeInDelay);

        // Fade in
        if (FadeOutLoading.Instance != null)
        {
            FadeOutLoading.Instance.FadeIn();
        }

        isInFlashback = false;
        isTransitioning = false;

        // Invoke event after flashback exit is complete
        onFlashbackExit?.Invoke();

        Debug.Log($"FlashbackManager: Returned to original scene successfully");
    }

    #endregion
}
