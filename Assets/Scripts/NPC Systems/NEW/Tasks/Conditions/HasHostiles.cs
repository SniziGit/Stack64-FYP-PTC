using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class HasHostiles : NonPCCondition
    {
        protected override TaskStatus OnUpdate()
        {
            if (sensor.HostilesCount > 0)
            {
                return TaskStatus.Success;
            }

            return TaskStatus.Failure;
        }
    }
}
