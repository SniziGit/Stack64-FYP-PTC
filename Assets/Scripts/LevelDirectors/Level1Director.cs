using UnityEngine;
using Storyline;

/// <summary>
/// Level1Director is the bus-stop cutscene controller for Level 1.
/// Extends CutsceneDirector to customize actor boarding order based on
/// BoolTracker flags (elderly seat position, kids stopped or not).
/// </summary>
public class Level1Director : CutsceneDirector
{
    [Header("Level 1 Boarding Settings")]
    [Tooltip("Optional data-driven rules that reorder actors at runtime based on BoolTracker flags. First match wins.")]
    [SerializeField] private BoardingOrderRule[] boardingOrderRules;
    [Tooltip("Optional shared rule set asset (e.g. for multi-level sharing). If assigned, inline rules are ignored.")]
    [SerializeField] private BoardingOrderRuleSet sharedBoardingRuleSet;
    [SerializeField] private BoolTracker boolTracker;

    /// <summary>
    /// Returns actors in boarding order: data-driven rules take priority,
    /// falling back to BoolTracker scenario logic if no rules match.
    /// </summary>
    protected override GameObject[] GetActorBoardingOrder()
    {
        // Try data-driven rules first
        BoardingOrderRule[] rulesToCheck = null;
        if (sharedBoardingRuleSet != null)
        {
            rulesToCheck = sharedBoardingRuleSet.rules;
        }
        else if (boardingOrderRules != null)
        {
            rulesToCheck = boardingOrderRules;
        }

        if (rulesToCheck != null)
        {
            foreach (BoardingOrderRule rule in rulesToCheck)
            {
                if (rule != null && rule.orderedActors != null && rule.orderedActors.Length > 0 && BoardingRuleMatches(rule))
                {
                    Debug.Log($"[Level1Director] Boarding order rule matched: {rule.description}");
                    return rule.orderedActors;
                }
            }
        }

        // Fallback to BoolTracker scenario logic
        return GetBoolTrackerBoardingOrder();
    }

    private bool BoardingRuleMatches(BoardingOrderRule rule)
    {
        if (rule.requiredFlags != null)
        {
            foreach (string flag in rule.requiredFlags)
            {
                if (!GetFlag(flag))
                    return false;
            }
        }

        if (rule.forbiddenFlags != null)
        {
            foreach (string flag in rule.forbiddenFlags)
            {
                if (GetFlag(flag))
                    return false;
            }
        }

        return true;
    }

    private bool GetFlag(string flagName)
    {
        if (string.IsNullOrEmpty(flagName))
            return false;

        if (GameStateTracker.Instance != null)
            return GameStateTracker.Instance.GetFlag(flagName);

        BoolTracker tracker = BoolTracker.Find();
        return tracker != null && tracker.GetFlagValue(flagName);
    }

    private GameObject[] GetBoolTrackerBoardingOrder()
    {
        if (cutsceneActors == null || cutsceneActors.Length < 4)
        {
            Debug.LogWarning("Level1Director: Not enough cutscene actors configured");
            return cutsceneActors;
        }

        if (boolTracker == null)
        {
            Debug.LogWarning("Level1Director: BoolTracker not assigned, using default order");
            return cutsceneActors;
        }

        // Actor indices based on inspector order:
        // 0 = Child 1, 1 = Child 2, 2 = Player, 3 = Elderly
        GameObject child1 = cutsceneActors[0];
        GameObject child2 = cutsceneActors[1];
        GameObject player = cutsceneActors[2];
        GameObject elderly = cutsceneActors[3];

        bool elderlyOnLeft = boolTracker.BusStation_elderlySatOnLeftSeats;
        bool elderlyOnRight = boolTracker.BusStation_elderlySatOnRightSeats;
        bool kidsStopped = boolTracker.BusStation_stoppedBoys;
        bool elderlySeated = elderlyOnLeft || elderlyOnRight;

        GameObject[] orderedActors = new GameObject[4];

        // Scenario 1: Elderly on Left Seat, kids not stopped
        // Order: Kids (first two), Player (3rd), Elderly (last)
        if (elderlyOnLeft && !kidsStopped)
        {
            orderedActors[0] = child1;
            orderedActors[1] = child2;
            orderedActors[2] = player;
            orderedActors[3] = elderly;
            Debug.Log("Level1Director: Scenario 1 - Elderly on Left, kids not stopped");
        }
        // Scenario 2: Elderly not seated, kids not stopped
        // Order: Player at front, then Elderly, then Kids
        else if (!elderlySeated && !kidsStopped)
        {
            orderedActors[0] = player;
            orderedActors[1] = elderly;
            orderedActors[2] = child1;
            orderedActors[3] = child2;
            Debug.Log("Level1Director: Scenario 2 - Elderly not seated, kids not stopped");
        }
        // Scenario 3: Elderly on Right Seat, kids not stopped
        // Order: Elderly at front, then Player, then Kids
        else if (elderlyOnRight && !kidsStopped)
        {
            orderedActors[0] = elderly;
            orderedActors[1] = player;
            orderedActors[2] = child1;
            orderedActors[3] = child2;
            Debug.Log("Level1Director: Scenario 3 - Elderly on Right, kids not stopped");
        }
        // Scenario 4: Elderly seated on any seat, kids stopped
        // Order: Elderly at front, then Player, then Kids
        else if (elderlySeated && kidsStopped)
        {
            orderedActors[0] = elderly;
            orderedActors[1] = player;
            orderedActors[2] = child1;
            orderedActors[3] = child2;
            Debug.Log("Level1Director: Scenario 4 - Elderly seated, kids stopped");
        }
        // Default: Use original order
        else
        {
            orderedActors[0] = child1;
            orderedActors[1] = child2;
            orderedActors[2] = player;
            orderedActors[3] = elderly;
            Debug.Log("Level1Director: Default order");
        }

        return orderedActors;
    }
}
