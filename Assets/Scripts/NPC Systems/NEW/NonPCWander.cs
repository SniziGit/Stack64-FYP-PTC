using UnityEngine;
using UnityEngine.AI;

namespace NPC_Systems
{
    public class NonPCWander : NonPCComponent
    {
        public Area Area;

        enum EState
        {
            Wandering,
            Waiting
        }

        [SerializeField] float maxWaitTime = 3f;
        [SerializeField] float maxWaitTimeRandom = 5f;

        [Space(15f)] float maxWanderTime = 5f;



        [Header("Debugging")]
        [SerializeField] EState state = EState.Wandering;
        [SerializeField] private float waitTime = 0f;

        [SerializeField] private float wanderTime = 0f;

        private void Start()
        {
            if (npc.Wander == true)
            {
                if (Random.Range(0f, 100.0f) > 50f)
                {
                    ChangeState(EState.Wandering);
                }
                else
                {
                    ChangeState(EState.Waiting);
                }
            }
        }

        private void Update()
        {
            if (npc.Wander == false)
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
                npc.Agent.isStopped = false;

                SetRandomDestination();

                wanderTime = maxWanderTime;
            }
            else if (state == EState.Waiting)
            {
                waitTime = maxWaitTime + Random.Range(0f, maxWaitTimeRandom);

                npc.Agent.isStopped = true;

                //npc.Agent.SetDestination(npc.Agent.transform.position);
            }
        }

        bool HasArrived()
        {
            return npc.Agent.remainingDistance <= npc.Agent.stoppingDistance;
        }

        void SetRandomDestination()
        {
            npc.Agent.SetDestination(Area.GetRandomPoint());
        }
    }
}
