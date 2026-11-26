using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    /// <summary>
    /// Rotates the NPC to face a random angle offset from its current facing.
    /// </summary>
    public class LookAtRandomAngle : NonPCAction
    {
        Vector3 targetDirection;

        float minAngle = 45f;
        float maxAngle = 180f;

        float turnSpeed = 360f;


        public override void OnDrawGizmos()
        {
            if (npc == null)
            {
                return;
            }

            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(npc.Position, npc.Position + targetDirection * 5f);
        }


        void ChooseRandomTarget()
        {
            float angle = npc.transform.rotation.eulerAngles.y;
            float sign = Random.Range(0f, 100f) > 50f ? 1f : -1f;
            float deltaAngle = sign * Random.Range(minAngle, maxAngle);

            targetDirection = Quaternion.Euler(0f, angle + deltaAngle, 0f) * Vector3.forward;
        }


        protected override void OnEntry()
        {
            ChooseRandomTarget();
        }


        protected override TaskStatus OnUpdate()
        {
            // The character always faces the camera, so it cannot rotate.
            return TaskStatus.Success;
        }
    }
}
