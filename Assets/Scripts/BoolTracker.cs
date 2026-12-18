using UnityEngine;
using Storyline;
using System.Collections.Generic;

/// <summary>
/// Per-level boolean flags (e.g. BusStation_stoppedBoys).
/// Facade over GameStateTracker's flag store so existing call sites
/// (BoolTracker.BusStation_* and serialized references) keep working.
/// Falls back to a local store only when GameStateTracker doesn't exist
/// (e.g. test scenes without GameManager).
/// LevelManager clears these flags at each level start.
/// </summary>
public class BoolTracker : MonoBehaviour
{
    // Fallback store for scenes without GameStateTracker
    private readonly Dictionary<string, bool> localFlags = new Dictionary<string, bool>();

    /// <summary>
    /// Find the BoolTracker in the current scene
    /// </summary>
    public static BoolTracker Find()
    {
        return FindFirstObjectByType<BoolTracker>();
    }

    public bool BusStation_helpedElderly
    {
        get => GetFlag(nameof(BusStation_helpedElderly));
        set => SetFlag(nameof(BusStation_helpedElderly), value);
    }

    public bool BusStation_stoppedBoys
    {
        get => GetFlag(nameof(BusStation_stoppedBoys));
        set => SetFlag(nameof(BusStation_stoppedBoys), value);
    }

    public bool BusStation_elderlySatOnLeftSeats
    {
        get => GetFlag(nameof(BusStation_elderlySatOnLeftSeats));
        set => SetFlag(nameof(BusStation_elderlySatOnLeftSeats), value);
    }

    public bool BusStation_elderlySatOnRightSeats
    {
        get => GetFlag(nameof(BusStation_elderlySatOnRightSeats));
        set => SetFlag(nameof(BusStation_elderlySatOnRightSeats), value);
    }

    private bool GetFlag(string name)
    {
        if (GameStateTracker.Instance != null)
            return GameStateTracker.Instance.GetFlag(name);

        return localFlags.TryGetValue(name, out bool value) && value;
    }

    /// <summary>
    /// Public method to get flag value by name. Used by Condition system.
    /// </summary>
    public bool GetFlagValue(string name)
    {
        return GetFlag(name);
    }

    private void SetFlag(string name, bool value)
    {
        if (GameStateTracker.Instance != null)
        {
            GameStateTracker.Instance.SetFlag(name, value);
        }
        else
        {
            localFlags[name] = value;
        }
    }

    /// <summary>
    /// Clears the local fallback flags. Shared flags are cleared via
    /// GameStateTracker.ClearFlags() (called by LevelManager).
    /// </summary>
    public void ResetLocalFlags()
    {
        localFlags.Clear();
    }
}
