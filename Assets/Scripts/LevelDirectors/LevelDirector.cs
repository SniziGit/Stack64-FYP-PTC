using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using TypewriterDialoguePackage.VisualEditor;

/// <summary>
/// LevelDirector is the component for scene sequencing in a level.
/// It manages a list of SceneData entries that can move NPCs (NavMesh or
/// direct), seat NPCs, fire UnityEvents, and watch for seat occupancy changes.
/// Scenes are executed by index/name via code or UnityEvents.
///
/// Ending cutscenes are handled separately by CutsceneDirector (and its
/// level-specific subclasses like Level1Director).
///
/// The implementation is split across internal helper classes
/// (SceneSequenceRunner, SeatConditionMonitor) - add and configure only this component.
/// </summary>
public class LevelDirector : MonoBehaviour
{
    [Header("Scene Sequencing")]
    [SerializeField] internal List<SceneData> sceneDataList = new List<SceneData>();
    [SerializeField] internal int activeSceneIndex = 0;
    [SerializeField] private bool playFirstSceneOnStart = false;

    [Header("Global References")]
    [SerializeField] internal DialogueGraphRunner dialogueGraphRunner;
    [SerializeField] internal GameObject Player;

    [Header("Follow on Start")]
    [Tooltip("NPC follow the player from scene start")]
    [SerializeField] internal NPC uncleNPC;

    private SceneSequenceRunner sequenceRunner;
    private SeatConditionMonitor seatMonitor;

    private void Awake()
    {
        sequenceRunner = new SceneSequenceRunner(this);
        seatMonitor = new SeatConditionMonitor(this);
    }

    private void Update()
    {
        seatMonitor.Check();
    }

    void Start()
    {
        if (uncleNPC != null)
        {
            uncleNPC.StartFollowingPlayer();
        }
        else
        {
            Debug.LogWarning("LevelDirector: uncle NPC not assigned");
        }

        if (playFirstSceneOnStart && sceneDataList != null && sceneDataList.Count > 0)
        {
            sequenceRunner.PlayFirstScene();
        }
    }

    #region Scene Execution API

    /// <summary>
    /// Execute a specific scene by index.
    /// </summary>
    public void ExecuteScene(int sceneIndex) => sequenceRunner.ExecuteScene(sceneIndex);

    /// <summary>
    /// Execute a specific scene by name.
    /// </summary>
    public void ExecuteSceneByName(string sceneName) => sequenceRunner.ExecuteSceneByName(sceneName);

    /// <summary>
    /// Execute the currently active scene.
    /// </summary>
    public void ExecuteActiveScene() => sequenceRunner.ExecuteActiveScene();

    /// <summary>
    /// Execute the next scene in the data list.
    /// </summary>
    public void ExecuteNextScene() => sequenceRunner.ExecuteNextScene();

    /// <summary>
    /// Execute the previous scene in the data list.
    /// </summary>
    public void ExecutePreviousScene() => sequenceRunner.ExecutePreviousScene();

    /// <summary>
    /// Reset to the first scene and execute it.
    /// </summary>
    public void ExecuteFirstScene() => sequenceRunner.ExecuteFirstScene();

    /// <summary>
    /// Wrapper method for Unity Events to execute scene by index.
    /// </summary>
    public void ExecuteSceneInt(int sceneIndex) => ExecuteScene(sceneIndex);

    #endregion

    #region Utility Methods

    public void AddSceneData(SceneData sceneData)
    {
        sceneDataList.Add(sceneData);
    }

    public void RemoveSceneData(int index)
    {
        if (index >= 0 && index < sceneDataList.Count)
        {
            sceneDataList.RemoveAt(index);
        }
    }

    public void ClearSceneData()
    {
        sceneDataList.Clear();
    }

    public SceneData GetSceneData(int index)
    {
        if (index >= 0 && index < sceneDataList.Count)
        {
            return sceneDataList[index];
        }
        return null;
    }

    public int SceneCount => sceneDataList.Count;
    public int ActiveSceneIndex => activeSceneIndex;

    /// <summary>
    /// Resets all seat check states (useful for scene reloads or debugging).
    /// </summary>
    public void ResetSeatChecks() => seatMonitor.Reset();

    #endregion
}
