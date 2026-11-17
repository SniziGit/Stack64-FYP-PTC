using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

namespace NPC_Systems
{
    public enum NonPCTaskStatus
    {
        Success,
        Failure,
        Running
    }

    public abstract class NonPCTask
    {
        protected NonPC npc;

        public NonPCTask(NonPC npc)
        {
            this.npc = npc;
        }

        public static NonPCTask SelectTaskByUtility(List<NonPCTask> tasks)
        {
            if (tasks == null || tasks.Count == 0)
            {
                return null;
            }

            NonPCTask bestTask = null;
            float highestUtility = float.MinValue;

            foreach (NonPCTask task in tasks)
            {
                float utility = task.GetUtility();

                if (utility > highestUtility)
                {
                    highestUtility = utility;
                    bestTask = task;
                }
            }

            return bestTask;
        }


        public virtual void OnDrawGizmos()
        {
            
        }

        public virtual void OnDrawGizmosSelected()
        {

        }
        public virtual void OnEntry()
        {

        }

        public virtual void OnExit()
        {

        }


        public virtual NonPCTaskStatus OnUpdate()
        {
            return NonPCTaskStatus.Success;
        }

        public virtual float GetUtility()
        {
            return 0f;
        }
    }

}
