using UnityEngine;
using TMPro;
using System;
using Unity.Cinemachine;
using TypewriterDialoguePackage.VisualEditor;
using UnityEngine.Events;

/// <summary>
/// Base class for all minigames, providing common functionality:
/// - Camera switching between gameplay and main view
/// - Timer management with UI display
/// - Player state management (enable/disable, movement control)
/// - Minigame trigger validation
///
/// Inherit from this class to create new minigames with consistent behavior.
/// </summary>
public abstract class   MiniGameBase : MonoBehaviour
{
    [Header("Player References")]
    [Tooltip("Reference to the player GameObject")]
    [SerializeField] protected GameObject player;

    [Tooltip("Reference to the interaction indicator GameObject")]
    [SerializeField] protected GameObject interactionIndicator;

    [Tooltip("Reference to the trigger that starts the minigame")]
    [SerializeField] protected GameObject miniGameTrigger;

    [Tooltip("Index of minigame camera in CinemachineCameraManager")]
    [SerializeField] protected int miniGameCameraIndex;

    [Header("Timer Settings")]
    [Tooltip("Duration of the minigame in seconds")]
    [SerializeField] protected float gameTime = 30f;

    [Tooltip("Canvas for minigame UI")]
    [SerializeField] protected GameObject miniGameCanvas;

    [Tooltip("Text component to display timer")]
    [SerializeField] protected TextMeshProUGUI timerText;

    [Header("Events")]
    [Tooltip("Invoked when the minigame ends")]
    [SerializeField] protected UnityEvent onMinigameEnd;

    [Tooltip("Invoked when the minigame is won")]
    [SerializeField] protected UnityEvent onMinigameWin;

    [Tooltip("Invoked when the minigame is lost")]
    [SerializeField] protected UnityEvent onMinigameLose;

    // Internal state
    protected float currentTime;
    protected bool gameActive;
    protected bool timerPaused;

    /// <summary>
    /// Whether a minigame is currently active
    /// </summary>
    public bool IsGameActive => gameActive;

    /// <summary>
    /// Override this to perform minigame-specific initialization
    /// Called when the minigame starts
    /// </summary>
    protected abstract void OnMinigameStart();
    /// <summary>
    /// Override this to perform minigame-specific cleanup
    /// Called when the minigame ends
    /// </summary>
    protected abstract void OnMinigameEnd();

    /// <summary>
    /// Override this to perform per-frame minigame logic
    /// Called every frame while the minigame is active
    /// </summary>
    protected abstract void OnMinigameUpdate();

    /// <summary>
    /// Event fired when timer reaches zero
    /// Subclasses can subscribe to this for custom timeout behavior
    /// </summary>
    public event Action OnTimeUp;

    /// <summary>
    /// Whether the minigame was won
    /// Subclasses can set this to control post-game behavior
    /// </summary>
    protected bool gameWon;

    protected virtual void Awake()
    {
        // Allow subclasses to override camera indices in Awake
    }

    protected virtual void Start()
    {
    }

    protected virtual void Update()
    {
        if (gameActive)
        {
            UpdateTimer();
            OnMinigameUpdate();
        }
    }

    /// <summary>
    /// Starts the minigame
    /// Call this from dialogue or interaction events
    /// </summary>
    public void StartMinigame()
    {
        // Suppress dialogue camera reset to prevent race condition
        // Dialogue will end and try to reset to camera 0, but we want minigame camera
        DialogueGraphRunner dialogueRunner = FindAnyObjectByType<DialogueGraphRunner>();
        if (dialogueRunner != null)
        {
            dialogueRunner.SuppressCameraReset();
        }

        var cameraManager = CinemachineCameraManager.Find();
        cameraManager?.SwitchToCamera(miniGameCameraIndex);
        // Check if level has concluded (timer ran out)
        var levelManager = LevelManager.Find();
        if (levelManager != null && levelManager.IsLevelConcluded)
        {
            Debug.LogWarning("Cannot start minigame: Level timer has run out!");
            return;
        }

        InitializeMinigameState();
        OnMinigameStart();
    }

    /// <summary>
    /// Ends the minigame and restores game state
    /// </summary>
    public void EndMinigame()
    {
        gameActive = false;

        // Invoke win/lose events based on gameWon state
        if (gameWon)
        {
            onMinigameWin?.Invoke();
        }
        else
        {
            onMinigameLose?.Invoke();
        }

        onMinigameEnd?.Invoke();
        RestoreGameState();
        OnMinigameEnd();
    }

    /// <summary>
    /// Sets up initial state for minigame
    /// Disables player, switches camera, enables UI
    /// </summary>
    private void InitializeMinigameState()
    {
        // Reset win state
        gameWon = false;

        // Switch to minigame camera using CinemachineCameraManager
        var cameraManager = CinemachineCameraManager.Find();
        if (cameraManager != null)
        {
            cameraManager.SwitchToCamera(miniGameCameraIndex);
        }
        else
        {
            Debug.LogWarning("MiniGameBase: CinemachineCameraManager not found!");
        }

        // Disable player controls and hide interaction indicators
        if (player != null)
        {
            player.SetActive(false);
            Player playerScript = player.GetComponent<Player>();
            if (playerScript != null) playerScript.canMove = false;
        }

        if (interactionIndicator != null) interactionIndicator.SetActive(false);
        if (miniGameTrigger != null) miniGameTrigger.SetActive(false);

        // Enable minigame UI
        if (miniGameCanvas != null) miniGameCanvas.SetActive(true);

        // Initialize timer
        currentTime = gameTime;
        gameActive = true;
    }

    /// <summary>
    /// Restores game state after minigame ends
    /// Re-enables player, switches back to main camera, hides UI
    /// </summary>
    private void RestoreGameState()
    {
        // Switch back to main camera using CinemachineCameraManager
        var cameraManager = CinemachineCameraManager.Find();
        if (cameraManager != null)
        {
            cameraManager.SwitchToCamera(0);
        }
        else
        {
            Debug.LogWarning("MiniGameBase: CinemachineCameraManager not found!");
        }

        // Re-enable player and controls
        if (player != null)
        {
            player.SetActive(true);
            Player playerScript = player.GetComponent<Player>();
            if (playerScript != null)
            {
                playerScript.canMove = true;
                playerScript.externalControl = false;
            }
        }

        // Re-enable interaction indicator
        if (interactionIndicator != null) interactionIndicator.SetActive(true);

        // Hide minigame UI
        if (miniGameCanvas != null) miniGameCanvas.SetActive(false);
    }

    /// <summary>
    /// Updates timer and handles timeout
    /// </summary>
    private void UpdateTimer()
    {
        if (timerPaused) return;

        currentTime -= Time.deltaTime;

        // Update UI display
        if (timerText != null)
        {
            int seconds = Mathf.FloorToInt(currentTime);
            int milliseconds = Mathf.FloorToInt((currentTime - seconds) * 100);
            timerText.text = $"{seconds}:{milliseconds:00}";
        }

        // Check for timeout
        if (currentTime <= 0)
        {
            currentTime = 0;
            OnTimeUp?.Invoke();
            EndMinigame();
        }
    }

    /// <summary>
    /// Gets remaining time in seconds
    /// Useful for minigame-specific logic based on time
    /// </summary>
    public float GetRemainingTime()
    {
        return currentTime;
    }

    /// <summary>
    /// Manually set the remaining time
    /// Useful for time bonuses or penalties
    /// </summary>
    public void SetRemainingTime(float time)
    {
        currentTime = Mathf.Clamp(time, 0, gameTime);
    }
}
