using System.Text.RegularExpressions;
using NPC_Systems.TaskSystem;
using Unity.Cinemachine;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace NPC_Systems
{
    [SelectionBase]
    //[RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(SpriteAnimator))]

    public class NonPC : MonoBehaviour
    {
        public bool CanMove = true;

        public float WalkSpeed = 2f;
        public float RunSpeed = 6.0f;

        //[HideInInspector] public NavMeshAgent Agent;
        [HideInInspector] public SpriteAnimator SpriteAnimator;
        public NonPCSensor Sensor;

        public Vector2Int GridPosition;

        public bool InScene = true;
        public bool Wander = false; //NonPCGroupMember will control

        /// <summary>
        /// When true the NPC ignores its own decision making (SimpleNPCBrain,
        /// NonPCWander) and only moves where an external system (e.g.
        /// <see cref="NPCPathFollower"/>) tells it to.
        /// </summary>
        public bool Stationary = false;
        public Group Group = null;

        public Vector3 Velocity = Vector3.zero;

        public Vector3 Direction { get; private set; } = Vector3.forward;

        public Vector3 Position => transform.position;

        public virtual bool Alive => true;

        [Header("Personalities")]
        [Tooltip("Individual traits: Irritation, Kaypoh (curiosity), Vocal. Used by SimpleNPCBrain.")]
        public NPCPersonality Personality = new NPCPersonality();

        [Tooltip("Zone this NPC prefers to stay in. Used by SimpleNPCBrain when no zone is set on the brain.")]
        public NPCZone HomeZone;

        [Header("Detection")]
        [Tooltip("NPCs with a different faction are considered hostile.")]
        public int Faction = 0;

        [Tooltip("Local offset from the NPC's position used as the sensor origin (e.g. head height).")]
        [SerializeField] Vector3 sensorOffset = Vector3.zero;

        /// <summary>
        /// World-space position used as the origin for sensors.
        /// </summary>
        public Vector3 SensorPosition => transform.TransformPoint(sensorOffset);

        /// <summary>
        /// Whether this NPC considers <paramref name="other"/> hostile.
        /// </summary>
        public virtual bool IsHostile(NonPC other)
        {
            return other != null && other.Faction != Faction;
        }


        #region Noise

        public void MakeNoise(NoiseInfo noiseInfo)
        {
            noiseInfo.Owner = this;

            NoiseSystem.Instance?.MakeNoise(noiseInfo);
        }


        #endregion

        #region Locomotion Delegates

        public UnityAction<Vector3> SetDestination;

        // after setting destination, this returns whether there is a path or not.
        public System.Func<bool> HasPathToDestination;

        public UnityAction<float> SetMaxSpeed;


        #endregion

        #region Other Delegates

        public UnityAction<string> Say; // say something in a speech bubble


        public UnityAction<bool> SetAim;

        #endregion

        #region Speech Helper

        /// <summary>Sends a line to the speech bubble (if a NonPCSpeechBubble is present).</summary>
        public void SayLine(string text)
        {
            Say?.Invoke(text);
        }

        #endregion

        #region Convenient Group Checking Methods

        public bool HasGroup()
        {
            return Group != null;
        }

        public bool IsGroupLeader()
        {
            return Group != null && Group.IsLeader(this);
        }

        public bool IsGroupFollower()
        {
            return HasGroup() && IsGroupLeader() == false;
        }

        public bool GroupHasStragglers()
        {
            return Group != null && Group.HasStragglers();
        }

        #endregion

        #region Untiy Callbacks

        protected virtual void OnEnable()
        {
            try
            {
                NonPCManager.Instance?.AddNonPC(this);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Error while trying to add NPC to NonPCManager: {e.Message}");
            }
        }


        protected virtual void OnDisable()
        {
            try
            {
                NonPCManager.Instance?.RemoveNonPC(this);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Error while trying to remove NPC from NonPCManager: {e.Message}");
            }
        }


        protected virtual void Awake()
        {
            if (Personality == null)
                Personality = new NPCPersonality();

            //Agent = GetComponent<NavMeshAgent>();
            if (SpriteAnimator == null)
            {
                SpriteAnimator = GetComponent<SpriteAnimator>();
            }
            if (SpriteAnimator == null)
            {
                Debug.LogError($"SpriteAnimator component is missing on '{gameObject.name}'");
            }
        }

        protected virtual void LateUpdate()
        {
            //if (CurrentSpeed > 0.1f)
            //{
            //    Direction = Agent.velocity.normalized;
            //}

            Vector3 horizontalVelocity = new Vector3(Velocity.x, 0f, Velocity.z);

            if (horizontalVelocity.sqrMagnitude > 3f)
            {
                Direction = horizontalVelocity.normalized;
            }
        }

        #endregion
    }
}
