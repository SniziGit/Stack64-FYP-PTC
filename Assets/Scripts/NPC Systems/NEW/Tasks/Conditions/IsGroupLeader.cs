using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class IsGroupLeader : NonPCCondition
    {
        protected override TaskStatus OnUpdate()
        {
            return npc.HasGroup() && npc.IsGroupLeader() ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
