using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class ForgetDetectionEntry : NonPCAction
    {
        public SharedDetectionEntry Entry = new();

        protected override TaskStatus OnUpdate()
        {
            if (Entry.Value == null)
            {
                Debug.LogError($"{GetType().Name} action: entry is null");

                return TaskStatus.Failure;
            }
            else if (Entry.Value.NPC == null)
            {
                Debug.LogError($"{GetType().Name} action: entry.NPC is null");
            }

            // we make sure to remove the entry by the NPC reference
            // because our own entry may be a clone, thus different from the entry in the NPC's detection list.
            sensor.DetectionList.Remove(Entry.Value.NPC);

            Entry.Value = null;

            return TaskStatus.Success;
        }
    }
}
