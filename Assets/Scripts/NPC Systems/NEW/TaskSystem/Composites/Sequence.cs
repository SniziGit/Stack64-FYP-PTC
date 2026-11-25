using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class Sequence : Composite
    {
        protected int currentTaskIndex = 0;
        protected Task currentTask
        {
            get
            {
                try
                {
                    return tasks[currentTaskIndex];
                }
                catch
                {
                    Debug.LogError($"Current task index {currentTaskIndex} out of bounds, task count = {tasks.Count}");
                    return null;
                }
            }
        }

        bool IsCurrentTaskIndexValid()
        {
            return currentTaskIndex >= 0 && currentTaskIndex < tasks.Count;
        }

        public override void OnDrawGizmos()
        {
            if (IsCurrentTaskIndexValid())
            {
                currentTask.OnDrawGizmos();
            }
        }

        public override void OnDrawGizmosSelected()
        {
            if (IsCurrentTaskIndexValid())
            {
                currentTask.OnDrawGizmosSelected();
            }
        }
        protected override void OnEntry()
        {
            currentTaskIndex = 0;

            if (IsCurrentTaskIndexValid())
            {
                Task.Start(currentTask);
            }
        }
        public override float GetUtility()
        {
            float maxUtility = 0f;

            foreach (Task task in tasks)
            {
                float utility = task.GetUtility();

                if (utility > maxUtility)
                {
                    maxUtility = utility;
                }
            }

            return maxUtility;
        }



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

            else if (status == TaskStatus.Failure)
            {
                Task.Stop(currentTask);

                return TaskStatus.Failure;
            }

            return TaskStatus.Running;
        }
    }

}
