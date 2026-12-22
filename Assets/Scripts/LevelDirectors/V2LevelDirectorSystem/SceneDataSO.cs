using UnityEngine;
using UnityEngine.Events;

namespace LevelDirectorSystem
{
    // Use the original SeatCheckData and SeatCheckTrigger from LevelDirector.cs
    // This maintains compatibility with the existing system
    /// <summary>
    /// ScriptableObject version of SeatAssignment for data-driven seat management.
    /// </summary>
    [System.Serializable]
    public class SeatAssignmentData
    {
        [Tooltip("NPC GameObject to assign to this seat")]
        public GameObject npcCharacter;

        [Tooltip("The seat GameObject to move to")]
        public GameObject seatObject;

        [Tooltip("Offset from seat transform position (Y is usually the important one)")]
        public Vector3 seatOffset = Vector3.zero;

        [Tooltip("Should this NPC be activated when this scene starts?")]
        public bool activateOnSceneStart = true;

        [Tooltip("Should this NPC get off the seat after the interaction?")]
        public bool exitAfterInteraction = false;
    }

    /// <summary>
    /// ScriptableObject version of MovementAssignment for data-driven movement.
    /// </summary>
    [System.Serializable]
    public class MovementAssignmentData
    {
        [Tooltip("NPC GameObject to move")]
        public GameObject npcCharacter;

        [Tooltip("Target Transform to move to (uses its position)")]
        public Transform targetTransform;

        [Tooltip("Target rotation (leave zero to keep current rotation)")]
        public Vector3 targetRotation = Vector3.zero;

        [Tooltip("Should this NPC be activated when this scene starts?")]
        public bool activateOnSceneStart = true;

        [Tooltip("Should this NPC use NavMesh for movement?")]
        public bool useNavMesh = true;

        [Tooltip("Override Y axis (if false, keeps current Y)")]
        public bool overrideY = false;

        [Tooltip("Distance threshold to consider movement complete")]
        public float arrivalDistance = 0.25f;

        [Tooltip("Wait for all previous movements to complete before executing this one")]
        public bool waitForPreviousMovement = false;

        [Tooltip("Snap instantly to position instead of animating movement")]
        public bool snapToPosition = false;
    }

    /// <summary>
    /// ScriptableObject version of SceneEvent for data-driven event sequencing.
    /// </summary>
    [System.Serializable]
    public class SceneEventData
    {
        [Tooltip("UnityEvent for this scene step")]
        public UnityEvent onExecute = new UnityEvent();

        [Tooltip("Wait for previous event to complete before executing this one")]
        public bool waitForPrevious = true;

        [Tooltip("How long to wait after executing this event")]
        public float completionWait = 1f;
    }

    /// <summary>
    /// Condition for branching logic. Evaluates against BoolTracker flags.
    /// Supports both string-based flag names and dropdown selection.
    /// </summary>
    [System.Serializable]
    public class Condition
    {
        public enum Operator
        {
            Equals,
            NotEquals
        }

        [Tooltip("The BoolTracker flag name to check (e.g., 'BusStation_elderlySatOnLeftSeats')")]
        public string flagName;

        [Tooltip("Expected value of the flag")]
        public bool expectedValue = true;

        [Tooltip("Comparison operator")]
        public Operator op = Operator.Equals;

        /// <summary>
        /// Returns a human-readable description of this condition.
        /// </summary>
        public string GetDescription()
        {
            string opSymbol = op == Operator.Equals ? "==" : "!=";
            return $"{flagName} {opSymbol} {expectedValue}";
        }

        /// <summary>
        /// Evaluates this condition against the current BoolTracker state.
        /// </summary>
        public bool Evaluate()
        {
            var boolTracker = BoolTracker.Find();
            if (boolTracker == null)
            {
                Debug.LogWarning($"Condition: BoolTracker not found, flag '{flagName}' evaluation failed");
                return false;
            }

            bool currentValue = GetFlagValue(boolTracker, flagName);

            switch (op)
            {
                case Operator.Equals:
                    return currentValue == expectedValue;
                case Operator.NotEquals:
                    return currentValue != expectedValue;
                default:
                    return false;
            }
        }

        private bool GetFlagValue(BoolTracker tracker, string flagName)
        {
            // Use reflection to get the flag value dynamically
            var property = tracker.GetType().GetProperty(flagName);
            if (property != null && property.PropertyType == typeof(bool))
            {
                return (bool)property.GetValue(tracker);
            }

            // Fallback to direct flag access if property doesn't exist
            return tracker.GetFlagValue(flagName);
        }
    }

    /// <summary>
    /// Represents a branch point in the scene flow.
    /// Based on conditions, different scenes can be executed.
    /// </summary>
    [System.Serializable]
    public class SceneBranch
    {
        [Tooltip("Name/description of this branch")]
        public string branchName;

        [Tooltip("Conditions that must be met for this branch")]
        public Condition[] conditions;

        [Tooltip("Scene to execute if all conditions are met")]
        public SceneDataSO targetScene;

        [Tooltip("If true, all conditions must be met. If false, any condition can be met.")]
        public bool requireAllConditions = true;

        /// <summary>
        /// Evaluates whether this branch should be taken.
        /// </summary>
        public bool Evaluate()
        {
            if (conditions == null || conditions.Length == 0)
                return true;

            if (requireAllConditions)
            {
                foreach (var condition in conditions)
                {
                    if (!condition.Evaluate())
                        return false;
                }
                return true;
            }
            else
            {
                foreach (var condition in conditions)
                {
                    if (condition.Evaluate())
                        return true;
                }
                return false;
            }
        }
    }

