using System;
using UnityEngine;

namespace NPC_Systems
{
    /// <summary>
    /// One entry in an <see cref="NPCPoolDefinition"/>: which NPC prefab to spawn
    /// and how likely it is to be picked relative to the other entries.
    /// </summary>
    [Serializable]
    public class NPCPoolEntry
    {
        [Tooltip("NPC prefab to spawn. Must have a NonPC component.")]
        public NonPC Prefab;

        [Tooltip("Relative chance of picking this entry (higher = more common). 0 excludes it.")]
        [Min(0f)]
        public float Weight = 1f;

        [Tooltip("Optional. When set, this entry only spawns inside these zones (leave empty = any zone).")]
        public NPCZone[] AllowedZones = Array.Empty<NPCZone>();

        [Tooltip("Optional. Randomise skin / hair / shirt / pants / face on spawn using NPCAppearanceRandomiser.")]
        public bool RandomiseAppearance = true;

        [Tooltip("Optional overrides applied to every spawned NPC of this entry.")]
        public NPCPersonality Personality = new NPCPersonality();

        public bool IsValid => Prefab != null && Weight > 0f;

        public bool AllowsZone(NPCZone zone)
        {
            if (AllowedZones == null || AllowedZones.Length == 0)
                return true;

            foreach (NPCZone allowed in AllowedZones)
            {
                if (allowed == zone)
                    return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Shared NPC pool asset. Create via
    /// Assets → Create → NPC Systems → NPC Pool. Stores NPC prefab entries with
    /// weights and optional zone restrictions for weighted random spawning.
    /// </summary>
    [CreateAssetMenu(fileName = "NPCPool", menuName = "NPC Systems/NPC Pool", order = 10)]
    public class NPCPoolDefinition : ScriptableObject
    {
        [Tooltip("NPCs available for spawning. Weight controls relative frequency.")]
        public NPCPoolEntry[] Entries = Array.Empty<NPCPoolEntry>();

        /// <summary>Total spawn weight across all valid entries.</summary>
        public float TotalWeight
        {
            get
            {
                float total = 0f;
                if (Entries == null) return total;
                foreach (NPCPoolEntry entry in Entries)
                    if (entry != null && entry.IsValid)
                        total += entry.Weight;
                return total;
            }
        }

        /// <summary>Picks a random valid entry, optionally restricted to a zone.</summary>
        public NPCPoolEntry PickRandom(NPCZone zone = null, System.Random random = null)
        {
            if (Entries == null || Entries.Length == 0)
                return null;

            System.Random rng = random ?? new System.Random();

            // Prefer entries that allow the zone; fall back to any valid entry.
            float total = 0f;
            foreach (NPCPoolEntry entry in Entries)
                if (entry != null && entry.IsValid && entry.AllowsZone(zone))
                    total += entry.Weight;

            if (total <= 0f)
            {
                foreach (NPCPoolEntry entry in Entries)
                    if (entry != null && entry.IsValid)
                        total += entry.Weight;
                zone = null;
            }

            if (total <= 0f)
                return null;

            double roll = rng.NextDouble() * total;
            foreach (NPCPoolEntry entry in Entries)
            {
                if (entry == null || !entry.IsValid) continue;
                if (zone != null && !entry.AllowsZone(zone)) continue;

                roll -= entry.Weight;
                if (roll <= 0)
                    return entry;
            }

            // floating point safety: return last matching entry
            for (int i = Entries.Length - 1; i >= 0; i--)
                if (Entries[i] != null && Entries[i].IsValid && (zone == null || Entries[i].AllowsZone(zone)))
                    return Entries[i];

            return null;
        }
    }
}
