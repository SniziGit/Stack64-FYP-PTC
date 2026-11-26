using UnityEngine;
using UnityEngine.Events;

namespace NPC_Systems.TaskSystem
{
    public sealed class CustomAction : Action
    {
        public UnityAction Awake;
        public UnityAction Entry;
        public UnityAction Exit;
        public new System.Func<TaskStatus> Update;


        protected override void OnAwake()
        {
            Awake?.Invoke();
        }

        protected override void OnEntry()
        {
            Entry?.Invoke();
        }

        protected override void OnExit()
        {
            Exit?.Invoke();
        }

        protected override TaskStatus OnUpdate()
        {
            if (Update != null)
            {
                return Update.Invoke();
            }

            return TaskStatus.Success;
        }

    }
}
