using UnityEngine;
using LevelDirectorSystem;

namespace LevelDirectorSystem.Examples
{
    /// <summary>
    /// Example SceneDataSO configurations for common scenarios.
    ///
    /// This file contains example configurations that you can reference when creating
    /// your own SceneDataSO assets. These are not executable code - they serve as
    /// documentation and templates for the inspector configuration.
    /// </summary>
    public class SceneDataExamples
    {
        #region Example 1: Simple Bus Arrival

        /// <summary>
        /// EXAMPLE: Simple Bus Arrival Scene
        ///
        /// SCENE DATA:
        /// sceneName: "BusArrival"
        ///
        /// SEAT ASSIGNMENTS:
        /// [0]
        ///   npcCharacter: [Child1 NPC]
        ///   seatObject: [BusSeat1]
        ///   seatOffset: (0, 0.1, 0)
        ///   activateOnSceneStart: true
        ///   exitAfterInteraction: false
        ///
        /// [1]
        ///   npcCharacter: [Child2 NPC]
        ///   seatObject: [BusSeat2]
        ///   seatOffset: (0, 0.1, 0)
        ///   activateOnSceneStart: true
        ///   exitAfterInteraction: false
        ///
        /// MOVEMENT ASSIGNMENTS:
        /// [0]
        ///   npcCharacter: [Player]
        ///   targetTransform: [BusStopPosition]
        ///   targetRotation: (0, 0, 0)
        ///   activateOnSceneStart: true
        ///   useNavMesh: true
        ///   overrideY: false
        ///   arrivalDistance: 0.5
        ///   waitForPreviousMovement: false
        ///   snapToPosition: false
        ///
        /// SCENE EVENTS:
        /// [0]
        ///   onExecute: [BusAnimationController.PlayArrivalAnimation]
        ///   waitForPrevious: true
        ///   completionWait: 2.0
        ///
        /// [1]
        ///   onExecute: [DialogueRunner.StartDialogue: BusArrivalConversation]
        ///   waitForPrevious: true
        ///   completionWait: 0.5
        ///
        /// BRANCHES:
        /// (None - this is a linear scene)
        ///
        /// AUTO-EXECUTE NEXT: false
        /// AUTO-EXECUTE DELAY: 0
        /// </summary>
        public void Example_BusArrival() { }

        #endregion

        #region Example 2: Conditional Branching (Bus Station Scenario)

        /// <summary>
        /// EXAMPLE: Bus Station with Conditional Branching
        ///
        /// This scene demonstrates the branching system replacing hardcoded if-else logic.
        ///
        /// SCENE DATA:
        /// sceneName: "BusStation_Initial"
        ///
        /// SEAT ASSIGNMENTS:
        /// [0]
        ///   npcCharacter: [Elderly NPC]
        ///   seatObject: [LeftBenchSeat]
        ///   seatOffset: (0, 0.1, 0)
        ///   activateOnSceneStart: true
        ///   exitAfterInteraction: true
        ///
        /// MOVEMENT ASSIGNMENTS:
        /// (None - NPCs are already seated)
        ///
        /// SCENE EVENTS:
        /// [0]
        ///   onExecute: [CameraManager.SwitchToCamera: BusStationCam]
        ///   waitForPrevious: true
        ///   completionWait: 0.5
        ///
        /// BRANCHES:
        /// [0] - Branch: "Elderly On Left"
        ///   conditions:
        ///     [0]
        ///       flagName: "BusStation_elderlySatOnLeftSeats"
        ///       expectedValue: true
        ///       op: Equals
        ///   targetScene: [BusScene_ElderlyLeft]
        ///   requireAllConditions: true
        ///
        /// [1] - Branch: "Elderly On Right"
        ///   conditions:
        ///     [0]
        ///       flagName: "BusStation_elderlySatOnRightSeats"
        ///       expectedValue: true
        ///       op: Equals
        ///   targetScene: [BusScene_ElderlyRight]
        ///   requireAllConditions: true
        ///
        /// [2] - Branch: "Elderly Not Seated"
        ///   conditions:
        ///     [0]
        ///       flagName: "BusStation_elderlySatOnLeftSeats"
        ///       expectedValue: false
        ///       op: Equals
        ///     [1]
        ///       flagName: "BusStation_elderlySatOnRightSeats"
        ///       expectedValue: false
        ///       op: Equals
        ///   targetScene: [BusScene_ElderlyNotSeated]
        ///   requireAllConditions: true
        ///
        /// AUTO-EXECUTE NEXT: false (branching handles this)
        /// </summary>
        public void Example_BusStationBranching() { }

