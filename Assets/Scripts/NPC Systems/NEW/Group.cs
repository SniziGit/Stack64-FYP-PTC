using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using Unity.VisualScripting;


#if UNITY_EDITOR
using UnityEditor;
#endif

namespace NPC_Systems
{
    public class Group : MonoBehaviour
    {
        public bool DrawGizmos = false;

        [SerializeField] private List<NonPC> members = new List<NonPC>();

        public List<NonPC> Members => members;
        [SerializeField] public Formation Formation;

        [Tooltip("Leader will wait if any member has a dist to formation superior to this val")]
        [SerializeField] public float StragglerDistance = 12f;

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

        public float GetDistanceToFormation(NonPC npc)
        {
            Vector3 formationPostion = GetPositionInGroup(npc);

            return Vector3.Distance(formationPostion, npc.Position);
        }

        public bool IsStraggler(NonPC npc)
        {
            return GetDistanceToFormation(npc) >= StragglerDistance;
        }

        public bool HasStragglers()
        {
            foreach (NonPC npc in members)
            {
                if (IsStraggler(npc))
                {
                    return true;
                }
            }

            return false;
        }

        #region Unity Method

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, StragglerDistance);
        }

        private void OnDrawGizmos()
        {
            if (Formation == null || MemberCount <= 0 || DrawGizmos == false)
            {
                return;
            }


            Color followerColor = new Color(0.4f, 1f, 0.357f);
            Color stragglerColor = new Color(1f, 0.5f, 0.2f);
            Color leaderColor = new Color(0.118f, 0.529f, 1f);

#if UNITY_EDITOR

            GUIStyle followerStyle = new GUIStyle();
            followerStyle.normal.textColor = followerColor;
            followerStyle.fontSize = 14;

            GUIStyle stragglerStyle = new GUIStyle();
            stragglerStyle.normal.textColor = stragglerColor;
            stragglerStyle.fontSize = 14;

            GUIStyle leaderStyle = new GUIStyle();
            leaderStyle.normal.textColor = leaderColor;
            leaderStyle.fontSize = 14;

            foreach (NonPC member in members)
            {
                Vector3 LabelPosition = member.Position + Vector3.up * 2f;

                if (IsLeader(member))
                {
                    Handles.Label(LabelPosition, "Leader", leaderStyle);
                }
                else
                {
                    float dist = Mathf.Round(GetDistanceToFormation(member) * 100f) / 100f;

                    Handles.Label(LabelPosition, $"FDist: {dist}", IsStraggler(member) ? stragglerStyle : followerStyle);
                }
            }
#endif

            foreach (NonPC member in members)
            {
                Vector3 positionInGroup = GetPositionInGroup(member);

                Gizmos.color = followerColor;

                if (IsLeader(member))
                {
                    Gizmos.color = leaderColor;
                }

                Gizmos.DrawSphere(positionInGroup, 0.15f);

                // drawing dir vector
                Gizmos.color = Color.cyan;
                Vector3 directionEnd = member.Position + Vector3.up * 0.2f + member.Direction;

                Gizmos.DrawLine(member.Position + Vector3.up * 0.2f, directionEnd);
                Gizmos.DrawSphere(directionEnd, 0.05f);

                // draw line to pos in grp
                Gizmos.color = IsStraggler(member) ? stragglerColor : followerColor;
                Gizmos.DrawLine(member.Position, positionInGroup);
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

        public void IncreaseRank(NonPC npc)
        {
            int index = members.IndexOf(npc);

            if (index > 0)
            {
                //Swap the npc with the one before it
                var temp = members[index - 1];
                members[index - 1] = npc;
                members[index] = temp;
            }
        }

        public void DecreaseRank(NonPC npc)
        {
            int index = members.IndexOf(npc);

            if (index >= 0 && index < members.Count - 1)
            {
                //Swap the npc with the one before it
                var temp = members[index + 1];
                members[index + 1] = npc;
                members[index] = temp;
            }
        }

        #endregion
    }

}