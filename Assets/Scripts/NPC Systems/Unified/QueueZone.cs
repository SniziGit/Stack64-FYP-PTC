using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace NPC_Systems
{
    /// <summary>
    /// A queue / line that NPCs can join. Attach to an empty GameObject placed
    /// at the FRONT of the queue (the service point).
    ///
    /// <see cref="Direction"/> points from the front toward the back of the
    /// line; members are spaced <see cref="Spacing"/> apart along it.
    ///
    /// The front member waits <see cref="FrontWaitTime"/> seconds once they
    /// reach the front, then is "served" (removed) and <see cref="OnMemberServed"/>
    /// fires. Remaining members shuffle forward automatically.
    ///
    /// Imperfect behavior is built in: each member gets a small random slot
    /// offset, and some members take a badly-placed slot (off to the side,
    /// blocking the walkway) based on <see cref="MisbehaviorChance"/>.
    /// </summary>
    public class QueueZone : MonoBehaviour
    {
        static readonly List<QueueZone> all = new List<QueueZone>();

        /// <summary>All active queues in the scene.</summary>
        public static IReadOnlyList<QueueZone> All => all;

        [Header("Layout")]
        [Tooltip("Direction the queue extends, from front (this object) to back.")]
        public Vector3 Direction = Vector3.forward;

        [Tooltip("Distance between queue slots.")]
        public float Spacing = 1.5f;

        [Tooltip("Maximum members allowed in the queue.")]
        public int MaxMembers = 8;

        [Header("Service")]
        [Tooltip("Seconds the front member waits before being served and leaving.")]
        public float FrontWaitTime = 5f;

        [Tooltip("How attractive this queue is to NPCs (0-1). Multiplies join desire.")]
        [Range(0f, 1f)]
        public float Attractiveness = 0.7f;

        [Header("Imperfect Behavior")]
        [Tooltip("Chance each member takes a badly-placed slot instead of their proper one.")]
        [Range(0f, 1f)]
        public float MisbehaviorChance = 0.15f;

        [Tooltip("Maximum sideways/backwards offset for a bad slot.")]
        public float MisbehaviorOffset = 2.5f;

        [Header("Events")]
        public UnityEvent<NonPC> OnMemberServed;

        class Entry
        {
            public NonPC NPC;
            public Vector3 SlotOffset; // baked jitter / misbehavior offset
            public float WaitTimer;
        }

        readonly List<Entry> entries = new List<Entry>();

        private void OnEnable() => all.Add(this);

        private void OnDisable()
        {
            all.Remove(this);
            foreach (Entry e in entries)
                e.NPC.SetMaxSpeed?.Invoke(0f);
            entries.Clear();
        }

        #region Queries

        public int Count => entries.Count;
        public bool IsFull => entries.Count >= MaxMembers;
        public bool IsMember(NonPC npc) => entries.Exists(e => e.NPC == npc);

        /// <summary>World position of queue slot <paramref name="index"/> (0 = front).</summary>
        public Vector3 SlotPosition(int index)
        {
            Vector3 dir = Direction.sqrMagnitude > 0.001f ? Direction.normalized : Vector3.forward;
            Vector3 pos = transform.position + dir * (Spacing * index);

            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                pos = hit.position;

            return pos;
        }

        /// <summary>Distance from a position to the front of the queue.</summary>
        public float DistanceToFront(Vector3 position) => Vector3.Distance(position, transform.position);

        #endregion

        #region Membership

        /// <summary>Adds an NPC to the back of the queue and sends them to their slot.</summary>
        public bool Join(NonPC npc)
        {
            if (npc == null || IsFull || IsMember(npc))
                return false;

            Entry entry = new Entry { NPC = npc };

            // small personal-space jitter for everyone
            entry.SlotOffset = Random.insideUnitSphere * (Spacing * 0.2f);
            entry.SlotOffset.y = 0f;

            // occasional bad behavior: stand off to the side / in the walkway
            if (Random.value < MisbehaviorChance)
            {
                Vector3 bad = Random.insideUnitSphere * MisbehaviorOffset;
                bad.y = 0f;
                entry.SlotOffset += bad;
            }

            // irritated NPCs are more likely to misplace themselves
            if (npc.Personality != null && Random.value < npc.Personality.Irritation * MisbehaviorChance)
            {
                entry.SlotOffset += Random.insideUnitSphere * MisbehaviorOffset * 0.5f;
            }

            entries.Add(entry);
            RefreshPositions();
            return true;
        }

        /// <summary>Removes an NPC from the queue (e.g. brain gave up).</summary>
        public void Leave(NonPC npc)
        {
            int index = entries.FindIndex(e => e.NPC == npc);
            if (index >= 0)
            {
                entries.RemoveAt(index);
                RefreshPositions();
            }
        }

        #endregion

        #region Service

        void Update()
        {
            if (entries.Count == 0)
                return;

            Entry front = entries[0];
            if (front.NPC == null)
            {
                entries.RemoveAt(0);
                RefreshPositions();
                return;
            }

            Vector3 slot = SlotPosition(0) + front.SlotOffset;
            bool atFront = Vector3.Distance(front.NPC.Position, slot) < 0.8f;

            if (atFront)
            {
                front.WaitTimer += Time.deltaTime;

                if (front.WaitTimer >= FrontWaitTime)
                {
                    Serve(front);
                }
            }
            else
            {
                front.WaitTimer = 0f;
            }
        }

        void Serve(Entry front)
        {
            entries.Remove(front);
            NonPC npc = front.NPC;
            npc.SetMaxSpeed?.Invoke(0f); // stop queue-driven movement
            OnMemberServed?.Invoke(npc);
            RefreshPositions();
        }

        /// <summary>Recomputes every member's destination after the line shifts.</summary>
        public void RefreshPositions()
        {
            for (int i = 0; i < entries.Count; i++)
            {
                NonPC npc = entries[i].NPC;
                if (npc == null) continue;

                npc.CanMove = true;
                npc.SetMaxSpeed?.Invoke(npc.WalkSpeed);
                npc.SetDestination?.Invoke(SlotPosition(i) + entries[i].SlotOffset);
            }
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmos()
        {
            Vector3 dir = Direction.sqrMagnitude > 0.001f ? Direction.normalized : Vector3.forward;

            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.9f);
            for (int i = 0; i < MaxMembers; i++)
            {
                Gizmos.DrawWireSphere(SlotPosition(i), 0.3f);
            }

            Gizmos.DrawLine(transform.position, transform.position + dir * Spacing * Mathf.Max(0, MaxMembers - 1));
            Gizmos.DrawWireSphere(transform.position, 0.5f);
        }

        #endregion
    }
}
