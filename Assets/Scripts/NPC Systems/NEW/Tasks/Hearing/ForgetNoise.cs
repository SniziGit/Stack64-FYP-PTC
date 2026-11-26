using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class ForgetNoise : NonPCAction
    {
        protected override TaskStatus OnUpdate()
        {
            sensor.ForgetNoise();
            return TaskStatus.Success;
        }
    }
}
