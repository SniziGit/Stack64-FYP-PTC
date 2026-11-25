using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public abstract class ExternalBehaviorTree : ScriptableObject
    {
        public abstract Task CreateBehaviorTree(); //override this method to create a behavior tree and return the root

        public virtual void CreateData(BehaviorTreeData data) //shared varialbles here
        {

        }
    }
}
