using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using NPC_Systems.TaskSystem;

namespace NPC_Systems
{
    public class NonPCWander : NonPCComponent
    {
        public NPCZone Area;

        enum EState
        {
            Wandering,
            Waiting
        }

        [Header("Wander State")]
        [SerializeField] float SearchRadius = 20f;
        [Space(15f)] float maxWanderTime = 5f;
        [SerializeField] float maxWanderTimeRandom = 5f;


        [Header("Wait State")]
        [SerializeField] float maxWaitTime = 3f;
        [SerializeField] float maxWaitTimeRandom = 5f;

 


        [Header("Debugging")]
        [SerializeField] EState state = EState.Wandering;
        [SerializeField] private float waitTime = 0f;

        [SerializeField] private float wanderTime = 0f;

        Vector3 wanderDestination;

        private void OnDrawGizmosSelected()
        {
            if (npc == null)
            {
                return;
            }

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, SearchRadius);

            Gizmos.DrawLine(transform.position, wanderDestination);
            Gizmos.DrawSphere(wanderDestination, 0.5f);
        }

        private void Start()
        {
            //if (npc.Wander == true)
            //{
            //    if (Random.Range(0f, 100.0f) > 50f)
            //    {
            //        ChangeState(EState.Wandering);
            //    }
            //    else
            //    {
            //        ChangeState(EState.Waiting);
            //    }
            //}

            ChangeState(EState.Wandering);
        }

        private void OnEnable()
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

        private void Update()
        {
            if (npc.Wander == false || npc.Stationary)
            {
                return;
            }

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
        }

        void ChangeState(EState newState)
        {
            state = newState;

            if (state == EState.Wandering)
            {
                npc.CanMove = true;

                SetRandomDestination();

                wanderTime = maxWanderTime + Random.Range(0f, maxWanderTimeRandom);
            }
            else if (state == EState.Waiting)
            {
                waitTime = maxWaitTime + Random.Range(0f, maxWaitTimeRandom);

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
                Vector3 randomDirection = Random.insideUnitSphere * SearchRadius;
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
