using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class Sequence : CompositeTask
    {
        int currentTaskIndex = 0;
        Task currentTask
        {
            get
            {
                return tasks[currentTaskIndex];
            }
        }

        public override void OnEntry()
        {
            currentTaskIndex = 0;
        }

        public override TaskStatus OnUpdate()
        {
            if (tasks.Count <= 0)
            {
                return TaskStatus.Failure;
            }

            TaskStatus status = currentTask.OnUpdate();

            if (status == TaskStatus.Success)
            {
                currentTaskIndex++;

                if (currentTaskIndex >= tasks.Count)
                {
                    return TaskStatus.Success;
                }
            }

            else if (status == TaskStatus.Failure)
            {
                return TaskStatus.Failure;
            }

            return TaskStatus.Running;
        }
    }

}
