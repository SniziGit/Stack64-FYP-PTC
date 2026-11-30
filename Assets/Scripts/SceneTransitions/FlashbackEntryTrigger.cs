using UnityEngine;

/// <summary>
/// Modular component for triggering flashback entry to a specific scene.
/// Attach this to any GameObject to enable entering a flashback scene.
/// Can be used with click, trigger, or UnityEvent.
/// </summary>
public class FlashbackEntryTrigger : MonoBehaviour
{
    [Header("Flashback Scene")]
    [Tooltip("Name of the flashback scene to load")]
    [SerializeField] private string flashbackSceneName = "ElderlyBusStop";

    [Header("Trigger Settings")]
    [Tooltip("If true, enter flashback when this GameObject is clicked (requires Collider)")]
    [SerializeField] private bool enterOnClick = false;

    [Tooltip("If true, enter flashback when player enters this trigger (requires Collider with IsTrigger)")]
    [SerializeField] private bool enterOnTriggerEnter = false;

    [Tooltip("Tag to detect for trigger enter (e.g., 'Player')")]
    [SerializeField] private string playerTag = "Player";

    private void OnMouseDown()
    {
        if (enterOnClick)
        {
            EnterFlashback();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (enterOnTriggerEnter && other.CompareTag(playerTag))
        {
            EnterFlashback();
        }
    }

    /// <summary>
    /// Enter the configured flashback scene.
    /// Call this from UnityEvent.
    /// </summary>
    public void EnterFlashback()
    {
        if (FlashbackManager.Instance != null)
        {
            FlashbackManager.Instance.EnterFlashback(flashbackSceneName);
        }
        else
        {
            Debug.LogWarning("FlashbackEntryTrigger: FlashbackManager instance not found!");
        }
    }

    /// <summary>
    /// Enter a specific flashback scene (overrides the configured scene name).
    /// Call this from UnityEvent or code.
    /// </summary>
    public void EnterFlashback(string sceneName)
    {
        if (FlashbackManager.Instance != null)
        {
            FlashbackManager.Instance.EnterFlashback(sceneName);
        }
        else
        {
            Debug.LogWarning("FlashbackEntryTrigger: FlashbackManager instance not found!");
        }
    }

    /// <summary>
    /// Set the flashback scene name at runtime.
    /// </summary>
    public void SetFlashbackScene(string sceneName)
    {
        flashbackSceneName = sceneName;
    }

    /// <summary>
    /// Get the current configured flashback scene name.
    /// </summary>
    public string GetFlashbackScene()
    {
        return flashbackSceneName;
    }
}
