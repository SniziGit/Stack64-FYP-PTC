using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using NPC_Systems.TaskSystem;

namespace NPC_Systems
{
    /// <summary>
    /// Drives an NPC along a traffic path, to an idle point, or into a formation.
    /// Suppresses the NPC's own brain/wander while active.
    /// </summary>
    public class NPCPathFollower : NonPCComponent
    {
        public enum FollowerMode { None, Path, Idle, Formation }

        [Header("State")]
        [SerializeField] FollowerMode mode = FollowerMode.None;

        [Header("Path")]
        [SerializeField] TrafficPath path;
        [SerializeField] bool goingToEnd = true;
        [SerializeField] int routeIndex = 1;

        [Header("Idle")]
        [SerializeField] IdlePointMarker idlePoint;

        [Header("Formation")]
        [SerializeField] FormationMarker formation;
        [SerializeField] int formationSlot;

        [Header("Settings")]
        [Tooltip("Distance at which the NPC counts as arrived.")]
        public float ArriveDistance = 0.5f;

        [Header("Bump Recovery")]
        [Tooltip("Chance an NPC pushes through and keeps walking when bumped, instead of waiting for the player to move.")]
        [Range(0f, 1f)] public float ResumeChance = 0.5f;

        [Tooltip("Seconds of zero movement while trying to walk before counting as bumped.")]
        public float StuckThreshold = 0.6f;

        [Tooltip("How long the NPC stops and reacts after being bumped, before deciding to resume or wait.")]
        public float BumpPauseDuration = 1f;

        [Tooltip("How far the NPC gets shoved when bumped into.")]
        public float BumpPushDistance = 0.4f;

        [Tooltip("Distance to the player at which a walking NPC counts as bumped.")]
        public float BumpTriggerDistance = 0.8f;

        [Tooltip("Minimum seconds between bump reactions on the same NPC.")]
        public float BumpCooldown = 1.5f;

        [Tooltip("Chance the NPC says a line during the bump pause.")]
        [Range(0f, 1f)] public float BumpSayChance = 0.5f;

        [Tooltip("Reaction lines shown while stopped after a bump.")]
        public string[] BumpLines;

        [Tooltip("Lines shown when the NPC chooses to keep walking after a bump.")]
        public string[] ResumeLines;

        [Tooltip("Lines shown when the NPC refuses to move until the player leaves.")]
        public string[] RefuseLines;

        [Tooltip("Distance from the player at which a waiting NPC resumes walking.")]
        public float ResumeDistance = 2f;

        [Header("Debug")]
        [SerializeField] Vector3 currentTarget;
        [SerializeField] bool destinationIssued;
        [SerializeField] float stuckTimer;
        [SerializeField] bool waitingForPlayer;
        [SerializeField] bool inBumpPause;
        [SerializeField] float bumpPauseTimer;
        [SerializeField] Vector3 lastPosition;
        float nextBumpTime;

        public FollowerMode Mode => mode;
        public TrafficPath Path => path;
        public IdlePointMarker IdlePoint => idlePoint;
        public FormationMarker Formation => formation;

        protected override void Awake()
        {
            base.Awake();
            EnsureMover();
            bubble = GetComponentInChildren<NonPCSpeechBubble>(true);

            // Edit-mode assignments (idle points, formations) serialize a stale
            // destinationIssued flag — force a fresh issue on first Update.
            destinationIssued = false;
        }

        void EnsureMover()
        {
            if (npc == null || npc.SetDestination != null)
                return;

            if (GetComponent<NavMeshAgent>() == null)
                gameObject.AddComponent<NavMeshAgent>();

            if (GetComponent<AIController>() == null)
                gameObject.AddComponent<AIController>();
        }

        /// <summary>Assign this NPC to walk a traffic path.</summary>
        public void SetPath(TrafficPath trafficPath)
        {
            ClearAssignment();
            path = trafficPath;
            mode = FollowerMode.Path;
            goingToEnd = true;
            routeIndex = 1;
            BeginAssignment();
            GoTo(PathTargetAt(routeIndex));
        }

        /// <summary>Assign this NPC to an idle point.</summary>
        public void SetIdlePoint(IdlePointMarker point)
        {
            ClearAssignment();
            idlePoint = point;
            mode = FollowerMode.Idle;
            BeginAssignment();
            GoTo(point.Position);
        }

        /// <summary>Assign this NPC to a formation slot.</summary>
        public void SetFormationSlot(FormationMarker marker, int slot)
        {
            ClearAssignment();
            formation = marker;
            formationSlot = slot;
            mode = FollowerMode.Formation;
            BeginAssignment();
            GoTo(marker.GetSlotPosition(slot));
        }

