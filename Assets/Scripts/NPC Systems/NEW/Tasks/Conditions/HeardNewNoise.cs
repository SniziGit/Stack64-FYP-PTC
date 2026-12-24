using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class HeardNewNoise : NonPCCondition
    {
        public SharedBool OnlyCombatNoise = false;

        protected override TaskStatus OnUpdate()
        {
            if (sensor == null || sensor.NoiseHeard == false)
            {
                return TaskStatus.Failure;
            }

            if (OnlyCombatNoise.Value && sensor.IsCombatNoise == false)
            {
                return TaskStatus.Failure;
            }


            if (sensor.TimeSinceHeardNoise <= 0.1f)
            {
                return TaskStatus.Success;
            }

            return TaskStatus.Failure;
        }
    }
}
