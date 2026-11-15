using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

namespace NPC_Systems
{
    public class Group : MonoBehaviour
    {
        public bool DrawGizmos = false;

        [SerializeField] private List<NonPC> members = new List<NonPC>();


        public List<NonPC> Members => members;
        [SerializeField] public Formation Formation;

        public int MemberCount
        {
            get { return members.Count; }
        }

        public int FollowerCount
        {
            get { return Mathf.Max(0, MemberCount - 1); }
        }

        public int GetFollowerIndex(NonPC npc)
        {
            return members.IndexOf(npc) - 1; // Subtract 1 to account for the leader
        }

        public bool IsLeader(NonPC npc)
        {
            int index = members.IndexOf(npc);

            return index == 0; // The leader is always at index 0
        }

        public NonPC GetLeader()
        {
            if (members.Count > 0)
            {
                return members[0]; // The leader is always at index 0
            }
            return null; // No leader if the list is empty
        }

        public Vector3 GetPositionInGroup(NonPC npc)
        {
            return Formation.GetPosition(npc, this);
        }

        #region Unity Method

        private void OnDrawGizmos()
        {
            if (Formation == null || MemberCount <= 0 || DrawGizmos == false)
            {
                return;
            }
            
            foreach (NonPC member in members)
            {
                Vector3 position = GetPositionInGroup(member);
                Gizmos.color = Color.green;
                
                if (IsLeader(member))
                {
                    Gizmos.color = Color.red; // Leader is red
                }

                Gizmos.DrawSphere(position, 0.5f);
            }
        }

        private void Start()
        {
            foreach (NonPC member in members)
            {
                member.Group = this;
            }
        }

        private void Update()
        {
            for (int i = members.Count - 1; i >= 0; i--)
            {
                if (members[i].InScene == false)
                {
                    members[i].Group = null;

                    members.RemoveAt(i);
                }
            }
        }

        #endregion

        #region Members Management Methods

        public void AddMember(NonPC member)
        {
            members.Add(member);
            member.Group = this;
        }

        public void RemoveMember(NonPC member)
        {
            members.Remove(member);
            member.Group = null;
        }

        #endregion
    }

}