using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace NPC_Systems.TaskSystem
{
    /// <summary>
    /// Composites are fully responsible for starting and stopping their child classes.
    /// Any class derived from this should abide by the above rule.
    /// </summary>
    public abstract class Composite : Task
    {
        protected List<Task> tasks = new List<Task>();

        public IReadOnlyCollection<Task> Tasks => tasks.AsReadOnly();

        public bool InterruptLowerPriority = false;
        public bool InterruptSelf = false;

        /// <summary>
        /// These conditions are reevaluated as long as this task is running,
        /// if at least one condition returns a failure, the composite fails.
        /// 
        /// These conditions exist within the composite task and don't have to be present in the behavior tree.
        /// 
        /// </summary>
        protected CompositeCondition condition = new CompositeCondition();

        protected CompositeCondition interruptCondition = new CompositeCondition();


        public Composite()
        {

        }


        public Composite(params Task[] tasks)
        {
            this.tasks = new List<Task>(tasks);
        }


        #region Conditions Methods

        public void SetConditionsEvaluationMode(ConditionEvaluationMode evaluationMode)
        {
            condition.EvaluationMode = evaluationMode;
        }

        public void SetInterruptConditionsEvaluationMode(ConditionEvaluationMode evaluationMode)
        {
            interruptCondition.EvaluationMode = evaluationMode;
        }


        public void SetConditions(params Condition[] conditions)
        {
            condition.SetConditions(conditions);
        }

        public void AddCondition(Condition condition)
        {
            this.condition.AddCondition(condition);
        }


        public bool EvaluateConditions()
        {
            if (condition.Empty)
            {
                return true;
            }

            return condition.Evaluate();
        }


        public void SetInterruptConditions(params Condition[] conditions)
        {
            this.interruptCondition.SetConditions(conditions);
        }

        public void AddInterruptCondition(Condition condition)
        {
            interruptCondition.AddCondition(condition);
        }


        public bool EvaluateInterruptConditions()
        {
            if (interruptCondition.Empty)
            {
                return false;
            }

            return interruptCondition.Evaluate();
        }


        #endregion


        public void ClearTasks()
        {
            this.tasks.Clear();
        }

        public void AddTask(Task task)
        {
            tasks.Add(task);
        }

        public void CreateTasks(params Task[] tasks)
        {
            ClearTasks();

            foreach (Task task in tasks)
            {
                AddTask(task);
            }
        }

        public override void SetOwner(GameObject owner)
        {
            base.SetOwner(owner);

            foreach (Task task in tasks)
            {
                task.SetOwner(owner);
            }

            condition.SetOwner(owner);
            interruptCondition.SetOwner(owner);
        }

        public override void SetBehaviorTree(BehaviorTree behaviorTree)
        {
            base.SetBehaviorTree(behaviorTree);

            foreach (Task task in tasks)
            {
                task.SetBehaviorTree(behaviorTree);
            }

            condition.SetBehaviorTree(behaviorTree);
            interruptCondition.SetBehaviorTree(behaviorTree);
        }

        protected override void OnAwake()
        {
            foreach (Task task in tasks)
            {
                Task.Awaken(task);
            }

            Task.Awaken(condition);
            Task.Awaken(interruptCondition);
        }

        protected override void OnExit()
        {
            // Stop any child task that's running
            foreach (Task task in tasks)
            {
                if (task.Active)
                {
                    Task.Stop(task);
                }
            }
        }

        public override float GetUtility()
        {
            if (UtilityOverride != null)
            {
                return UtilityOverride(this);
            }

            float maxUtility = 0f;

            foreach (Task task in tasks)
            {
                float utility = task.GetUtility();

                if (utility > maxUtility)
                {
                    maxUtility = utility;
                }
            }

            return maxUtility + DefaultUtility;
        }
    }
}
