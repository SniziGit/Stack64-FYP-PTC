using UnityEngine;

/// <summary>
/// Generic singleton base class for manager scripts.
/// Handles duplicate-instance destruction and optional cross-scene persistence.
///
/// Usage:
/// - Inherit: public class MyManager : Singleton<MyManager>
/// - Remove any custom Instance field and Awake singleton boilerplate.
/// - Override Awake/OnDestroy and call base first when additional logic is needed.
/// - Override PersistAcrossScenes => true for managers that must survive scene loads.
/// </summary>
public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>
{
    /// <summary>
    /// The single instance of this manager.
    /// Safe to compare against null even after the object is destroyed.
    /// </summary>
    public static T Instance { get; private set; }

    /// <summary>
    /// Whether this instance persists across scene loads.
    /// Override to true for global managers (e.g. GameManager).
    /// Defaults to false so managers stay scoped to their scene.
    /// </summary>
    protected virtual bool PersistAcrossScenes => false;

    protected virtual void Awake()
    {
        // Check if existing instance is destroyed (stale reference from previous scene)
        if (Instance != null && !Instance.gameObject)
        {
            Instance = null;
        }

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = (T)this;

        if (PersistAcrossScenes)
        {
            DontDestroyOnLoad(gameObject);
        }
    }

    protected virtual void OnDestroy()
    {
        // Always clear the instance if this is the one being destroyed
        // This ensures scene-specific singletons don't leave stale references
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
