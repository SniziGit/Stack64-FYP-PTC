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

        #region Events

        public UnityAction<Vector3> SetDestination;
        public UnityAction<float> SetMaxSpeed;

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
