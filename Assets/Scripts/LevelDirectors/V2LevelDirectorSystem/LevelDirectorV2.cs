using UnityEngine;
using LevelDirectorSystem;

/// <summary>
/// Unified Level Director V2 - Combines SceneSequencer, SeatCheckSystem, and supporting components
/// into a single easy-to-use interface. Maintains backward compatibility with the original LevelDirector
/// while using the new modular ScriptableObject-based architecture.
///
/// This is the recommended replacement for the original LevelDirector.cs.
/// </summary>
public class LevelDirectorV2 : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private LevelDirectorConfig config;

    [Header("Global References")]
    [SerializeField] private GameObject player;
    [SerializeField] private NPC uncleNPC;

    [Header("Scene Data (ScriptableObjects)")]
    [Tooltip("List of SceneDataSO assets for this level")]
    [SerializeField] private SceneDataSO[] sceneDataArray;

    [Header("Runtime Settings")]
    [SerializeField] private int activeSceneIndex = 0;
    [SerializeField] private bool playFirstSceneOnStart = false;

    // Component references
    private SceneSequencer sequencer;
    private SeatCheckSystem seatCheckSystem;
    private NPCMovementController movementController;
    private SeatManagerBridge seatManagerBridge;

    // Legacy support for old SceneData format
    [Header("Legacy Support (Deprecated)")]
    [Tooltip("Enable to support the old SceneData format from LevelDirector.cs")]
    [SerializeField] private bool enableLegacySupport = false;

    private void Awake()
    {
        // Load default config if not assigned
        if (config == null)
        {
            config = Resources.Load<LevelDirectorConfig>("LevelDirectorConfig");
        }

        // Get or add required components
        sequencer = GetComponent<SceneSequencer>();
        seatCheckSystem = GetComponent<SeatCheckSystem>();
        movementController = GetComponent<NPCMovementController>();
        seatManagerBridge = GetComponent<SeatManagerBridge>();

        if (sequencer == null)
        {
            sequencer = gameObject.AddComponent<SceneSequencer>();
        }
        if (seatCheckSystem == null)
        {
            seatCheckSystem = gameObject.AddComponent<SeatCheckSystem>();
        }
        if (movementController == null)
        {
            movementController = gameObject.AddComponent<NPCMovementController>();
        }
        if (seatManagerBridge == null)
        {
            seatManagerBridge = gameObject.AddComponent<SeatManagerBridge>();
        }

        // Configure components
        sequencer.SetConfig(config);
        sequencer.SetPlayer(player);
        seatCheckSystem.SetConfig(config);
        seatCheckSystem.SetPlayer(player);

        // Load scene data from ScriptableObjects
        if (sceneDataArray != null)
        {
            foreach (var sceneData in sceneDataArray)
            {
                if (sceneData != null)
                {
                    sequencer.AddSceneData(sceneData);
                    seatCheckSystem.AddSceneData(sceneData);
                }
            }
        }
    }

    void Start()
    {
        // Start uncle NPC following if assigned
        if (uncleNPC != null)
        {
            uncleNPC.StartFollowingPlayer();
        }
        else if (config != null && config.enableVerboseLogging)
        {
            Debug.LogWarning("LevelDirectorV2: uncle NPC not assigned");
        }

        // Auto-play first scene if enabled
        if (playFirstSceneOnStart && sceneDataArray != null && sceneDataArray.Length > 0)
        {
            activeSceneIndex = 0;
            ExecuteScene(activeSceneIndex);
        }
    }

    #region Scene Execution Methods (Public API)

    /// <summary>
    /// Execute a specific scene by index.
    /// </summary>
    public void ExecuteScene(int sceneIndex)
    {
        sequencer.ExecuteScene(sceneIndex);
    }

    /// <summary>
    /// Execute a specific scene by name.
    /// </summary>
    public void ExecuteSceneByName(string sceneName)
    {
        sequencer.ExecuteSceneByName(sceneName);
    }

    /// <summary>
    /// Execute a SceneDataSO directly.
    /// </summary>
    public void ExecuteScene(SceneDataSO sceneData)
    {
        sequencer.ExecuteScene(sceneData);
    }

    /// <summary>
    /// Execute the currently active scene.
    /// </summary>
    public void ExecuteActiveScene()
    {
        sequencer.ExecuteActiveScene();
    }

    /// <summary>
    /// Execute the next scene in the data list.
    /// </summary>
    public void ExecuteNextScene()
    {
        sequencer.ExecuteNextScene();
    }

    /// <summary>
    /// Execute the previous scene in the data list.
    /// </summary>
    public void ExecutePreviousScene()
    {
        sequencer.ExecutePreviousScene();
    }

    /// <summary>
    /// Reset to the first scene and execute it.
    /// </summary>
    public void ExecuteFirstScene()
    {
        sequencer.ExecuteFirstScene();
    }

    /// <summary>
    /// Wrapper method for Unity Events to execute scene by index.
    /// </summary>
    public void ExecuteSceneInt(int sceneIndex)
    {
        ExecuteScene(sceneIndex);
    }

    #endregion

    #region Utility Methods

    /// <summary>
    /// Resets all seat check states.
    /// </summary>
    public void ResetSeatChecks()
    {
        seatCheckSystem.ResetSeatChecks();
    }

    /// <summary>
    /// Add a SceneDataSO at runtime.
    /// </summary>
    public void AddSceneData(SceneDataSO sceneData)
    {
        sequencer.AddSceneData(sceneData);
        seatCheckSystem.AddSceneData(sceneData);
    }

    /// <summary>
    /// Remove a SceneDataSO by index.
    /// </summary>
    public void RemoveSceneData(int index)
    {
        sequencer.RemoveSceneData(index);
        seatCheckSystem.RemoveSceneData(index);
    }

    /// <summary>
    /// Clear all scene data.
    /// </summary>
    public void ClearSceneData()
    {
        sequencer.ClearSceneData();
        seatCheckSystem.ClearSceneData();
    }

    #endregion

    #region Properties

    public int SceneCount => sequencer.SceneCount;
    public int ActiveSceneIndex => activeSceneIndex;
    public bool IsSceneExecuting => sequencer.IsSceneExecuting;
    public SceneSequencer Sequencer => sequencer;
    public SeatCheckSystem SeatCheckSystem => seatCheckSystem;

    #endregion
}

