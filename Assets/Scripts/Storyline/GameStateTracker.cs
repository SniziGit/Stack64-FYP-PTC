using UnityEngine;
using System.Collections.Generic;

namespace Storyline
{
    /// <summary>
    /// Central story state manager for branching narratives.
    /// Tracks minigame results, objectives, dialogue history, relationships,
    /// and level-specific flags. Singleton for easy access across scenes.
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
        private Dictionary<string, bool> levelFlags; // Cleared per level
        private Dictionary<string, bool> persistentFlags; // Persists across levels
        private Dictionary<string, int> intVariables;
        private Dictionary<string, float> floatVariables;
        private Dictionary<string, string> stringVariables;
        private Dictionary<string, int> dialoguePlayCount;
        private HashSet<string> playedDialogues; // "npcId_dialogueIndex" format
        private Dictionary<string, int> relationships; // npcId -> relationship value
        private List<POVType> unlockedPOVs;
        private EndingType finalEnding;

        protected override void Awake()
        {
            base.Awake();

            if (Instance != this)
                return;

            Initialize();
        }

        private void Initialize()
        {
            minigameResults = new Dictionary<string, MinigameResult>();
            levelFlags = new Dictionary<string, bool>();
            persistentFlags = new Dictionary<string, bool>();
            intVariables = new Dictionary<string, int>();
            floatVariables = new Dictionary<string, float>();
            stringVariables = new Dictionary<string, string>();
            dialoguePlayCount = new Dictionary<string, int>();
            playedDialogues = new HashSet<string>();
            relationships = new Dictionary<string, int>();
            unlockedPOVs = new List<POVType>();
            finalEnding = EndingType.Neutral;

            UnlockPOV(POVType.Player);
        }

        #region Minigame Tracking

        public void RecordMinigameResult(string minigameName, MinigameResult result)
        {
            if (!string.IsNullOrEmpty(minigameName))
            {
                minigameResults[minigameName] = result;
                Debug.Log($"Minigame '{minigameName}' result: {result}");
                CheckEndingConditions();
            }
        }

        public MinigameResult GetMinigameResult(string minigameName)
        {
            return minigameResults.TryGetValue(minigameName, out var result) ? result : MinigameResult.Skipped;
        }

        public bool IsMinigameWon(string minigameName) => GetMinigameResult(minigameName) == MinigameResult.Won;
        public bool IsMinigameLost(string minigameName) => GetMinigameResult(minigameName) == MinigameResult.Lost;

        public int GetTotalMinigamesWon()
        {
            int count = 0;
            foreach (var result in minigameResults.Values)
                if (result == MinigameResult.Won) count++;
            return count;
        }

        public int GetTotalMinigamesCompleted() => minigameResults.Count;

        #endregion

        #region Level Flags (Cleared per level)

        public void SetLevelFlag(string name, bool value)
        {
            if (!string.IsNullOrEmpty(name))
                levelFlags[name] = value;
        }

        public bool GetLevelFlag(string name)
        {
            return !string.IsNullOrEmpty(name) && levelFlags.TryGetValue(name, out bool value) && value;
        }

        public void ClearLevelFlags() => levelFlags?.Clear();

        #endregion

        #region Persistent Flags (Story decisions)

        public void SetPersistentFlag(string name, bool value)
        {
            if (!string.IsNullOrEmpty(name))
                persistentFlags[name] = value;
        }

        public bool GetPersistentFlag(string name)
        {
            return !string.IsNullOrEmpty(name) && persistentFlags.TryGetValue(name, out bool value) && value;
        }

        #endregion

        #region Variable System (Int/Float/String)

        public void SetInt(string name, int value)
        {
            if (!string.IsNullOrEmpty(name))
                intVariables[name] = value;
        }

        public int GetInt(string name, int defaultValue = 0)
        {
            return intVariables.TryGetValue(name, out int value) ? value : defaultValue;
        }

        public void IncrementInt(string name, int amount = 1)
        {
            SetInt(name, GetInt(name) + amount);
        }

        public void SetFloat(string name, float value)
        {
            if (!string.IsNullOrEmpty(name))
                floatVariables[name] = value;
        }

        public float GetFloat(string name, float defaultValue = 0f)
        {
            return floatVariables.TryGetValue(name, out float value) ? value : defaultValue;
        }

        public void SetString(string name, string value)
        {
            if (!string.IsNullOrEmpty(name))
                stringVariables[name] = value ?? string.Empty;
        }

        public string GetString(string name, string defaultValue = "")
        {
            return stringVariables.TryGetValue(name, out string value) ? value : defaultValue;
        }

        #endregion

        #region Dialogue History

