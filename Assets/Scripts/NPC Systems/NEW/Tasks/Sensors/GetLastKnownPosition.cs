using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class GetLastKnownPosition : NonPCAction
    {
        public SharedNonPC Target = new SharedNonPC();
        public SharedVector3 LastKnownPosition = new SharedVector3();

        public GetLastKnownPosition() { }

        public GetLastKnownPosition(SharedNonPC target, SharedVector3 lastKnownPosition)
        {
            this.Target = target;
            this.LastKnownPosition = lastKnownPosition;
        }

        protected override TaskStatus OnUpdate()
        {
            var entry = sensor.DetectionList.GetEntry(Target.Value);

            if (entry == null)
            {
                return TaskStatus.Failure;
            }

            LastKnownPosition.Value = entry.LastKnownPosition;

            return TaskStatus.Success;
        }
    }
}
