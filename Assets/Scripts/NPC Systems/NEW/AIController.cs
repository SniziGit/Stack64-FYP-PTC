using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NPC_Systems.TaskSystem
{
    public class AIController : NonPCController
    {
        [SerializeField, HideInInspector]
        private NavMeshAgent Agent;

        // Instead of forcing the AIController to have a UtilitySelector, we use a BehaviorTree component instead.
        //public UtilitySelector UtilitySelector = new UtilitySelector();


        public override void SetNonPC(NonPC npc)
        {
            if (this.npc != null)
            {
                this.npc.SetDestination -= OnSetDestination;
                this.npc.SetMaxSpeed -= OnSetMaxSpeed;
                this.npc.HasPathToDestination -= OnHasPathToDestination;
            }

            base.SetNonPC(npc);

            if (npc != null)
            {
                Agent = GetComponentInParent<NavMeshAgent>();

                if (Agent == null)
                {
                    Debug.LogError($"NavMeshAgent not found on NPC '{npc.gameObject.name}'.");
                    return;
                }

                // NPCs only move to a destination; facing is handled by SpriteAnimator.
                Agent.updateRotation = false;
                Agent.speed = npc.WalkSpeed;

                npc.SetDestination += OnSetDestination;
                npc.SetMaxSpeed += OnSetMaxSpeed;
                npc.HasPathToDestination += OnHasPathToDestination;
            }
        }


        bool OnHasPathToDestination()
        {
            if (Agent == null) return false;
            return Agent.pathStatus != NavMeshPathStatus.PathInvalid;
        }


        void OnSetDestination(Vector3 destination)
        {
            if (Agent == null) return;
            Agent.SetDestination(destination);
        }


        void OnSetMaxSpeed(float maxSpeed)
        {
            if (Agent == null) return;
            Agent.speed = maxSpeed;
        }


        #region Unity Methods

        protected virtual void Update()
        {
            if (Agent == null)
            {
                return;
            }

            npc.Velocity = Agent.velocity;
            Agent.isStopped = !npc.CanMove;
        }

        #endregion

    }
}
