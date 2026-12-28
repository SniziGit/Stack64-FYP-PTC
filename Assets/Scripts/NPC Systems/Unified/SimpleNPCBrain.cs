using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using NPC_Systems.TaskSystem;

namespace NPC_Systems
{
    /// <summary>
    /// Simple built-in decision loop — the "easy mode" for <see cref="NonPC"/>.
    ///
    /// Every couple of seconds the NPC looks at its surroundings (nearby NPCs,
    /// queues, points of interest, noises, crowds) and picks an action using
    /// weighted scores modified by its <see cref="NPCPersonality"/>:
    ///
    ///  - Wander   : walk to a random point inside its <see cref="NPCZone"/>.
    ///  - Queue    : join the most attractive nearby <see cref="QueueZone"/>.
    ///  - Investigate: walk toward a noise / point of interest / crowd (Kaypoh).
    ///  - Socialize: walk up to a nearby NPC and maybe chat (Kaypoh + Vocal).
    ///  - Avoid    : leave when annoyed, crowded or facing a hostile (Irritation).
    ///
    /// If a <see cref="BehaviorTree"/> is present on the same object it keeps
    /// driving the NPC and this brain stays out of the way — use one or the
    /// other, not both.
    ///
    /// Setup: add this component to an NPC prefab. It auto-adds the
    /// NavMeshAgent + AIController movement plumbing if missing, so the only
    /// thing you normally configure is the zone and the personality sliders.
    /// </summary>
    [DefaultExecutionOrder(-50)] // before NPCPathFollower so path/idle assignments win
    public class SimpleNPCBrain : NonPCComponent
    {
        public enum BrainState { Idle, Moving, Queuing, Socializing, Investigating, Avoiding }

        [Header("Zone")]
        [Tooltip("Zone this NPC prefers to stay in. Falls back to the NPC's HomeZone field.")]
        public NPCZone Zone;

        [Header("Decision Making")]
        [Tooltip("Seconds between decisions (randomized by IntervalJitter).")]
        public float DecisionInterval = 2f;
        public float IntervalJitter = 1.5f;
        [Tooltip("How close the NPC must get to count as 'arrived'.")]
        public float ArriveDistance = 1f;
        [Tooltip("Seconds to stand still after arriving somewhere.")]
        public float IdleTime = 2f;

        [Header("Perception")]
        [Tooltip("Radius for noticing other NPCs, queues and points of interest.")]
        public float NoticeRadius = 8f;
        [Tooltip("Distance at which other NPCs count as crowding this one.")]
        public float PersonalSpace = 1.2f;
        [Tooltip("Max distance for deciding to walk up and talk to someone.")]
        public float SocialRadius = 6f;
        [Tooltip("Layers scanned for nearby NPCs. Default: everything.")]
        public LayerMask NpcLayers = ~0;

        [Header("Queues & Interests")]
        public float QueueJoinRadius = 20f;

        [Header("Speech")]
        [Tooltip("Random lines this NPC may say. Leave empty to make them silent.")]
        public string[] ChatterLines;
        public float ChatterCooldown = 10f;

        [Header("Imperfect Behavior")]
        [Tooltip("Base chance an NPC picks a bad spot (off-zone, blocking walkways).")]
        [Range(0f, 1f)]
        public float MisbehaviorChance = 0.15f;
        public float MisbehaviorRadius = 6f;

        [Header("Debug")]
        [SerializeField] BrainState state = BrainState.Idle;
        [SerializeField] float annoyance;
        [SerializeField] Vector3 currentTarget;

        // exposed for other NPCs to "observe" what this one is doing
        public BrainState State => state;
        public Vector3 CurrentTarget => currentTarget;
        public bool IsInvestigating => state == BrainState.Investigating;

        readonly List<NonPC> nearbyNPCs = new List<NonPC>();
        readonly Collider[] overlapBuffer = new Collider[64];

        float decisionTimer;
        float idleTimer;
        float nextSayTime;
        QueueZone myQueue;
        NPCZone activeZone;

        #region Setup

        bool hasBehaviorTree;

        protected override void Awake()
        {
            base.Awake();
            EnsureMover();

            // a BehaviorTree takes precedence — this brain stays out of the way
            hasBehaviorTree = GetComponent<BehaviorTree>() != null;

            // NonPCWander would fight this brain for destinations — disable it
            NonPCWander wander = GetComponent<NonPCWander>();
            if (wander != null)
                wander.enabled = false;
        }

        /// <summary>
        /// Guarantees the NPC can actually move: wires the NavMeshAgent into the
        /// NonPC movement delegates via AIController. Safe to call on prefabs
        /// that only have NonPC + this brain.
        /// </summary>
        void EnsureMover()
        {
            if (npc == null || npc.SetDestination != null)
                return;

            if (GetComponent<NavMeshAgent>() == null)
                gameObject.AddComponent<NavMeshAgent>();

            if (GetComponent<AIController>() == null)
                gameObject.AddComponent<AIController>();
        }

