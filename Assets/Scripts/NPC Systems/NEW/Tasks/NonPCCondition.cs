using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public abstract class NonPCCondition : Condition
    {
        protected NonPC npc;
        protected NonPCSensor sensor;

        protected override void OnAwake()
        {
            npc = Owner.GetComponentInParent<NonPC>();
            sensor = npc != null ? npc.Sensor : null;

            if (sensor == null)
            {
                sensor = Owner.GetComponentInParent<NonPCSensor>();
            }
        }
    }
}