        /// <summary>Release this NPC back to normal brain/wander behavior.</summary>
        public void ClearAssignment()
        {
            path = null;
            idlePoint = null;
            formation = null;
            mode = FollowerMode.None;
            routeIndex = 1;
            destinationIssued = false;
            hasLastRawTarget = false;
            stuckTimer = 0f;
            waitingForPlayer = false;
            inBumpPause = false;
            bumpPauseTimer = 0f;

            foreach (Behaviour b in suppressed)
            {
                if (b != null) b.enabled = true;
            }
            suppressed.Clear();

            if (npc != null)
            {
                npc.Stationary = false;
                npc.CanMove = true;
            }
        }

        readonly List<Behaviour> suppressed = new List<Behaviour>();

        /// <summary>
        /// Marks the NPC as externally driven. Stationary already makes
        /// SimpleNPCBrain and NonPCWander yield (they check the flag before
        /// deciding), so they stay enabled — dialogue/chatter keeps working.
        /// Only BehaviorTree ignores Stationary, so it gets disabled outright.
        /// </summary>
        void BeginAssignment()
        {
            npc.Stationary = true;
            npc.CanMove = true;

            Suppress<BehaviorTree>();
        }

        void Suppress<T>() where T : Behaviour
        {
            T b = GetComponent<T>();
            if (b != null && b.enabled)
            {
                b.enabled = false;
                suppressed.Add(b);
            }
        }

        Vector3 lastRawTarget;
        bool hasLastRawTarget;

        /// <summary>Snaps to the navmesh and issues the move; arrival is measured
        /// against this snapped point, not the raw marker position.</summary>
        void GoTo(Vector3 rawTarget, bool force = false)
        {
            if (!force && hasLastRawTarget && (rawTarget - lastRawTarget).sqrMagnitude < 0.01f)
                return;

            lastRawTarget = rawTarget;
            hasLastRawTarget = true;
            currentTarget = SnapToNavMesh(rawTarget);

            // In edit mode SetDestination isn't wired yet (AIController hooks
            // up in Awake). Only mark the destination as issued if it actually
            // went out, otherwise serialized NPCs never move at runtime.
            if (npc.SetDestination != null)
            {
                npc.SetDestination.Invoke(currentTarget);
                destinationIssued = true;
                lastMoveIssuedTime = Time.time;
            }
        }

        /// <summary>Re-issues whatever the current mode's destination is.</summary>
        void ReissueDestination()
        {
            hasLastRawTarget = false;
            switch (mode)
            {
                case FollowerMode.Path:      if (path != null)      GoTo(PathTargetAt(routeIndex), true); break;
                case FollowerMode.Idle:      if (idlePoint != null) GoTo(idlePoint.Position, true); break;
                case FollowerMode.Formation: if (formation != null) GoTo(formation.GetSlotPosition(formationSlot), true); break;
            }
        }

        NavMeshAgent agent;
        float lastMoveIssuedTime;

        [Tooltip("When true the follower stops issuing destinations — SimpleNPCBrain uses this during chase/flee/photo.")]
        public bool YieldToBrain;

        void Update()
        {
            if (npc == null || mode == FollowerMode.None || YieldToBrain)
                return;

            // Assignment may have been serialized in edit mode — the destination
            // delegates aren't wired until Awake/Start, so issue it on first Update.
            if (!destinationIssued)
            {
                switch (mode)
                {
                    case FollowerMode.Path:     if (path != null)     { BeginAssignment(); routeIndex = 1; GoTo(PathTargetAt(routeIndex)); } break;
                    case FollowerMode.Idle:     if (idlePoint != null) { BeginAssignment(); GoTo(idlePoint.Position); } break;
                    case FollowerMode.Formation: if (formation != null) { BeginAssignment(); GoTo(formation.GetSlotPosition(formationSlot)); } break;
                }
                if (mode != FollowerMode.None && !destinationIssued)
                    ClearAssignment();
                else if (mode == FollowerMode.None)
                    return;
            }

            // Waiting NPCs stand still until the player moves away.
            if (waitingForPlayer)
            {
                if (playerTransform == null)
                    playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;

                if (playerTransform == null ||
                    Vector3.Distance(npc.Position, playerTransform.position) > ResumeDistance)
                {
                    waitingForPlayer = false;
                    npc.CanMove = true;
                    ReissueDestination();
                }
                else
                {
                    // still being blocked — nothing to do, keep waiting
                }

                UpdateAnimation();
                return;
            }

            // Bump pause: NPC has stopped to react — count down, then decide.
            if (inBumpPause)
            {
                bumpPauseTimer -= Time.deltaTime;
                if (bumpPauseTimer <= 0f)
                {
                    inBumpPause = false;

                    if (Random.value < ResumeChance)
                    {
                        // resume: push through with a fresh path
                        if (agent == null)
                            agent = GetComponent<NavMeshAgent>();
                        agent?.ResetPath();
                        ReissueDestination();
                        npc.CanMove = true;
                        Speak(ResumeLines, FallbackResumeLines);
                    }
                    else
                    {
                        // refuse: stand still until the player moves away
                        waitingForPlayer = true;
                        Speak(RefuseLines, FallbackRefuseLines);
                    }
                }
            }

            UpdateBumpDetection();

            switch (mode)
            {
                case FollowerMode.Path:
                    UpdatePath();
                    break;
                case FollowerMode.Idle:
                    UpdateIdle();
                    break;
                case FollowerMode.Formation:
                    UpdateFormation();
                    break;
            }

            UpdateAnimation();
        }