#if UNITY_EDITOR
/// <summary>
/// Editor extensions for LevelDirectorV2 to improve Inspector usability.
/// </summary>
[UnityEditor.CustomEditor(typeof(LevelDirectorV2))]
public class LevelDirectorV2Editor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        LevelDirectorV2 director = (LevelDirectorV2)target;

        UnityEditor.EditorGUILayout.HelpBox(
            "LevelDirector V2 uses ScriptableObject-based scene data for better reusability and data-driven branching.",
            UnityEditor.MessageType.Info);

        UnityEditor.EditorGUILayout.Space();

        // Draw default inspector
        DrawDefaultInspector();

        UnityEditor.EditorGUILayout.Space();

        // Quick actions section
        UnityEditor.EditorGUILayout.LabelField("Quick Actions", UnityEditor.EditorStyles.boldLabel);

        if (GUILayout.Button("Reset All Seat Checks"))
        {
            director.ResetSeatChecks();
        }

        if (GUILayout.Button("Execute First Scene"))
        {
            director.ExecuteFirstScene();
        }

        if (GUILayout.Button("Execute Next Scene"))
        {
            director.ExecuteNextScene();
        }

        // Status display
        UnityEditor.EditorGUILayout.Space();
        UnityEditor.EditorGUILayout.LabelField("Status", UnityEditor.EditorStyles.boldLabel);
        UnityEditor.EditorGUILayout.LabelField($"Scene Count: {director.SceneCount}");
        UnityEditor.EditorGUILayout.LabelField($"Active Scene Index: {director.ActiveSceneIndex}");
        UnityEditor.EditorGUILayout.LabelField($"Is Executing: {director.IsSceneExecuting}");
    }
}
#endif