        NPCZone GetZone()
        {
            if (Zone != null) return Zone;
            if (npc.HomeZone != null) return npc.HomeZone;
            return activeZone ??= FindFirstObjectByType<NPCZone>();
        }

        #endregion

        #region Perception (cheap, runs on decision ticks)

        void ScanNearby()
        {
            nearbyNPCs.Clear();

            int count = Physics.OverlapSphereNonAlloc(
                npc.SensorPosition, NoticeRadius, overlapBuffer, NpcLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                NonPC other = overlapBuffer[i].GetComponentInParent<NonPC>();
                if (other != null && other != npc && other.Alive)
                    nearbyNPCs.Add(other);
            }
        }

        int CrowdCount()
        {
            int crowd = 0;
            float sqr = PersonalSpace * 2.2f * PersonalSpace * 2.2f;
            foreach (NonPC other in nearbyNPCs)
            {
                if ((other.Position - npc.Position).sqrMagnitude <= sqr)
                    crowd++;
            }
            return crowd;
        }

        NonPC NearestNPC()
        {
            NonPC best = null;
            float bestDist = float.MaxValue;
            foreach (NonPC other in nearbyNPCs)
            {
                float d = (other.Position - npc.Position).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = other; }
            }
            return best;
        }

        NonPC ClosestHostile()
        {
            foreach (NonPC other in nearbyNPCs)
            {
                if (npc.IsHostile(other)) return other;
            }
            return null;
        }

        #endregion

        #region Decision Loop

        void Update()
        {
            if (npc == null || hasBehaviorTree) return;

            // Pinned/assigned NPCs (e.g. NPCPathFollower) drive themselves —
            // the brain skips decisions but still mirrors movement into its
            // debug state and lets annoyance drift so the Inspector stays honest.
            if (npc.Stationary)
            {
                state = npc.CanMove ? BrainState.Moving : BrainState.Idle;
                annoyance = Mathf.Clamp01(annoyance - Time.deltaTime * 0.08f);
                UpdateAnimation();
                return;
            }

            NPCPersonality p = npc.Personality ?? new NPCPersonality();

            // annoyance builds in crowds, faster for high-Irritation NPCs; decays otherwise
            bool crowded = CrowdCount() > 0;
            annoyance = Mathf.Clamp01(annoyance + Time.deltaTime *
                (crowded ? 0.15f + 0.5f * p.Irritation : -0.08f));

            // queued NPCs are driven by the QueueZone, not by decisions
            if (state == BrainState.Queuing)
            {
                if (myQueue == null || !myQueue.IsMember(npc))
                {
                    myQueue = null;
                    state = BrainState.Idle;
                    idleTimer = 0f;
                }
                UpdateAnimation();
                return;
            }

            decisionTimer -= Time.deltaTime;
            if (decisionTimer <= 0f)
            {
                decisionTimer = DecisionInterval + Random.Range(0f, IntervalJitter);
                Decide(p);
            }

            // arrival check for point-to-point states
            if (state == BrainState.Moving || state == BrainState.Investigating ||
                state == BrainState.Avoiding || state == BrainState.Socializing)
            {
                if (Vector3.Distance(npc.Position, currentTarget) <= ArriveDistance)
                    OnArrive(p);
            }

            // idle wait before next decision
            if (state == BrainState.Idle)
            {
                idleTimer -= Time.deltaTime;
                npc.CanMove = false;
            }

            UpdateAnimation();
        }

