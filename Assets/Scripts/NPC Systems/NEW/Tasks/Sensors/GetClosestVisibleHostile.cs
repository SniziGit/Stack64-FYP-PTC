using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class GetClosestVisibleHostile : NonPCAction
    {
        public SharedNonPC Target = new SharedNonPC();

        protected override TaskStatus OnUpdate()
        {
            if (sensor.VisibleHostilesCount <= 0)
            {
                return TaskStatus.Failure;
            }

            foreach (DetectionEntry entry in sensor.DetectionList.List)
            {
                if (entry.Hostile && entry.Visible)
                {
                    Target.Value = entry.NPC;
                    return TaskStatus.Success;
                }
            }

            return TaskStatus.Failure;
        }
    }
}
