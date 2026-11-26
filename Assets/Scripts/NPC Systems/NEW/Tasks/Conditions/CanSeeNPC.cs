using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class CanSeeNPC : NonPCCondition
    {
        public SharedNonPC Target = new SharedNonPC();


        public CanSeeNPC()
        {
        }

        public CanSeeNPC(SharedNonPC target)
        {
            Target = target;
        }

        protected override TaskStatus OnUpdate()
        {
            if (Target.Value == null)
            {
                return TaskStatus.Failure;
            }

            return sensor.IsVisible(Target.Value) ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
