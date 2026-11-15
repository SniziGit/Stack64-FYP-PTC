using UnityEngine;

namespace NPC_Systems
{
    public class NonPCGroupMember : NonPCComponent
    {
        [Header("Optional")]
        [SerializeField] NonPCWander wander;

        private void Update()
        {
            if (npc.Group == null)
            {
                SetWanderEnabled(true);
                return;
            }
            if (npc.Group.IsLeader(npc))
            {
                UpdateLeader();
            }
            else
            {
                UpdateFollower();
            }
        }

        void SetWanderEnabled(bool enabled)
        {
            if (wander != null)
            {
                wander.enabled = enabled;
            }
        }

        private void UpdateLeader()
        {
            SetWanderEnabled(true);
            npc.CanMove = true;

            // Wait for stragglers
            if (npc.Group.HasStragglers())
            {
                SetWanderEnabled(false);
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

            SetWanderEnabled(false);
        }

        //private void Update()
        //{
        //    if (npc.Group == null)
        //    {
        //        npc.Wander = true;
        //        return;
        //    }
        //    if (npc.Group.IsLeader(npc))
        //    {
        //        npc.Wander = true;
        //    }
        //    else
        //    {
        //        Vector3 position = npc.Group.GetPositionInGroup(npc);

        //        npc.Agent.SetDestination(position);
        //        npc.Agent.isStopped = false;

        //        npc.Wander = false;
        //    }
        //}

    }

}
