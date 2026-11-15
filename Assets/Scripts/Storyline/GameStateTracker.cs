using UnityEngine;
using System.Collections.Generic;

namespace Storyline
{
    /// <summary>
    /// Tracks overall game state including minigame results, endings, and unlocked POVs
    /// Singleton for easy access across scenes
    /// </summary>
    public class GameStateTracker : Singleton<GameStateTracker>
    {
        protected override bool PersistAcrossScenes => true;

        [Header("Ending Configuration")]
        [SerializeField] private string goodEndingScene;
        [SerializeField] private string badEndingScene;
        [SerializeField] private string neutralEndingScene;

        [Header("POV Configuration")]
        [SerializeField] private List<POVUnlockData> povUnlocks;

        // Runtime data
        private Dictionary<string, MinigameResult> minigameResults;
        private Dictionary<string, bool> levelFlags;
        private List<POVType> unlockedPOVs;
        private EndingType finalEnding;

        protected override void Awake()
        {
            base.Awake();

            // Destroyed as a duplicate instance
            if (Instance != this)
                return;

            Initialize();
        }

        private void Initialize()
        {
            minigameResults = new Dictionary<string, MinigameResult>();
            levelFlags = new Dictionary<string, bool>();
            unlockedPOVs = new List<POVType>();
            finalEnding = EndingType.Neutral;

            // Default unlock: Player POV
            UnlockPOV(POVType.Player);
        }

        #region Minigame Tracking

        /// <summary>
        /// Record the result of a minigame
        /// </summary>
        public void RecordMinigameResult(string minigameName, MinigameResult result)
        {
            if (!string.IsNullOrEmpty(minigameName))
            {
                minigameResults[minigameName] = result;
                Debug.Log($"Minigame '{minigameName}' result: {result}");
                CheckEndingConditions();
            }
        }

        /// <summary>
        /// Get the result of a specific minigame
        /// </summary>
        public MinigameResult GetMinigameResult(string minigameName)
        {
            if (minigameResults.ContainsKey(minigameName))
            {
                return minigameResults[minigameName];
            }
            return MinigameResult.Skipped;
        }

        /// <summary>
        /// Check if a minigame was won
        /// </summary>
        public bool IsMinigameWon(string minigameName)
        {
            return GetMinigameResult(minigameName) == MinigameResult.Won;
        }

        /// <summary>
        /// Check if a minigame was lost
        /// </summary>
        public bool IsMinigameLost(string minigameName)
        {
            return GetMinigameResult(minigameName) == MinigameResult.Lost;
        }

        /// <summary>
        /// Get the total number of minigames won
        /// </summary>
        public int GetTotalMinigamesWon()
        {
            int count = 0;
            foreach (var result in minigameResults.Values)
            {
                if (result == MinigameResult.Won)
                    count++;
            }
            return count;
        }

        /// <summary>
        /// Get the total number of minigames completed
        /// </summary>
        public int GetTotalMinigamesCompleted()
        {
            return minigameResults.Count;
        }

        #endregion

        #region POV Unlocking

        /// <summary>
        /// Unlock a specific POV
        /// </summary>
        public void UnlockPOV(POVType povType)
        {
            if (!unlockedPOVs.Contains(povType))
            {
                unlockedPOVs.Add(povType);
                Debug.Log($"Unlocked POV: {povType}");
            }
        }

        /// <summary>
        /// Check if a POV is unlocked
        /// </summary>
        public bool IsPOVUnlocked(POVType povType)
        {
            return unlockedPOVs.Contains(povType);
        }

        /// <summary>
        /// Get all unlocked POVs
        /// </summary>
        public List<POVType> GetUnlockedPOVs()
        {
            return new List<POVType>(unlockedPOVs);
        }

        /// <summary>
        /// Manually unlock a POV by name (for UnityEvent)
        /// </summary>
        public void UnlockPOVByName(string povName)
        {
            if (System.Enum.TryParse(povName, out POVType povType))
            {
                UnlockPOV(povType);
            }
        }

