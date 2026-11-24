using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public enum TaskStatus
    {
        Success,
        Failure,
        Running,
        Inactive // default status of a task. when a task is stopped without finishing, it goes back to this status..
    }

    public abstract class Task
    {
        /// <summary>
        /// Used as to detect when Awake is being called more than once
        /// </summary>
        private bool hasAwaken = false;

        /// <summary>
        /// The game object on which the behavior tree component is.
        /// </summary>
        protected GameObject Owner { get; private set; }
        /// <summary>
        /// Composites and decorators should ovveride this method to set owner of children
        /// </summary>
        public virtual void SetOwner(GameObject owner)
        {
            Owner = owner;
        }
        #region Name and BehaviourTree Viewer Parameters
        /// <summary>
        /// Can be overloaded to display custom text in the behavior tree viewer.
        /// </summary>
        public virtual string Name { get; set; } = "";

        public string FullName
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

        internal bool ViewerShowFoldout = true;

        #endregion

        #region Static Task Manipulation Methods

        public static void Awaken(Task task)
        {
            if (task == null)
            {
                Debug.LogError("Task is null. Cannot awaken a null task.");
                return;
            }
            if (task.hasAwaken)
            {
                Debug.LogError($"Trying to awaken alredy awake task '{task.FullName}'.");
            }
            task.OnAwake();
            task.hasAwaken = true;
        }
        public static void Start(Task task)
        {
            if (task == null)
            {
                Debug.LogError("Task is null. Cannot start a null task.");
                return;
            }
            if (task.hasAwaken == false)
            {
                Debug.LogError($"Cannot start an UnAwake task '{task.FullName}'.");
            }

            task.Status = TaskStatus.Running;
            task.OnEntry();
        }
        public static void Stop(Task task)
        {
            if (task == null)
            {
                Debug.LogError("Task is null. Cannot stop a null task.");
                return;
            }
            if (task.hasAwaken == false)
            {
                Debug.LogError($"Cannot stop an UnAwake task '{task.FullName}'.");
            }
            if (task.CompareStatus(TaskStatus.Inactive))
            {
                Debug.LogError($"Cannot stop an Inactive task '{task.FullName}'.");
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
            if(task == null)
            {
                Debug.LogError("Task is null. Cannot update a null task.");
                return TaskStatus.Failure;
            }

            // we do nothing if task is finished
            // the parent should take care of stopping the task at this point.
            if (task.Status == TaskStatus.Success || task.Status == TaskStatus.Failure)
            {
                return task.Status;
            }
            if (task.Status == TaskStatus.Inactive)
            {
                Debug.LogError($"Cannot update an Inactive task '{task.FullName}'.");
                return TaskStatus.Inactive;
            }
            TaskStatus status = task.OnUpdate();
            task.Status = status;
            return status;
        }
        #endregion

        /// <summary>
        /// You can set the default utility of any task without having to override it by setting this value.
        /// </summary>
        /// Each class that overrides GetUtility has the freedom to chooe what to do with this value.
        /// They can add it to another value, return their own, or do anything they want with it.
        public float DefaultUtility = 0f;

        #region Status

        public TaskStatus Status { get; protected set; } = TaskStatus.Inactive;

        public bool Active => Status != TaskStatus.Inactive;

        public bool CompareStatus(TaskStatus other)
        {
            return Status == other;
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
        /// Called when the behavior tree is initialized. think of it as a constructor
        /// </summary>
        protected virtual void OnAwake()
        {
              
        }
        /// <summary>
        /// Called before the task begins running
        /// </summary>
        /// If you have to start this task manually, use Task.Start.
        protected virtual void OnEntry()
        {

        }

        /// <summary>
        /// Called after the task ends on success or failure
        /// </summary>
        /// IF you have to stop this task manually, use Task.Stop.
        protected virtual void OnExit()
        {

        }
        protected virtual TaskStatus OnUpdate()
        {
            return TaskStatus.Success;
        }

        public virtual float GetUtility()
        {
            return DefaultUtility;
        }
        #endregion
    }

}
