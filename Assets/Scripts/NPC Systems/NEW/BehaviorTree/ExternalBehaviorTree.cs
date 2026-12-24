using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public abstract class ExternalBehaviorTree : ScriptableObject
    {
        /// <summary>
        /// Override this method to create a behavior tree and return the root.
        /// Shared variables should be instantiated and registered on behaviorTree.Data here.
        /// </summary>
        public abstract Task CreateBehaviorTree(BehaviorTree behaviorTree);

        ///// <summary>
        ///// Add shared variables here.
        ///// </summary>
        //public virtual void CreateData(BehaviorTreeData data)
        //{
        //}
    }
}
