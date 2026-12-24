using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class HeardNoise : NonPCCondition
    {
        public SharedBool OnlyCombatNoise = false;

        protected override TaskStatus OnUpdate()
        {
            if (sensor == null)
            {
                return TaskStatus.Failure;
            }

            if (OnlyCombatNoise.Value && sensor.IsCombatNoise == false)
            {
                return TaskStatus.Failure;
            }

            return sensor.NoiseHeard ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
