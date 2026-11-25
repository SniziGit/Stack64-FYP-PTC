using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NPC_Systems.TaskSystem
{
    public class AIController : NonPCController
    {

        [SerializeField] private NavMeshAgent Agent;

        protected UtilitySelector UtilitySelector = new UtilitySelector();

        private bool utilitySelectorStarted = false;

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

                CreateTasks();

                if (utilitySelectorStarted == false)
                {
                    Task.Awaken(UtilitySelector);
                    Task.Start(UtilitySelector);
                    utilitySelectorStarted = true;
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

        #region Unity Methods

        protected virtual void OnDrawGizmos()
        {
            UtilitySelector.OnDrawGizmos();
        }

        protected virtual void OnDrawGizmosSelected()
        {
            UtilitySelector.OnDrawGizmosSelected();
        }

        protected virtual void Update()
        {
            if (Agent == null)
            {
                return;
            }

            npc.Velocity = Agent.velocity;
            Agent.isStopped = !npc.CanMove;

            Task.Update(UtilitySelector);
        }

        #endregion

        #region Task Management Methods

        protected virtual void CreateTasks()
        {

        }




        #endregion
    }
}