        Transform playerTransform;
        NonPCSpeechBubble bubble;

        /// <summary>
        /// Detects a bump: either the player enters BumpTriggerDistance while the
        /// NPC is trying to walk, or the NPC has been stationary for
        /// StuckThreshold (blocked by something else). On a bump the NPC stops,
        /// gets shoved, maybe talks, then resumes or waits for the player.
        /// </summary>
        void UpdateBumpDetection()
        {
            // Only counts while the NPC is supposed to be moving.
            if (!npc.CanMove)
            {
                stuckTimer = 0f;
                lastPosition = npc.Position;
                return;
            }

            if (playerTransform == null)
                playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;

            // Proximity trigger — player walked into / through the NPC.
            bool playerClose = false;
            if (playerTransform != null)
            {
                Vector3 toPlayer = npc.Position - playerTransform.position;
                toPlayer.y = 0f;
                playerClose = toPlayer.sqrMagnitude < BumpTriggerDistance * BumpTriggerDistance;
            }

            // Stuck fallback — blocked by geometry or another NPC. Don't count
            // stillness while the agent is still pathing to a fresh destination.
            if (agent == null)
                agent = GetComponent<NavMeshAgent>();
            bool pathing = agent != null && (agent.pathPending || !agent.hasPath);
            if (pathing && Time.time - lastMoveIssuedTime < 1.5f)
            {
                stuckTimer = 0f;
            }
            else if ((npc.Position - lastPosition).sqrMagnitude < 0.0001f)
            {
                stuckTimer += Time.deltaTime;
            }
            else
            {
                stuckTimer = 0f;
            }

            lastPosition = npc.Position;

            bool bumped = playerClose || stuckTimer >= StuckThreshold;
            if (!bumped || Time.time < nextBumpTime)
                return;

            nextBumpTime = Time.time + BumpCooldown;
            stuckTimer = 0f;

            if (!playerClose)
            {
                // Stuck but not bumped by the player — just repath. No stop,
                // no shove, no scolding.
                agent?.ResetPath();
                ReissueDestination();
                return;
            }

            // stop and react first — get shoved, maybe say something, then decide
            inBumpPause = true;
            bumpPauseTimer = BumpPauseDuration;
            npc.CanMove = false;
            DoPush();
            Speak(BumpLines, FallbackBumpLines);
        }

        /// <summary>Warps the NPC a short distance away from the player so a
        /// bump reads as a physical shove rather than just stopping dead.</summary>
        void DoPush()
        {
            if (playerTransform == null)
                playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;

            Vector3 awayFrom = playerTransform != null ? playerTransform.position : npc.Position + Random.insideUnitSphere;
            Vector3 away = npc.Position - awayFrom;
            away.y = 0f;
            if (away.sqrMagnitude < 0.001f)
            {
                away = Random.insideUnitSphere;
                away.y = 0f;
            }
            away.Normalize();

            Vector3 pushed = SnapToNavMesh(npc.Position + away * BumpPushDistance);

            if (agent == null)
                agent = GetComponent<NavMeshAgent>();

            if (agent != null)
                agent.Warp(pushed);
            else
                transform.position = pushed;

            lastPosition = pushed;
        }

