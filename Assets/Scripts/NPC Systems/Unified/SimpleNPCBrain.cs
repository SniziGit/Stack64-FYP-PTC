using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using NPC_Systems.TaskSystem;

namespace NPC_Systems
{
    /// <summary>
    /// Minimal NPC brain for chase/flee/spectate/photo.
    /// NPCs wander, chase (pinned or random within zone), flee around the zone ring,
    /// and Kaypoh NPCs spectate from the zone edge or take photos while idle.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class SimpleNPCBrain : NonPCComponent
    {
        public enum BrainState { Idle, Moving, Investigating, Chasing, Fleeing, TakingPhoto }

        [Header("Zone")]
        public NPCZone Zone;

        [Header("Decision Making")]
        public float DecisionInterval = 2f;
        public float IntervalJitter = 1.5f;
        public float ArriveDistance = 1f;
        public float IdleTime = 2f;

        [Header("Spectate")]
        [Tooltip("Distance at which NPCs notice a chase and walk to the zone edge to watch.")]
        public float SpectateRadius = 15f;
        [Tooltip("Kaypoh needed before an NPC bothers to watch/take photos.")]
        [Range(0f, 1f)] public float SpectateMinKaypoh = 0.4f;
        [Tooltip("Idle NPCs take photos from their current spot instead of walking to the perimeter.")]
        public bool IdleTakesPhotos = true;

        [Header("Perimeter Gathering")]
        [Tooltip("Distance between perimeter navigation waypoints.")]
        public float PerimeterWaypointSpacing = 2f;
        [Tooltip("How far inside the zone boundary NPCs gather.")]
        public float PerimeterInset = 1.5f;
        [Tooltip("Distance required before moving to the next waypoint.")]
        public float PerimeterArriveDistance = 0.8f;
        // Perimeter navigation
        readonly List<Vector3> perimeterRoute = new List<Vector3>();
        int perimeterRouteIndex;
        bool hasReachedPerimeter;

        [Header("Chase")]
        [Tooltip("Allow this NPC to chase others. Auto-enabled for story NPCs.")]
        public bool CanChase;
        [Tooltip("Specific NPC to chase. When set, this NPC prioritizes them over random targets.")]
        public NonPC ChaseTarget;
        [Tooltip("Distance at which the chase ends in a tag.")]
        public float ChaseCatchDistance = 1.2f;
        [Tooltip("Chaser speed multiplier vs RunSpeed.")]
        public float ChaseSpeedMultiplier = 1.25f;
        [Tooltip("How often a fleeing NPC picks a new escape point.")]
        public float FleeRefreshInterval = 0.6f;

        [Header("Photo Bug")]
        [Tooltip("Child GameObject toggled on while taking photos. Should start disabled.")]
        public GameObject Phone;
        [Tooltip("Child GameObject toggled on for each shot. Should start disabled.")]
        public GameObject Flash;
        [Tooltip("Base chance per idle moment to take photos. Scaled by Kaypoh.")]
        [Range(0f, 1f)] public float PhotoChance = 0.4f;
        [Tooltip("Minimum seconds between photo sessions.")]
        public float PhotoCooldown = 20f;
        [Tooltip("How long the phone stays out.")]
        public float PhotoDuration = 4f;
        [Tooltip("Seconds between shots while the phone is out.")]
        public float FlashInterval = 1.1f;
        [Tooltip("How long each flash stays visible.")]
        public float FlashDuration = 0.15f;

        [Header("Debug")]
        [SerializeField] BrainState state = BrainState.Idle;
        [SerializeField] Vector3 currentTarget;

        public BrainState State => state;
        public Vector3 CurrentTarget => currentTarget;

        readonly List<NonPC> nearbyNPCs = new List<NonPC>();
        readonly Collider[] overlapBuffer = new Collider[64];

        float decisionTimer;
        float idleTimer;
        NonPC chaseTarget;
        SimpleNPCBrain chaseTargetBrain;
        SimpleNPCBrain chasedBy;
        float chaseRefreshTimer;
        float fleeRefreshTimer;
        float photoTimer;
        float nextFlashTime;
        float flashHideTime;
        float nextPhotoTime;
        bool isStoryCharacter;
        NPCZone cachedZone;
        NPCPathFollower pathFollower;

        bool ChaseAllowed => CanChase || isStoryCharacter;

        bool hasBehaviorTree;

        protected override void Awake()
        {
            base.Awake();
            EnsureMover();
            pathFollower = GetComponent<NPCPathFollower>();
            hasBehaviorTree = GetComponent<BehaviorTree>() != null;
            isStoryCharacter = GetComponent<DialogueNPCTrigger>() != null ||
                               GetComponent<Storyline.NPCStorylineController>() != null;
            if (Phone != null) Phone.SetActive(false);
            if (Flash != null) Flash.SetActive(false);
            NonPCWander wander = GetComponent<NonPCWander>();
            if (wander != null) wander.enabled = false;
        }

        void EnsureMover()
        {
            if (npc == null || npc.SetDestination != null) return;
            if (GetComponent<NavMeshAgent>() == null) gameObject.AddComponent<NavMeshAgent>();
            if (GetComponent<AIController>() == null) gameObject.AddComponent<AIController>();
        }

        NPCZone GetZone()
        {
            if (Zone != null) return Zone;
            if (npc.HomeZone != null) return npc.HomeZone;
            return cachedZone ??= FindFirstObjectByType<NPCZone>();
        }

        void ScanNearby()
        {
            nearbyNPCs.Clear();
            int count = Physics.OverlapSphereNonAlloc(
                npc.SensorPosition, SpectateRadius, overlapBuffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                NonPC other = overlapBuffer[i].GetComponentInParent<NonPC>();
                if (other != null && other != npc && other.Alive)
                    nearbyNPCs.Add(other);
            }
        }

        void Update()
        {
            if (npc == null || hasBehaviorTree) return;

            // chase/flee/photo keep running even for externally driven
            // (Stationary) NPCs — they override the path follower temporarily
            if (state == BrainState.Chasing) { UpdateChase(); UpdateAnimation(); return; }
            if (state == BrainState.Fleeing) { UpdateFlee(); UpdateAnimation(); return; }
            if (state == BrainState.TakingPhoto) { UpdatePhoto(); UpdateAnimation(); return; }

            if (npc.Stationary)
            {
                state = npc.CanMove ? BrainState.Moving : BrainState.Idle;
                decisionTimer -= Time.deltaTime;
                if (decisionTimer <= 0f)
                {
                    decisionTimer = DecisionInterval + Random.Range(0f, IntervalJitter);
                    DecideChaseOnly();
                }

                // idle-point NPCs can still pull out their phone
                if (state == BrainState.Idle && IdleTakesPhotos)
                    TryStartPhoto();

                UpdateAnimation();
                return;
            }

            decisionTimer -= Time.deltaTime;
            if (decisionTimer <= 0f)
            {
                decisionTimer = DecisionInterval + Random.Range(0f, IntervalJitter);
                Decide();
            }

            if (state == BrainState.Moving || state == BrainState.Investigating)
            {
                float distance = Vector3.Distance(
                    npc.Position,
                    currentTarget);

                if (perimeterRoute.Count > 0)
                {
                    if (distance <= PerimeterArriveDistance)
                    {
                        perimeterRouteIndex++;

                        if (perimeterRouteIndex >= perimeterRoute.Count)
                        {
                            perimeterRoute.Clear();
                            perimeterRouteIndex = 0;

                            hasReachedPerimeter = true;
                            Settle();
                        }
                        else
                        {
                            currentTarget = perimeterRoute[perimeterRouteIndex];
                            npc.SetDestination?.Invoke(currentTarget);
                        }
                    }
                }
                else if (distance <= ArriveDistance)
                {
                    Settle();
                }
            }

            if (state == BrainState.Idle)
            {
                idleTimer -= Time.deltaTime;
                npc.CanMove = false;

                // spectating NPCs always take photos from the perimeter
                if (state == BrainState.Investigating || IdleTakesPhotos)
                    TryStartPhoto();
            }

            UpdateAnimation();
        }
        /// <summary>Stationary (path/idle-driven) NPCs only react to chases —
        /// wandering/spectating would fight the path follower.</summary>
        void DecideChaseOnly()
        {
            ScanNearby();
            NonPC target = ChaseAllowed ? FindChaseTarget() : null;
            if (target != null)
                StartChase(target);
        }

        void Decide()
        {
            ScanNearby();

            NPCPersonality p = npc.Personality ?? new NPCPersonality();

            NonPC chaseTarget = ChaseAllowed ? FindChaseTarget() : null;
            bool hasFixedTarget = chaseTarget != null && chaseTarget == ChaseTarget;

            Vector3? spectatePoint = FindSpectatePoint(p);

            // Score each possible behaviour.
            float chaseScore = chaseTarget != null
                ? (hasFixedTarget ? 0.95f : 0.3f)
                : 0f;

            float spectateScore = spectatePoint.HasValue
                ? Mathf.Max(0f, 0.45f * p.Kaypoh)
                : 0f;

            // Kaypoh NPCs that have reached the perimeter should not
            // randomly wander away from their gathering position.
            float wanderScore = (p.Kaypoh >= SpectateMinKaypoh && hasReachedPerimeter)
                ? -1f
                : 0.2f;

            float best = wanderScore + Random.Range(0f, 0.05f);

            System.Action bestAction = () => StartWander();

            // Chase remains an available behaviour, even after gathering.
            if (chaseScore > best)
            {
                best = chaseScore;
                bestAction = () => StartChase(chaseTarget);
            }

            // NPCs can still react to nearby chases by spectating.
            if (spectateScore > best)
            {
                best = spectateScore;
                bestAction = () => StartInvestigate(spectatePoint.Value);
            }

            bestAction();
        }

        void StartWander()
        {
            NPCPersonality p = npc.Personality ?? new NPCPersonality();
            NPCZone zone = GetZone();

            // Kaypoh NPCs that have already reached their perimeter
            // position should remain there instead of wandering again.
            if (p.Kaypoh >= SpectateMinKaypoh && hasReachedPerimeter)
            {
                state = BrainState.Idle;
                npc.CanMove = false;
                return;
            }

            if (zone == null)
            {
                Settle();
                return;
            }

            if (p.Kaypoh >= SpectateMinKaypoh)
            {
                StartPerimeterMove(
                    zone,
                    zone.GetEdgePoint(),
                    BrainState.Moving);

                return;
            }

            // Normal NPC wandering.
            Vector3 wanderPoint = zone.GetRandomPoint();

            state = BrainState.Moving;
            npc.CanMove = true;
            currentTarget = wanderPoint;
            npc.SetDestination?.Invoke(wanderPoint);
        }

        void StartInvestigate(Vector3 point)
        {
            NPCZone zone = GetZone();
            NPCPersonality p = npc.Personality ?? new NPCPersonality();

            if (zone != null && p.Kaypoh >= SpectateMinKaypoh)
            {
                StartPerimeterMove(
                    zone,
                    point,
                    BrainState.Investigating);

                return;
            }

            state = BrainState.Investigating;
            npc.CanMove = true;

            currentTarget = point + Random.insideUnitSphere * 0.5f;
            currentTarget.y = point.y;

            npc.SetDestination?.Invoke(currentTarget);
        }

        void StartPerimeterMove(NPCZone zone,Vector3 destination,BrainState newState)
        {
            if (zone == null)
                return;

            perimeterRoute.Clear();
            perimeterRouteIndex = 0;
            hasReachedPerimeter = false;

            perimeterRoute.AddRange(
                zone.GetPerimeterRoute(
                    npc.Position,
                    destination,
                    PerimeterWaypointSpacing,
                    PerimeterInset));

            if (perimeterRoute.Count == 0)
            {
                hasReachedPerimeter = true;
                Settle();
                return;
            }

            state = newState;
            npc.CanMove = true;

            currentTarget = perimeterRoute[0];
            npc.SetDestination?.Invoke(currentTarget);
        }

        public void StartChase(NonPC target)
        {
            if (!ChaseAllowed || target == null || target == npc || !target.Alive)
                return;

            BeginRun(BrainState.Chasing, npc.RunSpeed * ChaseSpeedMultiplier);
            chaseTarget = target;
            chaseTargetBrain = target.GetComponent<SimpleNPCBrain>();
            chaseRefreshTimer = 0f;
            currentTarget = target.Position;
            npc.SetDestination?.Invoke(currentTarget);
            chaseTargetBrain?.NotifyChasedBy(this);
        }

        void UpdateChase()
        {
            chaseRefreshTimer -= Time.deltaTime;
            bool valid = chaseTarget != null && chaseTarget.Alive;

            // pinned targets chase anywhere — zone/leash rules only apply
            // to randomly picked targets
            bool pinned = chaseTarget == ChaseTarget;

            if (valid && !pinned)
            {
                NPCZone zone = GetZone();
                if (zone != null && !zone.Contains(chaseTarget.Position))
                    valid = false;

                float giveUpDistance = zone != null ? zone.InnerRadius * 2.5f + 4f : SpectateRadius * 1.5f;
                if (valid && Vector3.Distance(npc.Position, chaseTarget.Position) > giveUpDistance)
                    valid = false;
            }

            if (!valid) { EndChase(); return; }

            if (Vector3.Distance(npc.Position, chaseTarget.Position) <= ChaseCatchDistance)
            {
                SimpleNPCBrain caughtBrain = chaseTargetBrain;
                EndChase();
                caughtBrain?.ReactToBeingTagged(npc);
                return;
            }

            if (chaseRefreshTimer <= 0f)
            {
                chaseRefreshTimer = 0.4f;
                currentTarget = chaseTarget.Position;
                npc.SetDestination?.Invoke(currentTarget);
            }
        }

        void EndChase()
        {
            if (chaseTargetBrain != null) chaseTargetBrain.ClearChasedBy(this);
            chaseTarget = null;
            chaseTargetBrain = null;
            Settle();
        }

        public void NotifyChasedBy(SimpleNPCBrain chaser)
        {
            chasedBy = chaser;
            fleeRefreshTimer = 0f;
            if (state == BrainState.Chasing || state == BrainState.Fleeing) return;
            StartFlee();
        }

        public void ClearChasedBy(SimpleNPCBrain chaser)
        {
            if (chasedBy != chaser) return;
            chasedBy = null;
            if (state == BrainState.Fleeing) EndFlee();
        }

        void StartFlee()
        {
            BeginRun(BrainState.Fleeing, npc.RunSpeed);
            fleeRefreshTimer = 0f;
            PickFleePoint();
            npc.SetDestination?.Invoke(currentTarget);
        }

        void PickFleePoint()
        {
            NPCZone zone = GetZone();
            if (zone != null)
            {
                float ringRadius = Mathf.Max(2f, zone.InnerRadius * 0.7f);
                Vector3 center = zone.transform.position;
                Vector3 toChaser = chasedBy != null ? chasedBy.npc.Position - center : npc.Position - center;
                toChaser.y = 0f;
                float chaserAngle = toChaser.sqrMagnitude > 0.01f ? Mathf.Atan2(toChaser.z, toChaser.x) * Mathf.Rad2Deg : 0f;
                float angle = (chaserAngle + Random.Range(70f, 130f)) * Mathf.Deg2Rad;
                Vector3 ringPoint = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * ringRadius;
                currentTarget = zone.GetRandomPointNear(ringPoint, 1.5f, stayInZone: true);
            }
            else
            {
                Vector3 threatPos = chasedBy != null ? chasedBy.npc.Position : npc.Position + Vector3.forward;
                Vector3 away = npc.Position - threatPos;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) { away = Random.insideUnitSphere; away.y = 0f; }
                away.Normalize();
                currentTarget = RandomNavPoint(npc.Position + away * Random.Range(4f, 7f), 3f);
            }
        }

