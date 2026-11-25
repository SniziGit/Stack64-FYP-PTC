using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class Parallel : Composite
    {
        protected override TaskStatus OnUpdate()
        {
            if (tasks.Count <= 0)
            {
                return TaskStatus.Failure;
            }
        }
    }
}