using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace NPC_Systems.TaskSystem
{
    public class UtilitySelector : CompositeTask
    {
        protected Task currentTask;

        public UtilitySelector()
        {

        }

        public override void OnDrawGizmos()
        {
            if (currentTask != null)
            {
                currentTask.OnDrawGizmos();
            }
        }

        public override void OnDrawGizmosSelected()
        {
            if (currentTask != null)
            {
                currentTask.OnDrawGizmosSelected();
            }
        }

        public override float GetUtility()
        {
            if (currentTask != null)
            {
                return currentTask.GetUtility();
            }

            return 0f;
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
