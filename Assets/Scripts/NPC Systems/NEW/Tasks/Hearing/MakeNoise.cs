using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class MakeNoise : NonPCAction
    {
        public SharedFloat Radius = 5f;

        protected override TaskStatus OnUpdate()
        {
            npc.MakeNoise(new NoiseInfo { Position = npc.Position, Radius = Radius.Value });

            return TaskStatus.Success;
        }
    }
}