        /// <summary>Picks a random line and shows it — directly on the
        /// NonPCSpeechBubble when the prefab has one, otherwise through npc.Say.
        /// Falls back to built-in quips when the array is empty.</summary>
        void Speak(string[] lines, string[] fallbackLines)
        {
            if (lines == null || lines.Length == 0)
                lines = fallbackLines;
            if (lines == null || lines.Length == 0) return;
            if (Random.value >= BumpSayChance) return;

            string line = lines[Random.Range(0, lines.Length)];

            if (bubble == null)
                bubble = GetComponentInChildren<NonPCSpeechBubble>(true);

            if (bubble != null)
            {
                bubble.SayText(line);
            }
            else
            {
                if (!warnedNoBubble)
                {
                    warnedNoBubble = true;
                    Debug.LogWarning($"NPCPathFollower: '{name}' has no NonPCSpeechBubble — bump lines can't be displayed. Add one to the prefab or assign Say subscribers.", this);
                }
                npc.SayLine(line);
            }
        }

        bool warnedNoBubble;

        static readonly string[] FallbackBumpLines = { "Oi!", "Watch it ah!", "Tsk!" };
        static readonly string[] FallbackResumeLines = { "Excuse me...", "Sorry ah", "Can you watch where you're going?" };
        static readonly string[] FallbackRefuseLines = { "Please move aside", "Excuse me?", "Hello?" };

        bool HasArrived()
        {
            if (Vector3.Distance(npc.Position, currentTarget) <= ArriveDistance)
                return true;

            if (agent == null)
                agent = GetComponent<NavMeshAgent>();

            // Agent-based arrival catches cases where the snapped destination is
            // unreachable or the NPC stops just short of the sample point.
            return agent != null && !agent.pathPending && agent.hasPath &&
                   agent.remainingDistance <= agent.stoppingDistance + ArriveDistance * 0.5f;
        }

        /// <summary>World position of the route point at the given index,
        /// clamped to the route bounds. Falls back to EndPosition when the
        /// path has no resolvable points.</summary>
        Vector3 PathTargetAt(int index)
        {
            List<Vector3> route = path.GetRoute();
            if (route.Count == 0)
                return path.EndPosition;
            return route[Mathf.Clamp(index, 0, route.Count - 1)];
        }

        void UpdatePath()
        {
            if (path == null)
            {
                ClearAssignment();
                return;
            }

            List<Vector3> route = path.GetRoute();
            if (route.Count == 0)
            {
                ClearAssignment();
                return;
            }

            routeIndex = Mathf.Clamp(routeIndex, 0, route.Count - 1);
            Vector3 target = route[routeIndex];

            if (HasArrived())
            {
                int next = routeIndex + (goingToEnd ? 1 : -1);
                if (next < 0 || next >= route.Count)
                {
                    // reached the far end of the route
                    if (goingToEnd)
                    {
                        if (path.DespawnAtEnd)
                        {
                            path.RemoveNPC(npc);
                            Destroy(gameObject);
                            return;
                        }
                        goingToEnd = false;
                    }
                    else
                    {
                        goingToEnd = true;
                    }
                    next = Mathf.Clamp(routeIndex + (goingToEnd ? 1 : -1), 0, route.Count - 1);
                }
                routeIndex = next;
                GoTo(route[routeIndex], true);
            }
            else if (npc.CanMove)
            {
                // keep destination fresh in case route points moved
                GoTo(target);
            }
        }

        void UpdateIdle()
        {
            if (idlePoint == null)
            {
                ClearAssignment();
                return;
            }

            if (HasArrived())
                npc.CanMove = false;
        }

        void UpdateFormation()
        {
            if (formation == null)
            {
                ClearAssignment();
                return;
            }

            if (HasArrived())
            {
                npc.CanMove = false;
            }
            else if (npc.CanMove)
            {
                GoTo(formation.GetSlotPosition(formationSlot));
            }
        }

        void UpdateAnimation()
        {
            if (npc.SpriteAnimator == null) return;

            if (agent == null)
                agent = GetComponent<NavMeshAgent>();

            // Drive SpriteAnimator from actual agent velocity — handles walk state,
            // animator params, facing flip, and procedural bounce automatically.
            npc.SpriteAnimator.SetMovingFromAgent(agent);
        }

        static Vector3 SnapToNavMesh(Vector3 point)
        {
            return NavMesh.SamplePosition(point, out NavMeshHit hit, 8f, NavMesh.AllAreas)
                ? hit.position
                : point;
        }

        private void OnDisable()
        {
            if (npc != null)
                npc.Stationary = false;

            foreach (Behaviour b in suppressed)
            {
                if (b != null) b.enabled = true;
            }
            suppressed.Clear();
        }

        private void OnDestroy()
        {
            OnDisable();
        }
    }
}
