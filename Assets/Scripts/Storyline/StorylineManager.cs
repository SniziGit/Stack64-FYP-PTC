using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

namespace Storyline
{
    /// <summary>
    /// Central manager for coordinating multiple NPC storylines and scene transitions
    /// Use this to trigger scene changes based on storyline progression
    /// </summary>
    public class StorylineManager : MonoBehaviour
    {
        public static StorylineManager Instance { get; private set; }

        [Header("NPC Controllers")]
        [SerializeField] private List<NPCStorylineController> npcControllers;

        [Header("Scene Transitions")]
        [SerializeField] private string nextSceneName;
        [SerializeField] private bool autoLoadNextScene = false;

        [Header("Story Progression")]
        [SerializeField] private int requiredNpcsToComplete = 1;
        [SerializeField] private UnityEvent onAllNpcsCompleted;
        [SerializeField] private UnityEvent onStoryProgressChanged;
        [SerializeField] private UnityEvent onNPCFailed;

        [Header("Ending Configuration")]
        [SerializeField] private bool autoLoadEndingOnComplete = false;

        private Dictionary<NPCStorylineController, bool> npcCompletionStatus;

        private void Awake()
        {
            // Singleton pattern
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            // Initialize NPC tracking
            npcCompletionStatus = new Dictionary<NPCStorylineController, bool>();
        }

        private void Start()
        {
            // Register all NPC controllers
            if (npcControllers != null)
            {
                foreach (var npc in npcControllers)
                {
                    if (npc != null)
                    {
                        npcCompletionStatus[npc] = false;
                    }
                }
            }
        }

        #region Public Methods

        /// <summary>
        /// Register an NPC controller dynamically
        /// </summary>
        public void RegisterNPC(NPCStorylineController npc)
        {
            if (npc != null && !npcCompletionStatus.ContainsKey(npc))
            {
                npcControllers.Add(npc);
                npcCompletionStatus[npc] = false;
            }
        }

        /// <summary>
        /// Mark an NPC as completed their storyline
        /// Call this when an NPC reaches their final destination/state
        /// </summary>
        public void OnNPCCompleted(NPCStorylineController npc)
        {
            if (npcCompletionStatus.ContainsKey(npc))
            {
                npcCompletionStatus[npc] = true;
                Debug.Log($"NPC {npc.name} completed storyline");

                CheckStoryCompletion();
            }
        }

        /// <summary>
        /// Start storyline for a specific NPC by index
        /// </summary>
        public void StartNPCStoryline(int npcIndex)
        {
            if (npcIndex >= 0 && npcIndex < npcControllers.Count)
            {
                npcControllers[npcIndex].StartStoryline();
            }
        }

        /// <summary>
        /// Start storyline for a specific NPC by reference
        /// </summary>
        public void StartNPCStoryline(NPCStorylineController npc)
        {
            if (npc != null)
            {
                npc.StartStoryline();
            }
        }

        /// <summary>
        /// Start all NPC storylines
        /// </summary>
        public void StartAllStorylines()
        {
            Debug.Log($"StartAllStorylines called. NPC count: {npcControllers.Count}");
            foreach (var npc in npcControllers)
            {
                if (npc != null)
                {
                    Debug.Log($"Starting storyline for NPC: {npc.name}");
                    npc.StartStoryline();
                }
                else
                {
                    Debug.LogWarning("Found NULL NPC in npcControllers list!");
                }
            }
        }

        /// <summary>
        /// Transition to the next scene
        /// </summary>
        public void LoadNextScene()
        {
            if (!string.IsNullOrEmpty(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
            }
            else
            {
                Debug.LogWarning("No next scene name specified!");
            }
        }

        /// <summary>
        /// Set the next scene to load
        /// </summary>
        public void SetNextScene(string sceneName)
        {
            nextSceneName = sceneName;
        }

        /// <summary>
        /// Get a specific NPC controller by index
        /// </summary>
        public NPCStorylineController GetNPCController(int index)
        {
            if (index >= 0 && index < npcControllers.Count)
            {
                return npcControllers[index];
            }
            return null;
        }

        /// <summary>
        /// Get all NPC controllers
        /// </summary>
        public List<NPCStorylineController> GetAllNPCControllers()
        {
            return npcControllers;
        }

        /// <summary>
        /// Get the number of completed NPCs
        /// </summary>
        public int GetCompletedNPCCount()
        {
            int count = 0;
            foreach (var status in npcCompletionStatus.Values)
            {
                if (status)
                    count++;
            }
            return count;
        }

        /// <summary>
        /// Get the total number of NPCs
        /// </summary>
        public int GetTotalNPCCount()
        {
            return npcControllers.Count;
        }

        /// <summary>
        /// Check if a specific NPC is completed
        /// </summary>
        public bool IsNPCCompleted(NPCStorylineController npc)
        {
            return npcCompletionStatus.ContainsKey(npc) && npcCompletionStatus[npc];
        }

        /// <summary>
        /// Mark an NPC as failed their storyline
        /// Call this when an NPC fails to complete their task
        /// </summary>
        public void OnNPCFailed(NPCStorylineController npc)
        {
            if (npcCompletionStatus.ContainsKey(npc))
            {
                npcCompletionStatus[npc] = false;
                Debug.Log($"NPC {npc.name} failed storyline");
                onNPCFailed?.Invoke();

                // Record failure in GameStateTracker
                if (GameStateTracker.Instance != null)
                {
                    GameStateTracker.Instance.RecordMinigameResult(npc.name, MinigameResult.Lost);
                }
            }
        }

        /// <summary>
        /// Load the ending scene based on game state
        /// </summary>
        public void LoadEndingScene()
        {
            if (GameStateTracker.Instance != null)
            {
                GameStateTracker.Instance.LoadEndingScene();
            }
            else
            {
                Debug.LogWarning("GameStateTracker not found!");
            }
        }

        #endregion

        #region Private Methods

        private void CheckStoryCompletion()
        {
            int completedCount = GetCompletedNPCCount();

            onStoryProgressChanged?.Invoke();

            if (completedCount >= requiredNpcsToComplete)
            {
                onAllNpcsCompleted?.Invoke();

                if (autoLoadNextScene)
                {
                    LoadNextScene();
                }

                if (autoLoadEndingOnComplete)
                {
                    LoadEndingScene();
                }
            }
        }

        #endregion

        private void OnDrawGizmosSelected()
        {
            // Draw connections between NPCs
            if (npcControllers != null && npcControllers.Count > 1)
            {
                Gizmos.color = Color.cyan;
                for (int i = 0; i < npcControllers.Count - 1; i++)
                {
                    if (npcControllers[i] != null && npcControllers[i + 1] != null)
                    {
                        Gizmos.DrawLine(npcControllers[i].transform.position, npcControllers[i + 1].transform.position);
                    }
                }
            }
        }
    }
}
