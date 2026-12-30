using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    /// <summary>
    /// Marks a world object as something NPCs can notice (e.g. a stall, a
    /// notice board, a crowd gathering). Curious (high-Kaypoh) NPCs are drawn
    /// to nearby points of interest by <see cref="SimpleNPCBrain"/>.
    /// </summary>
    public class NPCPointOfInterest : MonoBehaviour
    {
        static readonly List<NPCPointOfInterest> all = new List<NPCPointOfInterest>();

        /// <summary>All active points of interest in the scene.</summary>
        public static IReadOnlyList<NPCPointOfInterest> All => all;

        [Tooltip("How far away an NPC can notice this object.")]
        public float Radius = 4f;

        [Tooltip("Optional description shown in logs/debug.")]
        public string Label = "Point of Interest";

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        /// <summary>Distance from a world position to this POI.</summary>
        public float DistanceTo(Vector3 position) => Vector3.Distance(position, transform.position);

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, Radius);
        }
    }
}