        #endregion

        #region Ending System

        /// <summary>
        /// Set the final ending type
        /// </summary>
        public void SetEnding(EndingType ending)
        {
            finalEnding = ending;
            Debug.Log($"Final ending set to: {ending}");
        }

        /// <summary>
        /// Get the current ending type
        /// </summary>
        public EndingType GetEnding()
        {
            return finalEnding;
        }

        /// <summary>
        /// Load the appropriate ending scene based on the ending type
        /// </summary>
        public void LoadEndingScene()
        {
            string sceneName = GetEndingSceneName();

            if (!string.IsNullOrEmpty(sceneName))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
            }
            else
            {
                Debug.LogWarning($"No scene configured for ending: {finalEnding}");
            }
        }

        /// <summary>
        /// Get the scene name for the current ending
        /// </summary>
        public string GetEndingSceneName()
        {
            switch (finalEnding)
            {
                case EndingType.Good:
                    return goodEndingScene;
                case EndingType.Bad:
                    return badEndingScene;
                case EndingType.Neutral:
                    return neutralEndingScene;
                default:
                    return neutralEndingScene;
            }
        }

        /// <summary>
        /// Automatically determine ending based on minigame results
        /// </summary>
        public void CheckEndingConditions()
        {
            int totalCompleted = GetTotalMinigamesCompleted();
            int totalWon = GetTotalMinigamesWon();

            if (totalCompleted == 0)
            {
                finalEnding = EndingType.Neutral;
                return;
            }

            float winRate = (float)totalWon / totalCompleted;

            if (winRate >= 0.7f) // 70%+ win rate = Good ending
            {
                finalEnding = EndingType.Good;
            }
            else if (winRate <= 0.3f) // 30% or less win rate = Bad ending
            {
                finalEnding = EndingType.Bad;
            }
            else
            {
                finalEnding = EndingType.Neutral;
            }

            Debug.Log($"Win rate: {winRate * 100:F1}%, Ending: {finalEnding}");
        }

        /// <summary>
        /// Manually set ending type (for UnityEvent)
        /// </summary>
        public void SetEndingByName(string endingName)
        {
            if (System.Enum.TryParse(endingName, out EndingType ending))
            {
                SetEnding(ending);
            }
        }

        #endregion

        #region Level Flags

        /// <summary>
        /// Set a named per-level flag (e.g. "BusStation_stoppedBoys").
        /// Flags are cleared by LevelManager at each level start.
        /// </summary>
        public void SetFlag(string name, bool value)
        {
            if (!string.IsNullOrEmpty(name))
            {
                levelFlags[name] = value;
            }
        }

        /// <summary>
        /// Get a named per-level flag. Returns false if never set.
        /// </summary>
        public bool GetFlag(string name)
        {
            return !string.IsNullOrEmpty(name)
                && levelFlags.TryGetValue(name, out bool value)
                && value;
        }

        /// <summary>
        /// Clear all per-level flags. Called by LevelManager on level start.
        /// </summary>
        public void ClearFlags()
        {
            levelFlags?.Clear();
        }

        #endregion

        #region Save/Load

        /// <summary>
        /// Reset all game state (for new game)
        /// </summary>
        public void ResetGameState()
        {
            minigameResults.Clear();
            levelFlags?.Clear();
            unlockedPOVs.Clear();
            finalEnding = EndingType.Neutral;
            UnlockPOV(POVType.Player);
            Debug.Log("Game state reset");
        }

        #endregion
    }

    /// <summary>
    /// Data structure for POV unlock conditions
    /// </summary>
    [System.Serializable]
    public class POVUnlockData
    {
        public POVType povType;
        public string requiredMinigameName;
        public MinigameResult requiredResult;
        public bool unlockOnWin;
    }
}
