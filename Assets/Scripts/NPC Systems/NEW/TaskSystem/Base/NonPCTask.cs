using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public abstract class NonPCTask : Task
    {
        protected NonPC npc;

        protected override void OnAwake()
        {
            npc = Owner.GetComponentInParent<NonPC>();
        }
    }
}
