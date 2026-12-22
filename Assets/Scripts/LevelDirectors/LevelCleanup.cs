using UnityEngine;
using Storyline;

/// <summary>
/// Shared level-shutdown routines used when a level ends (timer expiry,
/// minigame victory, etc.). Centralizes the FindObjectsByType sweeps that
/// were previously duplicated inside LevelManager.
/// </summary>
public static class LevelCleanup
{
    /// <summary>
    /// Force-ends every active minigame, restoring game state for each.
    /// </summary>
    public static void StopAllMinigames()
    {
        MiniGameBase[] allMinigames = Object.FindObjectsByType<MiniGameBase>(FindObjectsSortMode.None);
        foreach (var minigame in allMinigames)
        {
            if (minigame != null)
            {
                minigame.EndMinigame();
                Debug.Log($"Stopped minigame: {minigame.name}");
            }
        }
    }

    /// <summary>
    /// Stops every follower: both NPCFollow components and legacy NPC follow flags.
    /// </summary>
    public static void StopAllFollowers()
    {
        NPCFollow[] allFollowers = Object.FindObjectsByType<NPCFollow>(FindObjectsSortMode.None);
        foreach (var follower in allFollowers)
        {
            follower.StopFollowing();
        }

        NPC[] allNPCs = Object.FindObjectsByType<NPC>(FindObjectsSortMode.None);
        foreach (var npc in allNPCs)
        {
            npc.StopFollowingPlayer();
        }
    }

    /// <summary>
    /// Stops every WaypointPatrol that is currently patrolling.
    /// </summary>
    public static void StopAllPatrols()
    {
        WaypointPatrol[] allPatrols = Object.FindObjectsByType<WaypointPatrol>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var patrol in allPatrols)
        {
            if (patrol != null && patrol.IsPatrolling)
            {
                patrol.StopPatrol();
                Debug.Log($"Stopped patrol for: {patrol.name}");
            }
        }
    }

    /// <summary>
    /// Stands up every seated character on the given benches.
    /// </summary>
    public static void StandUpAll(SitInteraction[] benches)
    {
        SeatManager seatManager = SeatManager.Instance;
        if (seatManager != null)
        {
            seatManager.StandUpAll();
            return;
        }

        if (benches == null)
            return;

        foreach (var bench in benches)
        {
            if (bench == null)
                continue;

            for (int i = 0; i < bench.TotalSeats; i++)
            {
                bench.StandUp(i);
            }
        }
    }

    /// <summary>
    /// Disables seat interaction on the given benches.
    /// </summary>
    public static void DisableBenches(SitInteraction[] benches)
    {
        SeatManager seatManager = SeatManager.Instance;
        if (seatManager != null)
        {
            seatManager.DisableAllBenches();
            return;
        }

        if (benches == null)
            return;

        foreach (var bench in benches)
        {
            if (bench != null)
            {
                bench.enabled = false;
            }
        }
    }

    /// <summary>
    /// Disables all registered NPC storyline controllers.
    /// </summary>
    public static void DisableAllStorylines()
    {
        var storylineManager = StorylineManager.Find();
        if (storylineManager == null)
            return;

        var controllers = storylineManager.GetAllNPCControllers();
        foreach (var controller in controllers)
        {
            if (controller != null)
            {
                controller.enabled = false;
            }
        }
    }
}
