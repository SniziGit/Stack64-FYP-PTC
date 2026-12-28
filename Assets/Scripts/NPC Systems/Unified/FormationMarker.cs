using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    /// <summary>
    /// A formation marker (line or circle) NPCs arrange into. Place this, assign
    /// NPCs, and they walk to their assigned slots.
    /// </summary>
    public class FormationMarker : MonoBehaviour
    {
        public enum FormationType { Line, Circle }

        [Header("Formation")]
        public FormationType Type = FormationType.Line;

        [Tooltip("Distance between NPCs in the formation.")]
        public float Spacing = 1.5f;

        [Tooltip("Radius for circle formations.")]
        public float Radius = 3f;

        [Header("Assignment")]
        [Tooltip("NPCs in this formation. Order determines slot assignment.")]
        public List<NonPC> Members = new List<NonPC>();

        /// <summary>World position for slot <paramref name="index"/>.</summary>
        public Vector3 GetSlotPosition(int index)
        {
            int count = Mathf.Max(1, Members.Count);

            if (Type == FormationType.Circle)
            {
                float angle = (360f / count) * index * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Radius;
                return transform.position + offset;
            }
            else
            {
                // line formation, centered on this transform
                float offsetX = (index - (count - 1) * 0.5f) * Spacing;
                return transform.position + transform.right * offsetX;
            }
        }

        public void RefreshPositions()
        {
            for (int i = 0; i < Members.Count; i++)
            {
                NonPC npc = Members[i];
                if (npc == null) continue;

                NPCPathFollower follower = npc.GetComponent<NPCPathFollower>();
                if (follower == null)
                    follower = npc.gameObject.AddComponent<NPCPathFollower>();

                follower.SetFormationSlot(this, i);
            }
        }

        private void OnDrawGizmos()
        {
            if (Type == FormationType.Circle)
            {
                Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.9f);
                for (int i = 0; i < Members.Count; i++)
                {
                    Gizmos.DrawWireSphere(GetSlotPosition(i), 0.3f);
                }
                Gizmos.DrawWireSphere(transform.position, Radius);
            }
            else
            {
                Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.9f);
                for (int i = 0; i < Members.Count; i++)
                {
                    Gizmos.DrawWireSphere(GetSlotPosition(i), 0.3f);
                }
                Gizmos.DrawLine(transform.position - transform.right * Spacing * (Members.Count - 1) * 0.5f,
                                transform.position + transform.right * Spacing * (Members.Count - 1) * 0.5f);
            }

#if UNITY_EDITOR
            string label = $"{gameObject.name} ({Members.Count})";
            UnityEditor.Handles.Label(transform.position + Vector3.up * 1.5f, label);
#endif
        }
    }
}
