using System;
using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    /// <summary>
    /// Basic appearance randomiser for NPCs — the seed of the future
    /// customisation/randomisation tool.
    ///
    /// Configure one <see cref="PartSlots"/> entry per body part (Skin, Hair,
    /// Shirt, Pants, Face). Each entry lists the SpriteRenderer (or any
    /// component exposing a sprite) variants that part can take; on
    /// <see cref="Randomise"/> one variant per part is chosen at random.
    ///
    /// The NPC Level Director calls this automatically for pool entries with
    /// "Randomise Appearance" enabled. Extend this class (or replace it) later
    /// with materials, colours, accessories etc. — nothing else in the NPC
    /// system depends on its internals.
    /// </summary>
    [DisallowMultipleComponent]
    public class NPCAppearanceRandomiser : MonoBehaviour
    {
        [Serializable]
        public class PartSlot
        {
            [Tooltip("Body part name, e.g. Skin, Hair, Shirt, Pants, Face.")]
            public string PartName = "Part";

            [Tooltip("Renderer whose sprite is swapped. Must be a SpriteRenderer.")]
            public SpriteRenderer Renderer;

            [Tooltip("Possible sprites for this part. One is picked at random.")]
            public Sprite[] Variants = Array.Empty<Sprite>();

            public bool IsValid => Renderer != null && Variants != null && Variants.Length > 0;
        }

        [Tooltip("One slot per customisable body part.")]
        public List<PartSlot> PartSlots = new List<PartSlot>();

        [Tooltip("Pick a new look every time the NPC is enabled (e.g. pooled respawns).")]
        public bool RandomiseOnEnable = true;

        /// <summary>Currently applied variant index per part (-1 = none).</summary>
        public int[] AppliedVariants { get; private set; } = Array.Empty<int>();

        private void OnEnable()
        {
            if (RandomiseOnEnable)
                Randomise();
        }

        /// <summary>
        /// Applies a random variant to every configured part. Returns the number
        /// of parts that were actually changed.
        /// </summary>
        public int Randomise()
        {
            if (PartSlots == null || PartSlots.Count == 0)
                return 0;

            AppliedVariants = new int[PartSlots.Count];
            int changed = 0;

            for (int i = 0; i < PartSlots.Count; i++)
            {
                PartSlot slot = PartSlots[i];
                AppliedVariants[i] = -1;

                if (slot == null || !slot.IsValid)
                    continue;

                Sprite variant = slot.Variants[UnityEngine.Random.Range(0, slot.Variants.Length)];
                if (variant == null)
                    continue;

                slot.Renderer.sprite = variant;
                AppliedVariants[i] = Array.IndexOf(slot.Variants, variant);
                changed++;
            }

            return changed;
        }

        /// <summary>Sets a specific variant for a part by name (for deterministic lookups later).</summary>
        public bool SetVariant(string partName, Sprite variant)
        {
            foreach (PartSlot slot in PartSlots)
            {
                if (slot == null || slot.PartName != partName || slot.Renderer == null)
                    continue;

                slot.Renderer.sprite = variant;
                return true;
            }

            return false;
        }
    }
}