        #endregion

        #region Example 3: Sequential NPC Movement

        /// <summary>
        /// EXAMPLE: Sequential NPC Movement (Queue Formation)
        ///
        /// This scene demonstrates sequential movement using waitForPreviousMovement.
        ///
        /// SCENE DATA:
        /// sceneName: "QueueFormation"
        ///
        /// SEAT ASSIGNMENTS:
        /// (None)
        ///
        /// MOVEMENT ASSIGNMENTS:
        /// [0] - First NPC (moves immediately)
        ///   npcCharacter: [NPC1]
        ///   targetTransform: [QueuePosition1]
        ///   waitForPreviousMovement: false
        ///
        /// [1] - Second NPC (waits for first)
        ///   npcCharacter: [NPC2]
        ///   targetTransform: [QueuePosition2]
        ///   waitForPreviousMovement: true
        ///
        /// [2] - Third NPC (waits for second)
        ///   npcCharacter: [NPC3]
        ///   targetTransform: [QueuePosition3]
        ///   waitForPreviousMovement: true
        ///
        /// [3] - Fourth NPC (waits for third)
        ///   npcCharacter: [NPC4]
        ///   targetTransform: [QueuePosition4]
        ///   waitForPreviousMovement: true
        ///
        /// SCENE EVENTS:
        /// [0]
        ///   onExecute: [DialogueRunner.StartDialogue: QueueFormedDialogue]
        ///   waitForPrevious: true
        ///   completionWait: 1.0
        ///
        /// AUTO-EXECUTE NEXT: true
        /// AUTO-EXECUTE DELAY: 2.0
        /// </summary>
        public void Example_SequentialMovement() { }

        #endregion

        #region Example 4: Parallel Execution

        /// <summary>
        /// EXAMPLE: Parallel Execution (Multiple NPCs Move Simultaneously)
        ///
        /// This scene demonstrates parallel movement and events.
        ///
        /// SCENE DATA:
        /// sceneName: "CrowdAssembly"
        ///
        /// SEAT ASSIGNMENTS:
        /// [0]
        ///   npcCharacter: [NPC1]
        ///   seatObject: [Seat1]
        ///   activateOnSceneStart: true
        ///
        /// [1]
        ///   npcCharacter: [NPC2]
        ///   seatObject: [Seat2]
        ///   activateOnSceneStart: true
        ///
        /// [2]
        ///   npcCharacter: [NPC3]
        ///   seatObject: [Seat3]
        ///   activateOnSceneStart: true
        ///
        /// MOVEMENT ASSIGNMENTS:
        /// [0]
        ///   npcCharacter: [NPC4]
        ///   targetTransform: [Position1]
        ///   waitForPreviousMovement: false
        ///
        /// [1]
        ///   npcCharacter: [NPC5]
        ///   targetTransform: [Position2]
        ///   waitForPreviousMovement: false
        ///
        /// SCENE EVENTS:
        /// [0]
        ///   onExecute: [AudioManager.PlaySound: CrowdNoise]
        ///   waitForPrevious: false
        ///   completionWait: 0.1
        ///
        /// [1]
        ///   onExecute: [LightingManager.SetAmbient: Evening]
        ///   waitForPrevious: false
        ///   completionWait: 0.1
        ///
        /// [2]
        ///   onExecute: [CameraManager.SwitchToCamera: WideShot]
        ///   waitForPrevious: false
        ///   completionWait: 0.1
        ///
        /// AUTO-EXECUTE NEXT: false
        /// </summary>
        public void Example_ParallelExecution() { }

        #endregion

        #region Example 5: Seat Check Triggers

