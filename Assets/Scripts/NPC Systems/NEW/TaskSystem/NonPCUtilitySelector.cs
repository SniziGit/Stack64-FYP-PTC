using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    public class NonPCUtilitySelector : NonPCTask
    {
        protected List<NonPCTask> tasks = new List<NonPCTask>();
        protected NonPCTask currentTask;

        public NonPCUtilitySelector(NonPC npc) : base(npc)
        {

        }

        public void CreateTasks(params NonPCTask[] tasks)
        {
            this.tasks.Clear();

            foreach (NonPCTask task in tasks)
            {
                this.tasks.Add(task);
            }
        }

        public override NonPCTaskStatus OnUpdate()
        {
            PickCurrentTask();

            if (currentTask != null)
            {
                return currentTask.OnUpdate();
            }

            return NonPCTaskStatus.Success;
        }

        void SetCurrentTask(NonPCTask task)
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
            NonPCTask bestTask = NonPCTask.SelectTaskByUtility(tasks);

            SetCurrentTask(bestTask);
        }
    }
}