        void Decide(NPCPersonality p)
        {
            ScanNearby();

            // --- reactive overrides: these beat everything else ---
            NonPC hostile = ClosestHostile();
            NonPC sensorHostile = null;
            if (npc.Sensor != null && npc.Sensor.VisibleHostilesCount > 0)
            {
                foreach (var entry in npc.Sensor.DetectionList.List)
                {
                    if (entry.Hostile && entry.Visible) { sensorHostile = entry.NPC; break; }
                }
            }

            if (hostile != null || sensorHostile != null || annoyance >= 0.75f)
            {
                Vector3 threat = hostile != null ? hostile.Position
                    : sensorHostile != null ? sensorHostile.Position
                    : npc.Position;
                StartAvoid(threat, p);
                MaybeSay(p, 0.6f); // annoyed NPCs complain
                return;
            }

            // proactive behavior only when the NPC is allowed to self-direct
            bool canSelfDirect = npc.Wander || GetZone() != null;
            if (!canSelfDirect)
            {
                MaybeSay(p, 0f);
                return;
            }

            // sometimes just stand around — commuters aren't always on the move
            if (state == BrainState.Idle && Random.value < 0.2f)
                return;

            // --- score candidate actions ---
            Vector3? stimulus = FindStimulus(out float stimulusStrength);
            QueueZone queue = FindBestQueue(p);
            NonPC socialTarget = FindSocialTarget(p);

            float wanderScore = 0.35f;
            float investigateScore = stimulus.HasValue ? (0.1f + 0.7f * p.Kaypoh) * stimulusStrength : 0f;
            float queueScore = queue != null
                ? Mathf.Max(0f, (0.2f + 0.6f * p.Kaypoh) * queue.Attractiveness
                    - 0.3f * p.Irritation - 0.4f * annoyance)
                : 0f;
            float socialScore = socialTarget != null
                ? Mathf.Max(0f, 0.15f + 0.45f * p.Kaypoh + 0.3f * p.Vocal - 0.25f * annoyance)
                : 0f;

            // herd effect: if a nearby NPC is investigating something, curiosity spreads
            if (stimulus == null)
            {
                foreach (NonPC other in nearbyNPCs)
                {
                    SimpleNPCBrain otherBrain = other.GetComponent<SimpleNPCBrain>();
                    if (otherBrain != null && otherBrain.IsInvestigating)
                    {
                        float d = Vector3.Distance(npc.Position, otherBrain.CurrentTarget);
                        if (d < NoticeRadius)
                        {
                            stimulus = otherBrain.CurrentTarget;
                            stimulusStrength = 0.5f * (1f - d / NoticeRadius);
                            investigateScore = (0.1f + 0.7f * p.Kaypoh) * stimulusStrength;
                            break;
                        }
                    }
                }
            }

            // pick the best option (small random tie-break)
            float best = wanderScore + Random.Range(0f, 0.05f);
            System.Action bestAction = () => StartWander(p);

            if (investigateScore > best) { best = investigateScore; bestAction = () => StartInvestigate(stimulus.Value, p); }
            if (queueScore > best)       { best = queueScore;       bestAction = () => StartQueue(queue); }
            if (socialScore > best)     { best = socialScore;     bestAction = () => StartSocialize(socialTarget); }

            bestAction();
            MaybeSay(p, 0f);
        }

        #endregion

        #region Actions

        void StartWander(NPCPersonality p)
        {
            state = BrainState.Moving;
            npc.CanMove = true;

            NPCZone zone = GetZone();
            bool misbehave = Random.value < MisbehaviorChance + (1f - p.Kaypoh) * 0.15f;

            if (zone != null)
            {
                currentTarget = misbehave
                    ? zone.GetRandomPointNear(npc.Position, MisbehaviorRadius, stayInZone: false)
                    : zone.GetRandomPoint();
            }
            else
            {
                currentTarget = RandomNavPoint(npc.Position, 10f);
            }

            npc.SetDestination?.Invoke(currentTarget);
        }

        void StartQueue(QueueZone queue)
        {
            if (queue.Join(npc))
            {
                myQueue = queue;
                state = BrainState.Queuing;
                npc.CanMove = true;
            }
            else
            {
                StartWander(npc.Personality ?? new NPCPersonality());
            }
        }

        void StartInvestigate(Vector3 point, NPCPersonality p)
        {
            state = BrainState.Investigating;
            npc.CanMove = true;
            currentTarget = point + Random.insideUnitSphere * 0.5f;
            currentTarget.y = point.y;
            npc.SetDestination?.Invoke(currentTarget);
        }

