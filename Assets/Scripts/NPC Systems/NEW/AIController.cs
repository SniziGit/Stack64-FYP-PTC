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
                this.npc.SetMaxSpeed -= OnSetMaxSpeed;
            }

            base.SetNonPC(npc);

            if (npc != null)
            {
                Agent = GetComponentInParent<NavMeshAgent>();

                Agent.speed = npc.WalkSpeed;

                npc.SetDestination += OnSetDestination;
                npc.SetMaxSpeed += OnSetMaxSpeed;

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

        void OnSetMaxSpeed(float maxSpeed)
        {
            Agent.speed = maxSpeed;
        }

        private void OnEnable()
        {
  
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
            
        }

        protected virtual void Update()
        {
            if (Agent == null)
            {
                return;
            }

            npc.Velocity = Agent.velocity;
            Agent.isStopped = !npc.CanMove;
        }
    }
}
