using UnityEngine;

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

        public virtual void DrawGizmos()
        {
            
        }

        public virtual void DrawGizmosSelected()
        {

        }

        public virtual NonPCTaskStatus Update()
        {
            return NonPCTaskStatus.Success;
        }

        public virtual float GetUtility()
        {
            return 0f;
        }
    }

}
