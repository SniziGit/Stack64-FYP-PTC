using System.Threading.Tasks;
using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class FollowGroup : NonPCTask
    {

        public FollowGroup(NonPC npc) : base(npc)
        {

        }

        public override float GetUtility()
        {
            if (npc.HasGroup() == false)
            {
                return 0f;
            }
            if (npc.IsGroupLeader() && npc.GroupHasStragglers() == false)
            {
                return 0f;
            }

            return 2f;
        }

        protected override TaskStatus OnUpdate()
        {
            UpdateSpeed();

            if (npc.Group.IsLeader(npc))
            {
                UpdateLeader();
            }
            else
            {
                UpdateFollower();
            }

            return TaskStatus.Running;
        }



        private void UpdateLeader()
        {
            npc.CanMove = true;

            // Wait for stragglers
            if (npc.Group.HasStragglers())
            {
                npc.CanMove = false;
            }
        }

        private void UpdateFollower()
        {
            // Using CanMove instead of setting the destination allows NavMeshAgents to slow down when arriving
            if (npc.Group.GetDistanceToFormation(npc) <= 0.5f)
            {
                npc.CanMove = false;
            }
            else
            {
                npc.CanMove = true;
                npc.SetDestination?.Invoke(npc.Group.GetPositionInGroup(npc));
            }
        }

        void UpdateSpeed()
        {

            //SPEEDBOST, REMOVE IF DW
            if (npc.Group != null && npc.Group.IsLeader(npc) == false)
            {
                if (npc.Group == null || npc.Group.IsLeader(npc) == false)
                {
                    return;
                }

                if (npc.Group.IsLeader(npc))
                {
                    npc.SetMaxSpeed?.Invoke(npc.WalkSpeed);
                    return;
                }

                // run to keep up w leader
                float CatchUpDistance = npc.Group.StragglerDistance * 0.5f;

                float distToFormation = npc.Group.GetDistanceToFormation(npc);
                float speedBoost = Mathf.InverseLerp(0.5f, CatchUpDistance, distToFormation);

                // if leader is running, everyone runs
                NonPC leader = npc.Group.GetLeader();

                if (Mathf.Abs(leader.Velocity.magnitude - leader.RunSpeed) <= 0.5f)
                {
                    speedBoost = 1f;
                }

                float speed = Mathf.Lerp(npc.WalkSpeed, npc.RunSpeed, speedBoost);

                npc.SetMaxSpeed?.Invoke(speed);
            }
        }
    }

}
