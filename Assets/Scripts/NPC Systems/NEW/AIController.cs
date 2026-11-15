using UnityEngine;
using UnityEngine.AI;

namespace NPC_Systems
{
    public class AIController : NonPCController
    {

        [SerializeField] private NavMeshAgent Agent;

        [Tooltip("The distance at which the AI will start running to catch up to the player.")]
        [SerializeField] private float CatchUpDistance = 5f;


        public override void SetNonPC(NonPC npc)
        {
            if (this.npc != null)
            {
                this.npc.SetDestination -= OnSetDestination;
            }

            base.SetNonPC(npc);

            if (npc != null)
            {
                Agent = GetComponentInParent<NavMeshAgent>();

                npc.SetDestination += OnSetDestination;

                if (Agent == null)
                {
                    Debug.LogError($"NavMeshAgent not found on NPC '{npc.gameObject.name}'");
                }
            }
        }

        void OnSetDestination(Vector3 destination)
        {
            Agent.SetDestination(destination);
        }

        private void OnEnable()
        {
            if (Agent != null)
            {
                Agent.enabled = true;
            }
        }

        private void OnDrawGizmos()
        {
            if (Agent != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(transform.position, Agent.destination);

                Gizmos.DrawWireCube(Agent.destination + Vector3.up * 0.5f, new Vector3(0.1f, 1f, 0f));
            }
        }

        private void OnDisable()
        {
            if (Agent != null)
            {
                Agent.enabled = false;
            }
        }

        protected void Update()
        {
            if (Agent == null)
            {
                return;
            }

            UpdateSpeed();

            npc.Velocity = Agent.velocity;
            Agent.isStopped = !npc.CanMove;
        }

        void UpdateSpeed()
        {
            // Set speed to walk speed
            Agent.speed = npc.WalkSpeed;

            //SPEEDBOST, REMOVE IF DW
            if (npc.Group != null && npc.Group.IsLeader(npc) == false)
            {
                float distToFormation = npc.Group.GetDistanceToFormation(npc);
                float speedBoost = Mathf.InverseLerp(0.5f, CatchUpDistance, distToFormation);

                // if leader is running, everyone runs
                NonPC leader = npc.Group.GetLeader();

                if (Mathf.Abs(leader.Velocity.magnitude - leader.RunSpeed) <= 0.5f)
                {
                    speedBoost = 1f;
                }

                float speed = Mathf.Lerp(npc.WalkSpeed, npc.RunSpeed, speedBoost);

                Agent.speed = speed;
            }

        }
    }
}
