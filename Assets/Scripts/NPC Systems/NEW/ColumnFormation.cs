using UnityEngine;
using UnityEngine.Rendering;

namespace NPC_Systems
{

    [CreateAssetMenu(menuName = "Game/Formations/Column Formation")]
    public class ColumnFormation : Formation
    {
        [SerializeField] float Spacing = 3f;

        public override Vector3 GetPosition(NonPC npc, Group group)
        {
            if (group.IsLeader(npc))
            {
                return npc.Position;
            }

            NonPC leader = group.GetLeader();

            Vector3 position = leader.Position - leader.Direction * Spacing * group.GetFollowerIndex(npc);

            return AdjustPosition(position, leader.Position);
        }
    }

}
