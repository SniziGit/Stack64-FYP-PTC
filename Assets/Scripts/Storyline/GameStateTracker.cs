using UnityEngine;
using System.Collections.Generic;

namespace Storyline
{
    /// <summary>
    /// Tracks overall game state including minigame results, endings, and unlocked POVs
    /// Singleton for easy access across scenes
    /// </summary>
    public class GameStateTracker : MonoBehaviour
    {
        public static GameStateTracker Instance { get; private set; }

        [Header("Ending Configuration")]
        [SerializeField] private string goodEndingScene;
        [SerializeField] private string badEndingScene;
        [SerializeField] private string neutralEndingScene;

        [Header("POV Configuration")]
        [SerializeField] private List<POVUnlockData> povUnlocks;

        // Runtime data
        private Dictionary<string, MinigameResult> minigameResults;
        private List<POVType> unlockedPOVs;
        private EndingType finalEnding;

        private void Awake()
        {
            // Singleton pattern
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                Initialize();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Initialize()
        {
            minigameResults = new Dictionary<string, MinigameResult>();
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

        #region Save/Load

        /// <summary>
        /// Reset all game state (for new game)
        /// </summary>
        public void ResetGameState()
        {
            minigameResults.Clear();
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