    /// <summary>
    /// ScriptableObject for SceneData. Contains all information needed to execute a scene.
    /// Can be reused across different level directors and shared between levels.
    /// </summary>
    [CreateAssetMenu(fileName = "SceneData", menuName = "Game/Level Director/Scene Data")]
    public class SceneDataSO : ScriptableObject
    {
        [Header("Scene Info")]
        [Tooltip("Name/Identifier for this scene")]
        public string sceneName;

        [Header("Character References")]
        [Tooltip("Array of character GameObjects involved in this scene")]
        public GameObject[] characterReferences;

        [Header("Seat Assignments")]
        [Tooltip("NPCs that need to take seats in this scene")]
        public SeatAssignmentData[] seatAssignments;

        [Header("Movement Assignments")]
        [Tooltip("NPCs that need to move to specific positions in this scene")]
        public MovementAssignmentData[] movementAssignments;

        [Tooltip("Force all movements to execute in parallel, ignoring individual waitForPreviousMovement settings")]
        public bool forceParallelMovements = false;

        [Header("Scene Events")]
        [Tooltip("UnityEvents to execute for this scene")]
        public SceneEventData[] sceneEvents;

        [Header("Branching")]
        [Tooltip("Branches that can be taken after this scene completes")]
        public SceneBranch[] branches;

        [Tooltip("Automatically execute the next scene/branch after this one completes")]
        public bool autoExecuteNext = false;

        [Tooltip("Delay in seconds before auto-executing the next scene")]
        public float autoExecuteDelay = 0f;

        [Header("Seat Checks")]
        [Tooltip("Checks to monitor for seat occupancy changes")]
        // Use the original SeatCheckData from LevelDirector.cs for compatibility
        public object[] seatChecks;

        /// <summary>
        /// Finds the first branch that evaluates to true.
        /// Returns null if no branch is found or no branches exist.
        /// </summary>
        public SceneBranch GetFirstValidBranch()
        {
            if (branches == null || branches.Length == 0)
                return null;

            foreach (var branch in branches)
            {
                if (branch != null && branch.Evaluate())
                {
                    return branch;
                }
            }

            return null;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Validate this scene data for common issues.
        /// </summary>
        public void Validate()
        {
            int warningCount = 0;

            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogWarning($"[SceneDataSO] Scene has no name");
                warningCount++;
            }

            // Validate seat assignments
            if (seatAssignments != null)
            {
                for (int i = 0; i < seatAssignments.Length; i++)
                {
                    var assignment = seatAssignments[i];
                    if (assignment == null)
                    {
                        Debug.LogWarning($"[SceneDataSO] Seat assignment at index {i} is null");
                        warningCount++;
                        continue;
                    }

                    if (assignment.npcCharacter == null)
                    {
                        Debug.LogWarning($"[SceneDataSO] Seat assignment at index {i} has no NPC character");
                        warningCount++;
                    }

                    if (assignment.seatObject == null)
                    {
                        Debug.LogWarning($"[SceneDataSO] Seat assignment at index {i} has no seat object");
                        warningCount++;
                    }
                }
            }

            // Validate movement assignments
            if (movementAssignments != null)
            {
                for (int i = 0; i < movementAssignments.Length; i++)
                {
                    var assignment = movementAssignments[i];
                    if (assignment == null)
                    {
                        Debug.LogWarning($"[SceneDataSO] Movement assignment at index {i} is null");
                        warningCount++;
                        continue;
                    }

                    if (assignment.npcCharacter == null)
                    {
                        Debug.LogWarning($"[SceneDataSO] Movement assignment at index {i} has no NPC character");
                        warningCount++;
                    }

                    if (assignment.targetTransform == null)
                    {
                        Debug.LogWarning($"[SceneDataSO] Movement assignment at index {i} has no target transform");
                        warningCount++;
                    }
                }
            }

            // Validate branches
            if (branches != null)
            {
                for (int i = 0; i < branches.Length; i++)
                {
                    var branch = branches[i];
                    if (branch == null)
                    {
                        Debug.LogWarning($"[SceneDataSO] Branch at index {i} is null");
                        warningCount++;
                        continue;
                    }

                    if (string.IsNullOrEmpty(branch.branchName))
                    {
                        Debug.LogWarning($"[SceneDataSO] Branch at index {i} has no name");
                        warningCount++;
                    }

                    if (branch.targetScene == null)
                    {
                        Debug.LogWarning($"[SceneDataSO] Branch '{branch.branchName}' has no target scene");
                        warningCount++;
                    }
                }
            }

            if (warningCount == 0)
            {
                Debug.Log($"[SceneDataSO] '{sceneName}' validation passed!");
            }
            else
            {
                Debug.LogWarning($"[SceneDataSO] '{sceneName}' validation complete with {warningCount} warnings");
            }
        }

        /// <summary>
        /// Get a summary of this scene's configuration.
        /// </summary>
        public string GetSummary()
        {
            int seatCount = seatAssignments != null ? seatAssignments.Length : 0;
            int movementCount = movementAssignments != null ? movementAssignments.Length : 0;
            int eventCount = sceneEvents != null ? sceneEvents.Length : 0;
            int branchCount = branches != null ? branches.Length : 0;

            return $"Scene: {sceneName}\n" +
                   $"  Seat Assignments: {seatCount}\n" +
                   $"  Movement Assignments: {movementCount}\n" +
                   $"  Scene Events: {eventCount}\n" +
                   $"  Branches: {branchCount}\n" +
                   $"  Auto-Execute Next: {autoExecuteNext}";
        }
#endif
    }
}
