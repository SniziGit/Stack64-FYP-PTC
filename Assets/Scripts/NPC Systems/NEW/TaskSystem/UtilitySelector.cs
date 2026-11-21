using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class UtilitySelector : CompositeTask
    {
        protected Task currentTask;

        public UtilitySelector()
        {

        }


        public override TaskStatus OnUpdate()
        {
            PickCurrentTask();

            if (currentTask != null)
            {
                return currentTask.OnUpdate();
            }

            return TaskStatus.Success;
        }

        void SetCurrentTask(Task task)
        {
            if (currentTask != task)
            {
                if (task != null)
                {
                    task.OnExit();
                }

                currentTask = task;

                if (currentTask != null)
                {
                    currentTask.OnEntry();
                }

            }
        }

        void PickCurrentTask()
        {
            Task bestTask = Task.SelectTaskByUtility(tasks);

            SetCurrentTask(bestTask);
        }
    }
}
