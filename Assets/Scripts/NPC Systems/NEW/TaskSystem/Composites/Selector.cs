using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    /// <summary>
    /// Tries each child in order. Returns success on the first child that succeeds,
    /// moves to the next child on failure, and succeeds when all children have failed.
    /// </summary>
    public class Selector : Sequence
    {
        public Selector() { }

        public Selector(params Task[] tasks) : base(tasks) { }

        bool ShouldInterruptLowerPriority(Task task)
        {
            if (task is Composite)
            {
                Composite c = (Composite)task;

                if (c.InterruptLowerPriority && c.EvaluateInterruptConditions() == true)
                {
                    return true;
                }
            }

            return false;
        }

        protected override TaskStatus OnUpdate()
        {
            if (tasks.Count <= 0)
            {
                return TaskStatus.Failure;
            }

            for (int i = 0; i < currentTaskIndex; i++)
            {
                if (ShouldInterruptLowerPriority(tasks[i]))
                {
                    Task.Stop(currentTask);
                    currentTaskIndex = i;
                    Task.Start(currentTask);

                    break;
                }
            }

            TaskStatus status = Task.Update(currentTask);

            if (status == TaskStatus.Success)
            {
                Task.Stop(currentTask);
                return TaskStatus.Success;
            }
            else if (status == TaskStatus.Failure)
            {
                Task.Stop(currentTask);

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