        void UpdateFlee()
        {
            if (chasedBy == null || chasedBy.npc == null || !chasedBy.npc.Alive || chasedBy.state != BrainState.Chasing)
            { EndFlee(); return; }

            fleeRefreshTimer -= Time.deltaTime;
            if (fleeRefreshTimer <= 0f)
            {
                fleeRefreshTimer = FleeRefreshInterval;
                PickFleePoint();
                npc.SetDestination?.Invoke(currentTarget);
            }
        }

        void EndFlee()
        {
            chasedBy = null;
            Settle();
        }

        void BeginRun(BrainState newState, float speed)
        {
            perimeterRoute.Clear();
            perimeterRouteIndex = 0;
            hasReachedPerimeter = false;

            CancelPhoto();

            if (pathFollower != null) pathFollower.YieldToBrain = true;

            state = newState;
            npc.CanMove = true;
            npc.SetMaxSpeed?.Invoke(speed);
        }

        void Settle()
        {
            perimeterRoute.Clear();
            perimeterRouteIndex = 0;

            if (pathFollower != null) pathFollower.YieldToBrain = false;

            state = BrainState.Idle;
            idleTimer = IdleTime * 0.5f + Random.Range(0f, IdleTime * 0.5f);

            if (ChaseTarget != null)
            {
                idleTimer = 0.3f;
                decisionTimer = 0.2f;
            }

            npc.CanMove = false;
            npc.SetMaxSpeed?.Invoke(npc.WalkSpeed);
        }

