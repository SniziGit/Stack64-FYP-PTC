using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public enum TaskStatus
    {
        Success,
        Failure,
        Running,
        Inactive // default status of tasks, when a task is stopped without finishing, it goes back to this status.
    }


    internal class TaskViewParameters
    {
        internal bool ShowFoldout = true;
        internal float FinishedTime = -1000.0f;

        /// <summary>
        /// Set when a task finishes to either success or failure,
        /// if set to inactive it means the task hasn't started yet or has been stopped before finishing.
        /// </summary>
        internal TaskStatus FinishedStatus = TaskStatus.Inactive;
    }


    public abstract class Task
    {
        /// <summary>
        /// Used as to detect when Awake is being called more than once.
        /// </summary>
        private bool hasAwaken = false;

        /// <summary>
        /// The game object on which the behavior tree component is.
        /// </summary>
        public GameObject Owner { get; protected set; }

        public BehaviorTree BehaviorTree { get; protected set; }

        public BehaviorTreeData Data => BehaviorTree.Data;

        /// <summary>
        /// Composites and decorators should override this method to set owner of children.
        /// </summary>
        public virtual void SetOwner(GameObject owner)
        {
            Owner = owner;
        }

        public virtual void SetBehaviorTree(BehaviorTree behaviorTree)
        {
            this.BehaviorTree = behaviorTree;
        }

        /// <summary>
        /// You can set the default utility of any task without having to override it by setting this value.
        /// for example: if you want to set the utility of a sequence, you'll have to have a custom child task
        /// where you define the utility, with this value, that won't be necessary.
        /// </summary>
        /// Each class that overrides GetUtility has the freedom to choose what to do with this value.
        /// They can add it to another value, return their own, or do anything they want with it.
        public float DefaultUtility = 0f;

        public System.Func<Task, float> UtilityOverride = null;


        #region Status

        private TaskStatus status = TaskStatus.Inactive;

        public TaskStatus Status
        {
            get
            {
                return status;
            }

            set
            {
                if (status != value)
                {
                    if (value == TaskStatus.Success || value == TaskStatus.Failure)
                    {
                        ViewParameters.FinishedTime = Time.time;
                        ViewParameters.FinishedStatus = value;
                    }
                }

                status = value;
            }
        }

        public bool Active => Status != TaskStatus.Inactive;

        public bool CompareStatus(TaskStatus other)
        {
            return Status == other;
        }


        #endregion


        #region Name and BehaviorTree Viewer Parameters

        /// <summary>
        /// Can be overloaded to display custom text in the BehaviorTree viewer window.
        /// </summary>
        public string Name { get; set; } = "";

        public virtual string FullName
        {
            get
            {
                if (string.IsNullOrEmpty(Name))
                {
                    return GetType().Name;
                }
                else
                {
                    return $"{Name} ({GetType().Name})";
                }
            }
        }


        [HideInInspector]
        internal TaskViewParameters ViewParameters = new TaskViewParameters();


        public bool FoldoutVisible
        {
            get { return ViewParameters.ShowFoldout; }

            set
            {
                ViewParameters.ShowFoldout = value;
            }
        }


        public void SetFoldoutVisible(bool visible)
        {
            ViewParameters.ShowFoldout = visible;
        }


        #endregion


        #region Static Task Manipulation Methods

        public static void Awaken(Task task)
        {
            if (task == null)
            {
                Debug.LogError($"Trying to awaken null task.");
                return;
            }

            if (task.hasAwaken)
            {
                Debug.LogError($"Trying to awaken already awake task '{task.FullName}'.");
                return;
            }

            task.OnAwake();
            task.hasAwaken = true;
        }

        public static void Start(Task task)
        {
            if (task == null)
            {
                Debug.LogError("Trying to start a null task.");
                return;
            }

            if (task.hasAwaken == false)
            {
                Debug.LogError($"Starting task '{task.FullName}' without awakening it first.");
            }

            if (task.CompareStatus(TaskStatus.Running))
            {
                Debug.LogError($"Starting task '{task.FullName}' but it's already running.");
                return;
            }

            // skipping conditions, conditions can't be started or stopped
            if (task is Condition)
            {
                return;
            }

            task.Status = TaskStatus.Running;
            task.OnEntry();
        }

        public static void Stop(Task task)
        {
            if (task == null)
            {
                Debug.LogError("Trying to stop a null task");
                return;
            }

            if (task.hasAwaken == false)
            {
                Debug.LogError($"Stopping task '{task.FullName}' without awakening it first.");
            }

            if (task.CompareStatus(TaskStatus.Inactive))
            {
                Debug.LogError($"Stopping task '{task.FullName}' but it's already inactive.");
                return;
            }

            // skipping conditions, conditions can't be started or stopped
            if (task is Condition)
            {
                return;
            }


            task.Status = TaskStatus.Inactive;
            task.OnExit();
        }

        public static void Restart(Task task)
        {
            if (task.CompareStatus(TaskStatus.Inactive))
            {
                Start(task);
            }
            else
            {
                Stop(task);
                Start(task);
            }
        }


        public static TaskStatus Update(Task task)
        {
            if (task == null)
            {
                Debug.LogError("Trying to update a null task.");
                return TaskStatus.Failure;
            }

            if (task is Condition)
            {
                return UpdateCondition((Condition)task);
            }


            // we do nothing if task has already finished
            // the parent should take care of stopping the task at this point.
            if (task.Status == TaskStatus.Success || task.Status == TaskStatus.Failure)
            {
                return task.Status;
            }

            if (task.Status == TaskStatus.Inactive)
            {
                Debug.LogError($"Trying to update an inactive task {task.FullName}.");
                return TaskStatus.Inactive;
            }


            if (task is Composite)
            {
                return UpdateComposite((Composite)task);
            }

            TaskStatus status = task.OnUpdate();
            task.Status = status;

            return status;
        }


        private static TaskStatus UpdateCondition(Condition condition)
        {
            condition.Status = condition.OnUpdate();

            if (condition.Status != TaskStatus.Success && condition.Status != TaskStatus.Failure)
            {
                Debug.LogError($"Condition '{condition.FullName}' can only return success or failure, but it's returning {condition.Status}.");
            }

            // Inverting the status of the condition if its Invert property is true
            if (condition.Invert)
            {
                condition.Status = (condition.Status == TaskStatus.Success) ? TaskStatus.Failure : TaskStatus.Success;
            }

            return condition.Status;
        }


        private static TaskStatus UpdateComposite(Composite task)
        {
            if (task.EvaluateConditions() == false)
            {
                Stop(task);
                task.Status = TaskStatus.Failure;
                return TaskStatus.Failure;
            }

            if (task.InterruptSelf && task.EvaluateInterruptConditions() == true)
            {
                Restart(task);
                return TaskStatus.Running;
            }

            TaskStatus status = task.OnUpdate();

            return status;
        }


        #endregion


        #region Virtual Methods


        public virtual void OnDrawGizmos()
        {
        }


        public virtual void OnDrawGizmosSelected()
        {
        }


        /// <summary>
        /// Called when the behavior tree is initialized, think of it as a constructor.
        /// </summary>
        protected virtual void OnAwake()
        {
        }


        /// <summary>
        /// Called before the task begins running. Never called for conditions.
        /// </summary>
        // If you have to start this task manually, use Task.Start.
        protected virtual void OnEntry()
        {
        }


        /// <summary>
        /// Called after the task ends on success or failure. Never called for conditions.
        /// </summary>
        // If you have to stop this task manually, use Task.Stop.
        protected virtual void OnExit()
        {
        }


        protected virtual TaskStatus OnUpdate()
        {
            return TaskStatus.Success;
        }


        public virtual float GetUtility()
        {
            if (UtilityOverride != null)
            {
                return UtilityOverride(this);
            }

            return DefaultUtility;
        }


        #endregion

    }

}
