using UnityEngine;
using TMPro;
using System;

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

    [Header("Camera References")]
    [Tooltip("Main game camera (Cinemachine)")]
    [SerializeField] protected GameObject mainCamera;

    [Tooltip("Camera for this specific minigame")]
    [SerializeField] protected GameObject miniGameCamera;

    [Header("Timer Settings")]
    [Tooltip("Duration of the minigame in seconds")]
    [SerializeField] protected float gameTime = 30f;

    [Tooltip("Canvas for minigame UI")]
    [SerializeField] protected GameObject miniGameCanvas;

    [Tooltip("Text component to display timer")]
    [SerializeField] protected TextMeshProUGUI timerText;

    // Internal state
    protected float currentTime;
    protected bool gameActive;
    private BoxCollider triggerCollider;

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

    protected virtual void Start()
    {
        // Cache trigger collider for position checking
        if (miniGameTrigger != null)
        {
            triggerCollider = miniGameTrigger.GetComponent<BoxCollider>();
        }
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
    /// Starts the minigame if player is within trigger bounds
    /// Call this from dialogue or interaction events
    /// </summary>
    public void StartMinigame()
    {
        if (!ValidatePlayerPosition())
        {
            Debug.LogWarning("Player is not in trigger bounds, cannot start minigame");
            return;
        }

        InitializeMinigameState();
        OnMinigameStart();
    }

    /// <summary>
    /// Ends the minigame and restores game state
    /// </summary>
    protected void EndMinigame()
    {
        gameActive = false;
        RestoreGameState();
        OnMinigameEnd();
    }

    /// <summary>
    /// Checks if player is within the minigame trigger bounds
    /// </summary>
    protected bool ValidatePlayerPosition()
    {
        if (triggerCollider == null || player == null)
            return false;

        Bounds bounds = triggerCollider.bounds;
        return bounds.Contains(player.transform.position);
    }

    /// <summary>
    /// Sets up initial state for minigame
    /// Disables player, switches camera, enables UI
    /// </summary>
    private void InitializeMinigameState()
    {
        // Disable main game camera and enable minigame camera
        if (mainCamera != null) mainCamera.SetActive(false);
        if (miniGameCamera != null) miniGameCamera.SetActive(true);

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
        // Switch back to main camera
        if (mainCamera != null) mainCamera.SetActive(true);
        if (miniGameCamera != null) miniGameCamera.SetActive(false);

        // Re-enable player and controls
        if (player != null)
        {
            player.SetActive(true);
            Player playerScript = player.GetComponent<Player>();
            if (playerScript != null) playerScript.canMove = true;
        }

        // Re-enable interaction elements
        if (interactionIndicator != null) interactionIndicator.SetActive(true);
        if (miniGameTrigger != null) miniGameTrigger.SetActive(true);

        // Hide minigame UI
        if (miniGameCanvas != null) miniGameCanvas.SetActive(false);
    }

    /// <summary>
    /// Updates timer and handles timeout
    /// </summary>
    private void UpdateTimer()
    {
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
