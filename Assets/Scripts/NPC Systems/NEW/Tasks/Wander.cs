using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

namespace NPC_Systems.TaskSystem
{
    [System.Serializable]

    public class WanderParameters
    {
        public float SearchRadius = 20f;

        [Space(15f)]
        public float maxWanderTime = 5f;
        public float maxWanderTimeRandom = 5f;


        [Space(15f)]
        public float maxWaitTime = 3f;
        public float maxWaitTimeRandom = 5f;
    }

    public class Wander : NonPCTask
    {
        private WanderParameters parameters;
        enum EState
        {
            Wandering,
            Waiting
        }

        EState state = EState.Wandering;
        private float waitTime = 0f;

        private float wanderTime = 0f;
        Vector3 wanderDestination;

        public Wander(NonPC npc, WanderParameters parameters) : base(npc)
        {
            this.parameters = parameters;
        }

        public override float GetUtility()
        {
            return 1f;
        }

        public override void OnDrawGizmosSelected()
        {
            if (npc == null)
            {
                return;
            }

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(npc.Position, parameters.SearchRadius);

            Gizmos.DrawLine(npc.Position, wanderDestination);
            Gizmos.DrawSphere(wanderDestination, 0.5f);
        }

        protected override void OnEntry()
        {
            if (state == EState.Wandering)
            {
                ChangeState(EState.Wandering);
            }
            else
            {
                npc.SetDestination?.Invoke(wanderDestination);
                npc.CanMove = true;
            }
        }

        protected override TaskStatus OnUpdate()
        {
            if (state == EState.Wandering)
            {
                wanderTime -= Time.deltaTime;

                if (HasArrived() || wanderTime < 0f)
                {
                    ChangeState(EState.Waiting);
                }
            }
            else if (state == EState.Waiting)
            {
                waitTime -= Time.deltaTime;

                if (waitTime < 0f)
                {
                    ChangeState(EState.Wandering);
                }
            }

            return TaskStatus.Running;
        }

        void ChangeState(EState newState)
        {
            state = newState;

            if (state == EState.Wandering)
            {
                npc.CanMove = true;

                SetRandomDestination();

                wanderTime = parameters.maxWanderTime + Random.Range(0f, parameters.maxWanderTimeRandom);
            }
            else if (state == EState.Waiting)
            {
                waitTime = parameters.maxWaitTime + Random.Range(0f, parameters.maxWaitTimeRandom);

                npc.CanMove = false;

                //npc.Agent.SetDestination(npc.Agent.transform.position);
            }
        }

        bool HasArrived()
        {
            return Vector3.Distance(npc.Position, wanderDestination) <= 1f;
        }

        void SetRandomDestination()
        {
            for (int i = 0; i < 1000; i++)
            {
                Vector3 randomDirection = Random.insideUnitSphere * parameters.SearchRadius;
                randomDirection += npc.Position;

                if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                {
                    wanderDestination = hit.position;
                    npc.SetDestination?.Invoke(wanderDestination);
                    return;
                }
            }
        }
    }

}
