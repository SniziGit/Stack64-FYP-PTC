using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class ForgetDetectedNPC : NonPCAction
    {
        public SharedNonPC Target = new SharedNonPC();

        protected override TaskStatus OnUpdate()
        {
            if (Target.Value == null)
            {
                Debug.LogError($"{GetType().Name} action: target is null");

                return TaskStatus.Failure;
            }
            
            // we make sure to remove the entry by the NPC reference
            // because our own entry may be a clone, thus different from the entry in the NPC's detection list.
            sensor.DetectionList.Remove(Target.Value);

            Target.Value = null;

            return TaskStatus.Success;
        }
    }
}
