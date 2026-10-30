using UnityEngine;
using UnityEngine.Events;

namespace Storyline
{
    /// <summary>
    /// States for NPC storyline progression
    /// </summary>
    public enum StoryState
    {
        Idle,
        MovingToDestination,
        AtDestination,
        WaitingForPlayer,
        FollowingPlayer,
        Obstructed,
        Dialogue
    }

    /// <summary>
    /// Event data for storyline state changes
    /// </summary>
    public class StoryStateChangeEvent
    {
        public StoryState previousState;
        public StoryState newState;
        public GameObject npc;
    }

    /// <summary>
    /// Types of endings available
    /// </summary>
    public enum EndingType
    {
        Good,
        Bad,
        Neutral
    }

    /// <summary>
    /// Different POVs that can be unlocked
    /// </summary>
    public enum POVType
    {
        Player,
        Elderly,
        Companion,
        Villain
    }

    /// <summary>
    /// Result of a minigame
    /// </summary>
    public enum MinigameResult
    {
        Won,
        Lost,
        Skipped
    }
}