        public void RecordDialoguePlayed(string npcId, int dialogueIndex)
        {
            string key = $"{npcId}_{dialogueIndex}";
            playedDialogues.Add(key);
            IncrementInt($"talkedTo_{npcId}");
        }

        public bool HasPlayedDialogue(string npcId, int dialogueIndex)
        {
            string key = $"{npcId}_{dialogueIndex}";
            return playedDialogues.Contains(key);
        }

        public int GetTimesTalkedTo(string npcId)
        {
            return GetInt($"talkedTo_{npcId}");
        }

        #endregion

        #region Relationship System

        public void SetRelationship(string npcId, int value)
        {
            if (!string.IsNullOrEmpty(npcId))
                relationships[npcId] = value;
        }

        public int GetRelationship(string npcId, int defaultValue = 0)
        {
            return relationships.TryGetValue(npcId, out int value) ? value : defaultValue;
        }

        public void ModifyRelationship(string npcId, int delta)
        {
            SetRelationship(npcId, GetRelationship(npcId) + delta);
        }

        #endregion

        #region POV Unlocking

        public void UnlockPOV(POVType povType)
        {
            if (!unlockedPOVs.Contains(povType))
            {
                unlockedPOVs.Add(povType);
                Debug.Log($"Unlocked POV: {povType}");
            }
        }

        public bool IsPOVUnlocked(POVType povType) => unlockedPOVs.Contains(povType);
        public List<POVType> GetUnlockedPOVs() => new List<POVType>(unlockedPOVs);

        public void UnlockPOVByName(string povName)
        {
            if (System.Enum.TryParse(povName, out POVType povType))
                UnlockPOV(povType);
        }

        #endregion

        #region Ending System

        public void SetEnding(EndingType ending)
        {
            finalEnding = ending;
            Debug.Log($"Final ending set to: {ending}");
        }

        public EndingType GetEnding() => finalEnding;

        public void LoadEndingScene()
        {
            string sceneName = GetEndingSceneName();
            if (!string.IsNullOrEmpty(sceneName))
                UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
            else
                Debug.LogWarning($"No scene configured for ending: {finalEnding}");
        }

        private string GetEndingSceneName()
        {
            return finalEnding switch
            {
                EndingType.Good => goodEndingScene,
                EndingType.Bad => badEndingScene,
                EndingType.Neutral => neutralEndingScene,
                _ => neutralEndingScene
            };
        }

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
            finalEnding = winRate >= 0.7f ? EndingType.Good : (winRate <= 0.3f ? EndingType.Bad : EndingType.Neutral);
            Debug.Log($"Win rate: {winRate * 100:F1}%, Ending: {finalEnding}");
        }

        public void SetEndingByName(string endingName)
        {
            if (System.Enum.TryParse(endingName, out EndingType ending))
                SetEnding(ending);
        }

        #endregion

        #region Save/Load

        public void ResetGameState()
        {
            minigameResults.Clear();
            levelFlags?.Clear();
            persistentFlags.Clear();
            intVariables.Clear();
            floatVariables.Clear();
            stringVariables.Clear();
            dialoguePlayCount.Clear();
            playedDialogues.Clear();
            relationships.Clear();
            unlockedPOVs.Clear();
            finalEnding = EndingType.Neutral;
            UnlockPOV(POVType.Player);
            Debug.Log("Game state reset");
        }

        #endregion

        #region Backward Compatibility (BusStation properties)

        // Direct property access for legacy code (previously in BoolTracker)
        public bool BusStation_helpedElderly
        {
            get => GetLevelFlag(nameof(BusStation_helpedElderly));
            set => SetLevelFlag(nameof(BusStation_helpedElderly), value);
        }

        public bool BusStation_stoppedBoys
        {
            get => GetLevelFlag(nameof(BusStation_stoppedBoys));
            set => SetLevelFlag(nameof(BusStation_stoppedBoys), value);
        }

        public bool BusStation_elderlySatOnLeftSeats
        {
            get => GetLevelFlag(nameof(BusStation_elderlySatOnLeftSeats));
            set => SetLevelFlag(nameof(BusStation_elderlySatOnLeftSeats), value);
        }

        public bool BusStation_elderlySatOnRightSeats
        {
            get => GetLevelFlag(nameof(BusStation_elderlySatOnRightSeats));
            set => SetLevelFlag(nameof(BusStation_elderlySatOnRightSeats), value);
        }

        // GetFlagValue for Condition system
        public bool GetFlagValue(string name) => GetLevelFlag(name);

        #endregion
    }

    [System.Serializable]
    public class POVUnlockData
    {
        public POVType povType;
        public string requiredMinigameName;
        public MinigameResult requiredResult;
        public bool unlockOnWin;
    }
}
