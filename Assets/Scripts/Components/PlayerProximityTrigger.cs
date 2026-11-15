using UnityEngine;

/// <summary>
/// Base class for components that react to the player entering/leaving
/// a trigger proximity zone. Handles both 3D and 2D trigger callbacks,
/// player detection by tag, and Player component caching.
///
/// Inherit and override OnPlayerEnterRange/OnPlayerExitRange.
/// </summary>
public abstract class PlayerProximityTrigger : MonoBehaviour
{
    /// <summary>Whether the player is currently inside the trigger zone</summary>
    protected bool playerInRange;

    /// <summary>The Player inside the zone (cached on enter). Assign in inspector to skip lookup.</summary>
    [SerializeField] protected Player player;

    /// <summary>Called when the player enters the trigger zone</summary>
    protected virtual void OnPlayerEnterRange() { }

    /// <summary>Called when the player exits the trigger zone</summary>
    protected virtual void OnPlayerExitRange() { }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            if (player == null)
                player = other.GetComponent<Player>();
            OnPlayerEnterRange();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            OnPlayerExitRange();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = true;
            if (player == null)
                player = collision.GetComponent<Player>();
            OnPlayerEnterRange();
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = false;
            OnPlayerExitRange();
        }
    }
}
