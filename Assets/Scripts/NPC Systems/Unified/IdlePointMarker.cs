using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    /// <summary>
    /// A simple idle point NPCs walk to and stay at. Place these, assign NPCs,
    /// and they walk to the point then stand still until reassigned.
    /// </summary>
    public class IdlePointMarker : MonoBehaviour
    {
        [Header("Assignment")]
        [Tooltip("NPCs assigned to this point. They walk here and stay.")]
        public List<NonPC> AssignedNPCs = new List<NonPC>();

        public Vector3 Position => transform.position;

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.6f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, 0.4f);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 1.2f);

#if UNITY_EDITOR
            string label = AssignedNPCs.Count > 0 ? $"{gameObject.name} ({AssignedNPCs.Count})" : gameObject.name;
            UnityEditor.Handles.Label(transform.position + Vector3.up * 1.4f, label);
#endif
        }
    }
}
