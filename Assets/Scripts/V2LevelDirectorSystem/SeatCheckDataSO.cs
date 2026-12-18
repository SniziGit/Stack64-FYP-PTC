using UnityEngine;
using UnityEngine.Events;

namespace LevelDirectorSystem
{
    // SeatCheckData and SeatCheckTrigger are defined in the original LevelDirector.cs
    // This file only contains extensions for the new system

    /// <summary>
    /// Extension methods for SeatCheckData to support the new system.
    /// </summary>
    public static class SeatCheckDataExtensions
    {
        /// <summary>
        /// Resets the runtime state of this check.
        /// </summary>
        public static void ResetRuntimeState(this SeatCheckData check)
        {
            if (check != null)
            {
                check.hasTriggered = false;
                check.wasSeated = false;
                check.wasSeatedInitialized = false;
            }
        }
    }
}