        /// <summary>
        /// EXAMPLE: Seat Check Triggers (Player Sits)
        ///
        /// This scene demonstrates using seat checks to trigger scene transitions.
        ///
        /// SCENE DATA:
        /// sceneName: "WaitingForPlayer"
        ///
        /// SEAT ASSIGNMENTS:
        /// [0]
        ///   npcCharacter: [NPC1]
        ///   seatObject: [BenchSeat1]
        ///   activateOnSceneStart: true
        ///
        /// [1]
        ///   npcCharacter: [NPC2]
        ///   seatObject: [BenchSeat2]
        ///   activateOnSceneStart: true
        ///
        /// MOVEMENT ASSIGNMENTS:
        /// (None)
        ///
        /// SCENE EVENTS:
        /// [0]
        ///   onExecute: [DialogueRunner.StartDialogue: WaitingDialogue]
        ///   waitForPrevious: true
        ///   completionWait: 0.5
        ///
        /// SEAT CHECKS:
        /// [0]
        ///   trigger: PlayerSits
        ///   character: null (auto-finds Player)
        ///   seatObject: [PlayerSeat]
        ///   onSeated: [DialogueRunner.StartDialogue: PlayerSatDialogue]
        ///   onVacated: (empty)
        ///   executeNextSceneOnComplete: true
        ///   transitionDelay: 1.0
        ///   triggerOnce: true
        ///   description: "Player sits on bench"
        ///
        /// AUTO-EXECUTE NEXT: false (seat check handles transition)
        /// </summary>
        public void Example_SeatCheckTriggers() { }

        #endregion

        #region Example 6: Complex Branching with Multiple Conditions

        /// <summary>
        /// EXAMPLE: Complex Branching (Multiple Conditions)
        ///
        /// This scene demonstrates branches with multiple conditions.
        ///
        /// SCENE DATA:
        /// sceneName: "ComplexScenario"
        ///
        /// BRANCHES:
        /// [0] - Branch: "Perfect Scenario"
        ///   conditions:
        ///     [0]
        ///       flagName: "Player_HasItem"
        ///       expectedValue: true
        ///       op: Equals
        ///     [1]
        ///       flagName: "NPC_HasDialogue"
        ///       expectedValue: true
        ///       op: Equals
        ///     [2]
        ///       flagName: "Quest_Completed"
        ///       expectedValue: true
        ///       op: Equals
        ///   targetScene: [PerfectScenarioScene]
        ///   requireAllConditions: true
        ///
        /// [1] - Branch: "Partial Success"
        ///   conditions:
        ///     [0]
        ///       flagName: "Player_HasItem"
        ///       expectedValue: true
        ///       op: Equals
        ///   targetScene: [PartialSuccessScene]
        ///   requireAllConditions: false
        ///
        /// [2] - Branch: "Failure"
        ///   conditions:
        ///     [0]
        ///       flagName: "Player_HasItem"
        ///       expectedValue: false
        ///       op: Equals
        ///   targetScene: [FailureScene]
        ///   requireAllConditions: true
        /// </summary>
        public void Example_ComplexBranching() { }

        #endregion

        #region Example 7: Snap to Position (Instant Placement)

        /// <summary>
        /// EXAMPLE: Snap to Position (Instant Placement)
        ///
        /// This scene demonstrates instant placement without animation.
        ///
        /// SCENE DATA:
        /// sceneName: "InstantSetup"
        ///
        /// MOVEMENT ASSIGNMENTS:
        /// [0]
        ///   npcCharacter: [NPC1]
        ///   targetTransform: [TargetPosition1]
        ///   targetRotation: (0, 90, 0)
        ///   snapToPosition: true
        ///   useNavMesh: false
        ///
        /// [1]
        ///   npcCharacter: [NPC2]
        ///   targetTransform: [TargetPosition2]
        ///   targetRotation: (0, 180, 0)
        ///   snapToPosition: true
        ///   useNavMesh: false
        ///
        /// AUTO-EXECUTE NEXT: true
        /// AUTO-EXECUTE DELAY: 0.5
        /// </summary>
        public void Example_SnapToPosition() { }

        #endregion

        #region Example 8: Auto-Execute Chain

        /// <summary>
        /// EXAMPLE: Auto-Execute Chain (Sequential Scenes)
        ///
        /// This demonstrates a chain of scenes that auto-execute in sequence.
        ///
        /// SCENE 1: "Scene1_Intro"
        ///   autoExecuteNext: true
        ///   autoExecuteDelay: 2.0
        ///
        /// SCENE 2: "Scene2_Action"
        ///   autoExecuteNext: true
        ///   autoExecuteDelay: 3.0
        ///
        /// SCENE 3: "Scene3_Resolution"
        ///   autoExecuteNext: false
        ///
        /// The SceneSequencer will automatically execute Scene2 after Scene1 completes,
        /// then Scene3 after Scene2 completes.
        /// </summary>
        public void Example_AutoExecuteChain() { }

        #endregion
    }
}
