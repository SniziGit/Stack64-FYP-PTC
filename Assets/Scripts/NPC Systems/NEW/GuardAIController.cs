using UnityEngine;

namespace NPC_Systems
{
    public class GuardAIController : AIController
    {
        [SerializeField] NonPCWander Wander;

        FollowGroup followGroup;

        public override void SetNonPC(NonPC npc)
        {
            base.SetNonPC(npc);

            if (npc != null)
            {
                followGroup = new FollowGroup(npc);
            }
        }

        protected override void Update()
        {
            base.Update();

            if (npc.Group != null)
            {
                Wander.enabled = npc.Group.IsLeader(npc) && npc.Group.HasStragglers() == false;

                followGroup.Update();
            }
            else
            {
                Wander.enabled = true;
            }
        }
    }
}
