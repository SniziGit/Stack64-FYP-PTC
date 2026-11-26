using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace NPC_Systems.TaskSystem
{
    public class UtilitySelector : Composite
    {
        protected Task currentTask;

        public Task CurrentTask => currentTask;

        public UtilitySelector()
        {
        }

        public UtilitySelector(params Task[] tasks) : base(tasks)
        {
        }

        protected override void OnEntry()
        {
            currentTask = null;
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
            if (UtilityOverride != null)
            {
                return UtilityOverride(this);
            }

            if (currentTask != null)
            {
                return currentTask.GetUtility();
            }

            return DefaultUtility;
        }

        protected override TaskStatus OnUpdate()
        {
            SelectTask();

            if (currentTask != null)
            {
                TaskStatus status = Task.Update(currentTask);

                if (status == TaskStatus.Success)
                {
                    Task.Stop(currentTask);
                    return TaskStatus.Success;
                }
                else if (status == TaskStatus.Failure)
                {
                    Task.Stop(currentTask);
                    currentTask = null;
                }
            }

            return TaskStatus.Running;
        }

        void SelectTask()
        {
            Task bestTask = SelectTaskByUtility(tasks);

            if (bestTask == null)
            {
                Debug.LogError("Utility selector gets null when trying to select best task");
                return;
            }

            if (bestTask == currentTask)
            {
                return;
            }

            //stopping prev task
            if (currentTask != null && currentTask.Active)
            {
                Task.Stop(currentTask);
            }

            //setting and starting new task
            currentTask = bestTask;

            Task.Start(currentTask);
        }

        //void SetCurrentTask(Task task)
        //{
        //    if (currentTask != task)
        //    {
        //        if (task != null)
        //        {
        //            task.OnExit();
        //        }

        //        currentTask = task;

        //        if (currentTask != null)
        //        {
        //            currentTask.OnEntry();
        //        }

        //    }
        //}

        //void PickCurrentTask()
        //{
        //    Task bestTask = Task.SelectTaskByUtility(tasks);

        //    SetCurrentTask(bestTask);
        //}

        protected Task SelectTaskByUtility(List<Task> tasks)
        {
            if (tasks == null || tasks.Count == 0)
            {
                return null;
            }

            if (tasks.Count == 1)
            {
                return tasks[0];
            }

            Task bestTask = null;
            float highestUtility = float.MinValue;

            foreach (Task task in tasks)
            {
                float utility = task.GetUtility();

                if (utility > highestUtility)
                {
                    highestUtility = utility;
                    bestTask = task;
                }
            }

            return bestTask;
        }

    }
}
