using System.Text.RegularExpressions;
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

        public bool InScene = true;
        public bool Wander = false; //NonPCGroupMember will control
        public Group Group = null;

        public Vector3 Velocity = Vector3.zero;

        public Vector3 Direction { get; private set; } = Vector3.forward;

        public Vector3 Position => transform.position;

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

        #region Convenient Group Checking Methods

        public bool HasGroup()
        {
            return Group != null;
        }

        public bool IsGroupLeader()
        {
            return Group.IsLeader(this);
        }

        public bool IsGroupFollower()
        {
            return IsGroupLeader() == false;
        }

        public bool GroupHasStragglers()
        {
            return Group.HasStragglers();
        }

        #endregion

        #region Untiy Callbacks

        private void Awake()
        {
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

        private void LateUpdate()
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
