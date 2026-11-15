using UnityEngine;
using UnityEngine.UIElements;

namespace NPC_Systems
{

    [CreateAssetMenu(menuName = "Game/Formations/Convoy Formation")]
    public class ConvoyFormation : Formation
    {
        [SerializeField] float Spacing = 3f;

        public override Vector3 GetPosition(NonPC npc, Group group)
        {
            if (group.IsLeader(npc))
            {
                return npc.Position;
            }

            int memberIndex = group.Members.IndexOf(npc);

            //the leader in this case is the grp member infront of this npc
            NonPC leader = group.Members[memberIndex - 1];

            float distanceToLeader = Vector3.Distance(npc.Position, leader.Position);

            if (distanceToLeader < Spacing)
            {
                return npc.Position;
            }
            else
            {
                Vector3 direction = (npc.Position - leader.Position).normalized;

                Vector3 targetPosition = npc.Position + direction * Spacing;

                return AdjustPosition(targetPosition, leader.Position);
            }
        }
    }
}
