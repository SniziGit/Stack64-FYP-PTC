using UnityEngine;
using UnityEngine.Events;

namespace NPC_Systems.TaskSystem
{
    public sealed class NonPCCustomAction : Action
    {
        public NonPC NonPC;
        public NonPCSensor Sensor;


        public UnityAction<NonPCCustomAction> Awake;
        public UnityAction<NonPCCustomAction> Entry;
        public UnityAction<NonPCCustomAction> Exit;
        public new System.Func<NonPCCustomAction, TaskStatus> Update;


        protected override void OnAwake()
        {
            NonPC = Owner.GetComponentInParent<NonPC>();
            Sensor = NonPC != null ? NonPC.Sensor : null;

            if (Sensor == null)
            {
                Sensor = Owner.GetComponentInParent<NonPCSensor>();
            }

            Awake?.Invoke(this);
        }

        protected override void OnEntry()
        {
            Entry?.Invoke(this);
        }

        protected override void OnExit()
        {
            Exit?.Invoke(this);
        }

        protected override TaskStatus OnUpdate()
        {
            if (Update != null)
            {
                return Update.Invoke(this);
            }

            return TaskStatus.Success;
        }

    }
}
