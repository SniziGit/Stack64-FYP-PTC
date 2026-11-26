using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class HasGroup : NonPCCondition
    {
        protected override TaskStatus OnUpdate()
        {
            return npc.HasGroup() ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
