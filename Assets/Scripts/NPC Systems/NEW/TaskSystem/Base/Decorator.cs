using UnityEngine;
namespace NPC_Systems.TaskSystem
{
    /// <summary>
    /// Decorators are fully responsible for starting and stopping their child class.
    /// Any class derived from this should abide by the above rule.
    /// </summary>
    public class Decorator : Task
    {
        protected Task child;

        public Task Child { get { return child; } set { child = value; } }

        public Decorator()
        {
        }

        public Decorator(Task childTask)
        {
            child = childTask;
        }

        public override void SetOwner(GameObject owner)
        {
            base.SetOwner(owner);
            Child.SetOwner(owner);
        }

        public override void SetBehaviorTree(BehaviorTree behaviorTree)
        {
            base.SetBehaviorTree(behaviorTree);
            Child.SetBehaviorTree(behaviorTree);
        }

        protected override void OnAwake()
        {
            Task.Awaken(child);
        }
        protected override void OnEntry()
        {
            Task.Start(child);
        }
        protected override void OnExit()
        {
            if (child.Active)
            {
                Task.Stop(child);
            }
        }
    }
}
