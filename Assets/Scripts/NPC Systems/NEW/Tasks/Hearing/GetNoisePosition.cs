using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class GetNoisePosition : NonPCAction
    {
        public SharedVector3 NoisePosition = new SharedVector3();

        public GetNoisePosition() { }

        public GetNoisePosition(SharedVector3 noisePosition)
        {
            NoisePosition = noisePosition;
        }

        protected override TaskStatus OnUpdate()
        {
            NoisePosition.Value = sensor.NoisePosition;
            return TaskStatus.Success;
        }
    }
}
