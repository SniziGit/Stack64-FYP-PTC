using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class FollowGroup : NonPCTask
    {
        protected override TaskStatus OnUpdate()
        {
            if (npc.HasGroup() == false)
            {
                return TaskStatus.Failure;
            }

            // leaders don't follow the group, they wait for stragglers instead
            if (npc.IsGroupLeader())
            {
                return TaskStatus.Failure;
            }

            UpdateSpeed();
            UpdateFollower();

            return TaskStatus.Running;
        }


        //private void UpdateLeader()
        //{
        //	npc.CanMove = true;

        //	// Wait for stragglers
        //	if (npc.Group.HasStragglers())
        //	{
        //		npc.CanMove = false;
        //	}
        //}


        private void UpdateFollower()
        {
            // Using CanMove instead of setting the destination allows NavMeshAgents to slow down when arriving.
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
            // run to keep up with leader
            float CatchUpDistance = npc.Group.StragglerDistance * 0.5f;

            float distToFormation = npc.Group.GetDistanceToFormation(npc);
            float speedBoost = Mathf.InverseLerp(0.5f, CatchUpDistance, distToFormation);

            // if leader is running, we set the speed to run speed immediately
            NonPC leader = npc.Group.GetLeader();

            if (leader != null && Mathf.Abs(leader.Velocity.magnitude - leader.RunSpeed) <= 0.5f)
            {
                speedBoost = 1f;
            }

            float speed = Mathf.Lerp(npc.WalkSpeed, npc.RunSpeed, speedBoost);

            npc.SetMaxSpeed?.Invoke(speed);
        }
    }
}
