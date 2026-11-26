using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class HasVisibleHostiles : NonPCCondition
    {
        protected override TaskStatus OnUpdate()
        {
            if (sensor.VisibleHostilesCount > 0)
            {
                return TaskStatus.Success;
            }

            return TaskStatus.Failure;
        }
    }
}