        void StartSocialize(NonPC other)
        {
            state = BrainState.Socializing;
            npc.CanMove = true;

            // stand at personal-space distance, on the side facing us
            Vector3 toOther = npc.Position - other.Position;
            toOther.y = 0f;
            Vector3 dir = toOther.sqrMagnitude > 0.01f ? toOther.normalized : Vector3.forward;
            currentTarget = other.Position + dir * PersonalSpace;

            if (NavMesh.SamplePosition(currentTarget, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                currentTarget = hit.position;

            npc.SetDestination?.Invoke(currentTarget);
        }

        void StartAvoid(Vector3 threat, NPCPersonality p)
        {
            state = BrainState.Avoiding;
            npc.CanMove = true;
            annoyance = 0.2f; // calmed down a bit by leaving

            Vector3 away = npc.Position - threat;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
                away = Random.insideUnitSphere;
            away.Normalize();

            NPCZone zone = GetZone();
            currentTarget = zone != null
                ? zone.GetRandomPointNear(npc.Position + away * NoticeRadius, NoticeRadius, stayInZone: true)
                : RandomNavPoint(npc.Position + away * NoticeRadius, NoticeRadius);

            npc.SetDestination?.Invoke(currentTarget);
        }

        void OnArrive(NPCPersonality p)
        {
            switch (state)
            {
                case BrainState.Socializing:
                    // chat chance scales with Vocal
                    MaybeSay(p, 0.8f);
                    break;
                case BrainState.Investigating:
                    MaybeSay(p, 0.4f);
                    break;
            }

            state = BrainState.Idle;
            idleTimer = IdleTime + Random.Range(0f, IdleTime);
            npc.CanMove = false;
        }

        #endregion

        #region Stimulus & Targets

        /// <summary>Finds the most interesting thing nearby (noise, POI, crowd).</summary>
        Vector3? FindStimulus(out float strength)
        {
            strength = 0f;
            Vector3? best = null;

            // heard noise (from the sensor, if present and managed)
            if (npc.Sensor != null && npc.Sensor.NoiseHeard)
            {
                float freshness = 1f - Mathf.Clamp01(npc.Sensor.TimeSinceHeardNoise / 15f);
                best = npc.Sensor.NoisePosition;
                strength = freshness;
            }

            // point of interest
            foreach (NPCPointOfInterest poi in NPCPointOfInterest.All)
            {
                float d = poi.DistanceTo(npc.Position);
                if (d < NoticeRadius + poi.Radius)
                {
                    float s = 0.6f * (1f - d / (NoticeRadius + poi.Radius));
                    if (s > strength) { strength = s; best = poi.transform.position; }
                }
            }

            // cluster of NPCs = something happening
            if (nearbyNPCs.Count >= 3)
            {
                Vector3 centroid = Vector3.zero;
                foreach (NonPC n in nearbyNPCs) centroid += n.Position;
                centroid /= nearbyNPCs.Count;

                float d = Vector3.Distance(npc.Position, centroid);
                float s = 0.5f * (1f - d / NoticeRadius);
                if (s > strength) { strength = s; best = centroid; }
            }

            return best;
        }

        QueueZone FindBestQueue(NPCPersonality p)
        {
            QueueZone best = null;
            float bestScore = 0f;

            foreach (QueueZone q in QueueZone.All)
            {
                if (q.IsFull || q.IsMember(npc)) continue;
                if (q.DistanceToFront(npc.Position) > QueueJoinRadius) continue;

                float score = (0.2f + 0.6f * p.Kaypoh) * q.Attractiveness
                    - 0.3f * p.Irritation - 0.4f * annoyance;

                if (score > bestScore) { bestScore = score; best = q; }
            }

            return best;
        }

        NonPC FindSocialTarget(NPCPersonality p)
        {
            NonPC nearest = NearestNPC();
            if (nearest == null) return null;

            float d = Vector3.Distance(npc.Position, nearest.Position);
            if (d > SocialRadius || d < PersonalSpace * 0.8f) return null;

            return nearest;
        }

        #endregion

        /// <summary>
        /// Externally driven NPCs (e.g. <see cref="NPCPathFollower"/>) report
        /// being bumped/blocked here so annoyance builds even while Stationary.
        /// </summary>
        public void AddAnnoyance(float amount)
        {
            annoyance = Mathf.Clamp01(annoyance + amount);
        }

        #region Speech

        void MaybeSay(NPCPersonality p, float situationBoost)
        {
            if (ChatterLines == null || ChatterLines.Length == 0) return;
            if (Time.time < nextSayTime) return;

            // Vocal controls both frequency and chance; situations boost it
            float chance = Mathf.Clamp01(p.Vocal * (0.15f + situationBoost));
            if (Random.value >= chance) return;

            string line = ChatterLines[Random.Range(0, ChatterLines.Length)];
            npc.Say?.Invoke(line);

            // high Vocal = shorter cooldowns (chattier)
            nextSayTime = Time.time + ChatterCooldown * Mathf.Lerp(1.6f, 0.6f, p.Vocal)
                * Random.Range(0.7f, 1.4f);
        }

        #endregion

        #region Helpers

        static Vector3 RandomNavPoint(Vector3 center, float radius)
        {
            for (int i = 0; i < 30; i++)
            {
                Vector3 offset = Random.insideUnitSphere * radius;
                offset.y = 0f;
                if (NavMesh.SamplePosition(center + offset, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                    return hit.position;
            }
            return center;
        }

        void UpdateAnimation()
        {
            if (npc.SpriteAnimator == null) return;

            bool moving = npc.CanMove && state != BrainState.Idle && state != BrainState.Queuing;
            npc.SpriteAnimator.IsAnimating = moving;
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, NoticeRadius);

            if (Application.isPlaying && currentTarget != Vector3.zero)
            {
                Gizmos.color = state == BrainState.Avoiding ? Color.red : Color.cyan;
                Gizmos.DrawLine(transform.position, currentTarget);
                Gizmos.DrawWireSphere(currentTarget, 0.3f);
            }
        }

        #endregion
    }
}
