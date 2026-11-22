using UnityEngine;
using UnityEngine.Rendering;

namespace NPC_Systems
{

    [CreateAssetMenu(menuName = "Game/Formations/Circle Formation")]
    public class CircleFormation : Formation
    {
        [SerializeField] float Radius = 3f;
        [SerializeField] bool FollowDirection = false;

        public override Vector3 GetPosition(NonPC npc, Group group)
        {
            if (group.IsLeader(npc))
            {
                return npc.Position;
            }

            NonPC leader = group.GetLeader();

            float angle = group.GetFollowerIndex(npc) * 360f / group.FollowerCount;

            Vector3 forward = FollowDirection ? -leader.Direction : Vector3.forward;

            Vector3 position = leader.Position + Quaternion.Euler(0, angle, 0) * leader.Direction * Radius;

            return AdjustPosition(position, leader.Position);
        }
    }

}
