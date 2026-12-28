using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using System.Collections;

namespace Storyline //DONT NEED
{
    /// <summary>
    /// Manages storyline progression for a single NPC using a state machine
    /// Handles movement, following, and obstacle detection
    /// Use ReactiveNPCController for dialogue functionality
    /// </summary>
    public class NPCStorylineController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private Transform startPoint;
        [SerializeField] private Transform destinationPoint;
        [SerializeField] private float moveSpeed = 3.5f;
        [SerializeField] private float arrivalThreshold = 0.5f;

        [Header("Obstacle Detection")]
        [SerializeField] private LayerMask obstacleLayer;
        [SerializeField] private float obstacleDetectionRange = 5f;
        [SerializeField] private float detectionAngle = 45f;

        [Header("Following Settings")]
        [SerializeField] private float followDistance = 3f;
        [SerializeField] private Transform playerTransform;

        [Header("Events")]
        [SerializeField] private UnityEvent onArrivedAtDestination;
        [SerializeField] private UnityEvent onStartFollowing;
        [SerializeField] private UnityEvent onObstacleDetected;
        [SerializeField] private UnityEvent onObstacleCleared;

        // State management
        private StoryState currentState = StoryState.Idle;
        private NavMeshAgent navAgent;
        private NPCFollow follow;
        private Coroutine obstacleCheckCoroutine;

        // Properties
        public StoryState CurrentState => currentState;
        public Transform PlayerTransform => playerTransform;

        private void Awake()
        {
            navAgent = GetComponent<NavMeshAgent>();

            if (navAgent == null)
            {
                navAgent = gameObject.AddComponent<NavMeshAgent>();
            }

            navAgent.speed = moveSpeed;
            navAgent.autoBraking = true;
        }

        private void Start()
        {
            // Initialize state
            ChangeState(StoryState.Idle);
        }

        private void Update()
        {
            UpdateState();
        }

        #region State Machine

        private void ChangeState(StoryState newState)
        {
            StoryState previousState = currentState;
            currentState = newState;

            Debug.Log($"NPC {name} state changed: {previousState} -> {newState}");

            OnStateExit(previousState);
            OnStateEnter(newState);
        }

        private void OnStateEnter(StoryState state)
        {
            switch (state)
            {
                case StoryState.Idle:
                    break;

                case StoryState.MovingToDestination:
                    if (navAgent == null)
                    {
                        Debug.LogError($"NavMeshAgent is NULL for {name}! Cannot move to destination.");
                        return;
                    }

                    if (destinationPoint != null)
                    {
                        Debug.Log($"Setting destination to {destinationPoint.position} for {name}");
                        navAgent.SetDestination(destinationPoint.position);
                        navAgent.isStopped = false;
                        Debug.Log($"NavMeshAgent path status: {navAgent.pathStatus}");
                    }
                    else
                    {
                        Debug.LogError($"Destination point is NULL for {name}!");
                    }
                    break;

                case StoryState.AtDestination:
                    navAgent.isStopped = true;
                    onArrivedAtDestination?.Invoke();
                    break;

                case StoryState.WaitingForPlayer:
                    navAgent.isStopped = true;
                    break;

                case StoryState.FollowingPlayer:
                    navAgent.isStopped = false;
                    onStartFollowing?.Invoke();
                    EnsureFollowComponent();
                    if (follow != null)
                    {
                        follow.StartFollowing(playerTransform);
                    }
                    obstacleCheckCoroutine = StartCoroutine(CheckForObstacles());
                    break;

                case StoryState.Obstructed:
                    navAgent.isStopped = true;
                    onObstacleDetected?.Invoke();
                    break;
            }
        }

        private void OnStateExit(StoryState state)
        {
            switch (state)
            {
                case StoryState.FollowingPlayer:
                    if (obstacleCheckCoroutine != null)
                    {
                        StopCoroutine(obstacleCheckCoroutine);
                        obstacleCheckCoroutine = null;
                    }
                    if (follow != null)
                    {
                        follow.StopFollowing();
                    }
                    break;
            }
        }

