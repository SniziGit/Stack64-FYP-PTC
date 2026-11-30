using UnityEngine;

/// <summary>
/// Modular component for triggering flashback exit from any GameObject.
/// Attach this to any object in a flashback scene to enable UnityEvent-based exit.
/// Automatically finds the FlashbackManager singleton at runtime.
/// </summary>
public class FlashbackExitTrigger : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("If true, exit flashback when this GameObject is clicked (requires Collider)")]
    [SerializeField] private bool exitOnClick = false;

    [Tooltip("If true, exit flashback when player enters this trigger (requires Collider with IsTrigger)")]
    [SerializeField] private bool exitOnTriggerEnter = false;

    [Tooltip("Tag to detect for trigger enter (e.g., 'Player')")]
    [SerializeField] private string playerTag = "Player";

    private void OnMouseDown()
    {
        if (exitOnClick)
        {
            ExitFlashback();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (exitOnTriggerEnter && other.CompareTag(playerTag))
        {
            ExitFlashback();
        }
    }

    /// <summary>
    /// Call this method from UnityEvent to exit the flashback.
    /// </summary>
    public void ExitFlashback()
    {
        if (FlashbackManager.Instance != null)
        {
            FlashbackManager.Instance.ExitFlashback();
        }
        else
        {
            Debug.LogWarning("FlashbackExitTrigger: FlashbackManager instance not found!");
        }
    }

    /// <summary>
    /// Check if currently in a flashback state.
    /// </summary>
    public bool IsInFlashback()
    {
        return FlashbackManager.Instance != null && FlashbackManager.Instance.IsInFlashback();
    }
}