        public void ReactToBeingTagged(NonPC tagger)
        {
            if (state != BrainState.Chasing && tagger != null && tagger.Alive && !tagger.Stationary && ChaseAllowed)
                StartChase(tagger);
        }

        void TryStartPhoto()
        {
            if (Phone == null || Time.time < nextPhotoTime) return;
            if (!IdleTakesPhotos && state != BrainState.Idle) return;

            NPCPersonality p = npc.Personality ?? new NPCPersonality();

            // photos only happen inside a point of interest's radius
            bool inPoi = false;
            foreach (NPCPointOfInterest poi in NPCPointOfInterest.All)
            {
                if (poi.DistanceTo(npc.Position) <= poi.Radius)
                {
                    inPoi = true;
                    break;
                }
            }
            if (!inPoi) return;

            float chance = Mathf.Clamp01(PhotoChance * (0.3f + 1.4f * p.Kaypoh));

            if (Random.value >= chance) return;

            StartPhoto();
        }

        void StartPhoto()
        {
            CancelPhoto();
            if (pathFollower != null) pathFollower.YieldToBrain = true;
            state = BrainState.TakingPhoto;
            npc.CanMove = false;
            photoTimer = PhotoDuration;
            nextFlashTime = Time.time + 0.5f;
            Phone.SetActive(true);
        }

