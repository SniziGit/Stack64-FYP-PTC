using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    /// <summary>
    /// Central registry + perception driver for all <see cref="NonPC"/>s.
    /// The <see cref="WorldGrid"/> is OPTIONAL: when present it accelerates
    /// vision scans for large crowds; without it a simple distance-based
    /// fallback is used, which is fine for small/medium scenes.
    /// </summary>
    public partial class NonPCManager : MonoBehaviour
    {
        #region Singleton

        private static NonPCManager _instance;

        public static NonPCManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<NonPCManager>();

                    if (_instance == null)
                    {
                        return null;
                    }

                    if (_instance.Grid == null)
                    {
                        _instance.Grid = _instance.GetComponent<WorldGrid>();
                    }

                    _instance.Grid?.InitializeGridInternal();
                }

                return _instance;
            }
        }

        #endregion

        public WorldGrid Grid;

        [SerializeField] List<NonPC> npcList = new List<NonPC>();

        public void AddNonPC(NonPC npc)
        {
            npcList.Add(npc);

            if (Grid == null)
                return;

            npc.GridPosition = Grid.WorldToGrid(npc.Position);

            WorldTile tile = Grid.GetTile(npc.GridPosition);

            if (tile != null)
            {
                tile.NPCList.Add(npc);
            }
            else
            {
                Debug.LogError($"NPC outside grid, grid position = {npc.GridPosition}");
            }
        }


        public void RemoveNonPC(NonPC npc)
        {
            npcList.Remove(npc);

            if (Grid != null)
            {
                WorldTile tile = Grid.GetTile(npc.GridPosition);
                tile?.NPCList.Remove(npc);
            }
        }


        #region Unity Methods

        private void Awake()
        {
            if (Grid == null)
            {
                Grid = GetComponent<WorldGrid>();
            }
        }

        private void Start()
        {
            StartCoroutine(CR_Vision());
        }

        private void Update()
        {
            UpdateGridPositions();
            VisionUpdate();
        }

        #endregion


        void UpdateGridPositions()
        {
            if (Grid == null)
                return;

            foreach (NonPC npc in npcList)
            {
                Vector2Int gridPos = Grid.WorldToGrid(npc.Position);

                if (gridPos != npc.GridPosition)
                {
                    WorldTile oldTile = Grid.GetTile(npc.GridPosition);
                    WorldTile newTile = Grid.GetTile(gridPos);

                    oldTile?.NPCList.Remove(npc);
                    newTile?.NPCList.Add(npc);
                }

                npc.GridPosition = gridPos;
            }
        }
    }
}
