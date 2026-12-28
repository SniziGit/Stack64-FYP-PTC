using System;
using UnityEngine;

namespace NPC_Systems
{
    /// <summary>
    /// Individual NPC personality traits (0 = low, 1 = high).
    /// These influence decisions made by <see cref="SimpleNPCBrain"/>:
    ///  - Irritation: how easily the NPC gets annoyed by crowds, noise and
    ///    blocked paths. High irritation → more likely to leave, complain, avoid.
    ///  - Kaypoh: curiosity. High kaypoh → more likely to investigate noises,
    ///    points of interest, queues and other NPCs.
    ///  - Vocal: how often and how readily the NPC speaks via speech bubbles.
    /// </summary>
    [Serializable]
    public class NPCPersonality
    {
        [Range(0f, 1f)]
        [Tooltip("How easily this NPC becomes frustrated.")]
        public float Irritation = 0.5f;

        [Range(0f, 1f)]
        [Tooltip("How curious this NPC is about nearby activities.")]
        public float Kaypoh = 0.5f;

        [Range(0f, 1f)]
        [Tooltip("How frequently/loudly this NPC speaks and reacts.")]
        public float Vocal = 0.5f;
    }
}
