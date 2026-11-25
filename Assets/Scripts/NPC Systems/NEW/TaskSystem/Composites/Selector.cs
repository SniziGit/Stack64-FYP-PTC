using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    /// <summary>
    /// Tries each child in order. Returns success on the first child that succeeds,
    /// moves to the next child on failure, and succeeds when all children have failed.
    /// </summary>
    public class Selector : Sequence
    {
        protected override TaskStatus OnUpdate()
        {
            if (tasks.Count <= 0)
            {
                return TaskStatus.Failure;
            }

            TaskStatus status = Task.Update(currentTask);

            if (status == TaskStatus.Success)
            {
                Task.Stop(currentTask);
                return TaskStatus.Success;
            }
            else if (status == TaskStatus.Failure)
            {
                currentTaskIndex++;

                if (currentTaskIndex >= tasks.Count)
                {
                    return TaskStatus.Success;
                }
                else
                {
                    Task.Start(currentTask);
                }
            }

            return TaskStatus.Running;
        }
    }
}
