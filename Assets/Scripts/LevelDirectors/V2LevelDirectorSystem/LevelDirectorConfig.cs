using UnityEngine;

/// <summary>
/// Centralized configuration for the LevelDirector system.
///
/// This ScriptableObject replaces hardcoded values (scales, timeouts, speeds) with
/// configurable settings that can be tweaked per project or level.
///
/// Create an instance via: Right-click > Create > Game > Level Director Config
/// Place in Resources folder or assign directly to components.
///
/// SETTINGS:
/// - Character Settings: Scale and rotation for seated characters
/// - Movement Settings: Speeds, timeouts, and distance thresholds
/// - Timing Settings: Delays for events and auto-execution
/// - Debug Settings: Logging verbosity for debugging
/// </summary>
[CreateAssetMenu(fileName = "LevelDirectorConfig", menuName = "Game/Level Director Config")]
public class LevelDirectorConfig : ScriptableObject
{
    [Header("Character Settings")]
    [Tooltip("Default scale for seated characters")]
    public float defaultCharacterScale = 0.3636f;

    [Tooltip("Default rotation for seated characters (Euler angles)")]
    public Vector3 seatedRotation = new Vector3(0, 90, 0);

    [Header("Movement Settings")]
    [Tooltip("Default speed for direct (non-NavMesh) movement")]
    public float directMovementSpeed = 3f;

    [Tooltip("Timeout for direct movement in seconds")]
    public float directMovementTimeout = 2f;

    [Tooltip("Default arrival distance threshold")]
    public float defaultArrivalDistance = 0.25f;

    [Tooltip("Maximum time to wait for NavMesh registration")]
    public float navmeshRegistrationTimeout = 1f;

    [Header("Timing Settings")]
    [Tooltip("Delay after UnityEvent execution before considering complete")]
    public float eventCompletionWait = 0.1f;

    [Tooltip("Default delay before auto-executing next scene")]
    public float defaultAutoExecuteDelay = 0f;

    [Header("Debug Settings")]
    [Tooltip("Enable verbose debug logging")]
    public bool enableVerboseLogging = true;

    [Tooltip("Log execution steps")]
    public bool logExecutionSteps = true;

    [Tooltip("Log seat check state changes")]
    public bool logSeatChecks = true;
}
