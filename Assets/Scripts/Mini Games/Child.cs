using UnityEngine;

/// <summary>
/// Child character for the catch children minigame.
/// Now uses WaypointPatrol component for navigation instead of custom logic.
/// This script is now a lightweight wrapper for child-specific behavior.
/// </summary>
[RequireComponent(typeof(WaypointPatrol))]
public class Child : MonoBehaviour
{
    private WaypointPatrol waypointPatrol;

    private void Awake()
    {
        waypointPatrol = GetComponent<WaypointPatrol>();
    }

    /// <summary>
    /// Starts patrolling along the given waypoint path
    /// Delegates to WaypointPatrol component
    /// </summary>
    public void StartPatrol(Transform[] path)
    {
        if (waypointPatrol != null)
        {
            waypointPatrol.StartPatrol(path);
        }
    }

    /// <summary>
    /// Resets the child to the closest waypoint
    /// Delegates to WaypointPatrol component
    /// </summary>
    public void ResetToClosestWaypoint()
    {
        if (waypointPatrol != null)
        {
            waypointPatrol.ResetToClosestWaypoint();
        }
    }
}