        private void UpdateState()
        {
            switch (currentState)
            {
                case StoryState.Idle:
                    // Waiting for start trigger
                    break;

                case StoryState.MovingToDestination:
                    if (destinationPoint != null)
                    {
                        float distance = Vector3.Distance(transform.position, destinationPoint.position);
                        if (distance <= arrivalThreshold)
                        {
                            ChangeState(StoryState.AtDestination);
                        }
                    }
                    break;

                case StoryState.AtDestination:
                    // Waiting for external trigger
                    break;

                case StoryState.WaitingForPlayer:
                    // Waiting for player to choose to help
                    break;

                case StoryState.FollowingPlayer:
                    // Movement is handled by the NPCFollow component
                    break;

                case StoryState.Obstructed:
                    // Waiting for obstruction to clear
                    break;
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Start the storyline - NPC moves from start to destination
        /// Call this via UnityEvent or script
        /// </summary>
        public void StartStoryline()
        {
            Debug.Log($"StartStoryline called for {name}");

            // Ensure GameObject is active
            if (!gameObject.activeInHierarchy)
            {
                Debug.LogWarning($"GameObject {name} is inactive. Activating it.");
                gameObject.SetActive(true);
            }

            // Ensure NavMeshAgent is initialized
            if (navAgent == null)
            {
                navAgent = GetComponent<NavMeshAgent>();
                if (navAgent == null)
                {
                    navAgent = gameObject.AddComponent<NavMeshAgent>();
                }
                navAgent.speed = moveSpeed;
                navAgent.autoBraking = true;
            }

            Debug.Log($"Start Point: {(startPoint != null ? startPoint.name : "NULL")}");
            Debug.Log($"Destination Point: {(destinationPoint != null ? destinationPoint.name : "NULL")}");
            Debug.Log($"NavMeshAgent: {(navAgent != null ? "EXISTS" : "NULL")}");
            Debug.Log($"NavMeshAgent enabled: {navAgent?.enabled}");
            Debug.Log($"Is on NavMesh: {navAgent?.isOnNavMesh}");

            if (startPoint != null)
            {
                transform.position = startPoint.position;
            }

            ChangeState(StoryState.MovingToDestination);
        }

        /// <summary>
        /// Player chooses to help - NPC starts following
        /// Call this via UnityEvent
        /// </summary>
        public void OnPlayerChooseToHelp()
        {
            ChangeState(StoryState.FollowingPlayer);
        }

        /// <summary>
        /// Clear obstruction - NPC continues following
        /// Call this via UnityEvent when obstruction is resolved
        /// </summary>
        public void ClearObstruction()
        {
            if (currentState == StoryState.Obstructed)
            {
                onObstacleCleared?.Invoke();
                ChangeState(StoryState.FollowingPlayer);
            }
        }

        /// <summary>
        /// Force return to destination (e.g., when obstructed)
        /// </summary>
        public void ReturnToDestination()
        {
            if (destinationPoint != null)
            {
                navAgent.SetDestination(destinationPoint.position);
                ChangeState(StoryState.MovingToDestination);
            }
        }

        /// <summary>
        /// Set the player transform dynamically
        /// </summary>
        public void SetPlayerTransform(Transform player)
        {
            playerTransform = player;

            // Keep the follow component's target in sync
            if (follow != null && follow.IsFollowing)
            {
                follow.StartFollowing(player);
            }
        }

        /// <summary>
        /// Gets or adds the NPCFollow component used for FollowingPlayer movement
        /// </summary>
        private void EnsureFollowComponent()
        {
            if (follow == null)
            {
                follow = GetComponent<NPCFollow>() ?? gameObject.AddComponent<NPCFollow>();
                follow.SetMoveSpeed(moveSpeed);
                follow.SetFollowRange(followDistance, followDistance);
            }
        }

        /// <summary>
        /// Stops following the player — e.g. when the NPC is seated.
        /// Transitions out of FollowingPlayer so the follow component and
        /// obstacle coroutine are shut down via OnStateExit.
        /// </summary>
        public void StopFollowingPlayer()
        {
            if (currentState == StoryState.FollowingPlayer || currentState == StoryState.Obstructed)
            {
                ChangeState(StoryState.Idle);
            }
            else if (follow != null)
            {
                follow.StopFollowing();
            }
        }

        /// <summary>
        /// Pause the storyline
        /// </summary>
        public void PauseStoryline()
        {
            navAgent.isStopped = true;
        }

        /// <summary>
        /// Resume the storyline
        /// </summary>
        public void ResumeStoryline()
        {
            if (currentState == StoryState.FollowingPlayer)
            {
                navAgent.isStopped = false;
            }
        }

        #endregion

        #region Obstacle Detection

        private IEnumerator CheckForObstacles()
        {
            while (currentState == StoryState.FollowingPlayer)
            {
                if (DetectObstacle())
                {
                    ChangeState(StoryState.Obstructed);
                    yield break;
                }

                yield return new WaitForSeconds(0.5f); // Check every 0.5 seconds
            }
        }

        private bool DetectObstacle()
        {
            // Raycast in direction of movement
            if (navAgent.hasPath)
            {
                Vector3 direction = (navAgent.steeringTarget - transform.position).normalized;

                // Check forward and slightly angled directions
                Vector3[] checkDirections = new Vector3[]
                {
                    direction,
                    Quaternion.Euler(0, detectionAngle, 0) * direction,
                    Quaternion.Euler(0, -detectionAngle, 0) * direction
                };

                foreach (Vector3 checkDir in checkDirections)
                {
                    if (Physics.Raycast(transform.position, checkDir, obstacleDetectionRange, obstacleLayer))
                    {
                        Debug.Log($"Obstacle detected for {name}");
                        return true;
                    }
                }
            }

            return false;
        }

        #endregion

        private void OnDrawGizmosSelected()
        {
            // Draw movement path
            if (startPoint != null && destinationPoint != null)
            {
                Gizmos.color = Color.blue;
                Gizmos.DrawLine(startPoint.position, destinationPoint.position);
                Gizmos.DrawWireSphere(startPoint.position, 0.5f);
                Gizmos.DrawWireSphere(destinationPoint.position, 0.5f);
            }

            // Draw obstacle detection range
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, obstacleDetectionRange);
        }
    }
}