        void UpdatePhoto()
        {
            photoTimer -= Time.deltaTime;
            if (Flash != null && Flash.activeSelf && Time.time >= flashHideTime)
                Flash.SetActive(false);
            if (Time.time >= nextFlashTime)
            {
                nextFlashTime = Time.time + FlashInterval * Random.Range(0.8f, 1.2f);
                ShowFlash();
            }
            if (photoTimer <= 0f) EndPhoto();
        }

        void ShowFlash()
        {
            if (Flash == null) return;
            Flash.SetActive(true);
            flashHideTime = Time.time + FlashDuration;
        }

        void EndPhoto()
        {
            CancelPhoto();
            Settle();
            nextPhotoTime = Time.time + PhotoCooldown * Random.Range(0.7f, 1.3f);
        }

        void CancelPhoto()
        {
            if (Phone != null) Phone.SetActive(false);
            if (Flash != null) Flash.SetActive(false);
        }

        Vector3? FindSpectatePoint(NPCPersonality p)
        {
            if (p.Kaypoh < SpectateMinKaypoh) return null;

            SimpleNPCBrain actor = null;
            float bestDist = float.MaxValue;
            foreach (NonPC other in nearbyNPCs)
            {
                SimpleNPCBrain ob = other.GetComponent<SimpleNPCBrain>();
                if (ob == null) continue;
                if (ob.state != BrainState.Chasing && ob.state != BrainState.Fleeing) continue;
                float d = (other.Position - npc.Position).sqrMagnitude;
                if (d < bestDist) { bestDist = d; actor = ob; }
            }
            if (actor == null) return null;

            NPCZone zone = GetZone();
            if (zone == null) return null;

            // gather on the zone's actual perimeter, offset to the side of the action
            Vector3 center = zone.transform.position;
            Vector3 toActor = actor.npc.Position - center;
            toActor.y = 0f;
            float actorAngle = toActor.sqrMagnitude > 0.01f ? Mathf.Atan2(toActor.z, toActor.x) : 0f;
            float desired = actorAngle + Random.Range(35f, 80f) * (Random.value < 0.5f ? -1f : 1f) * Mathf.Deg2Rad;

            // sample a few edge points, keep the one closest to the desired angle
            Vector3 best = zone.GetEdgePoint();
            float bestDiff = float.MaxValue;
            for (int i = 0; i < 6; i++)
            {
                Vector3 pt = zone.GetEdgePoint();
                Vector3 d = pt - center;
                d.y = 0f;
                float diff = Mathf.Abs(Mathf.DeltaAngle(
                    Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg, desired * Mathf.Rad2Deg));
                if (diff < bestDiff) { bestDiff = diff; best = pt; }
            }
            return best;
        }

        NonPC FindChaseTarget()
        {
            // pinned target always wins — no radius/zone restrictions
            if (ChaseTarget != null && ChaseTarget != npc && ChaseTarget.Alive)
                return ChaseTarget;

            NPCZone zone = GetZone();
            NonPC best = null;
            float bestScore = 0f;

            foreach (NonPC other in nearbyNPCs)
            {
                if (other == null || !other.Alive) continue;
                float d = Vector3.Distance(npc.Position, other.Position);
                if (d > SpectateRadius) continue;
                if (zone != null && !zone.Contains(other.Position)) continue;

                SimpleNPCBrain otherBrain = other.GetComponent<SimpleNPCBrain>();
                if (otherBrain != null && otherBrain.state == BrainState.Fleeing) continue;

                float score = 1f - d / SpectateRadius;
                if (score > bestScore) { bestScore = score; best = other; }
            }
            return best;
        }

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
            NavMeshAgent agent = GetComponent<NavMeshAgent>();
            npc.SpriteAnimator.SetMovingFromAgent(agent);
        }
    }
}
