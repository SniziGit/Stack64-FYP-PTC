using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    public partial class NonPCManager
    {
        [SerializeField] float visionScanRate = 1f;

        // reused buffer for the no-grid fallback scan
        readonly HashSet<NonPC> fallbackBuffer = new HashSet<NonPC>();


        void ScanNearbyNPCs(NonPC npc)
        {
            if (Grid == null)
            {
                // No WorldGrid: brute-force distance check. Fine for small/medium
                // crowds; add a WorldGrid for large ones.
                float range = npc.Sensor.Range * 1.5f;
                float sqrRange = range * range;
                Vector3 pos = npc.Position;

                fallbackBuffer.Clear();
                foreach (NonPC other in npcList)
                {
                    if (other != null && other != npc &&
                        (other.Position - pos).sqrMagnitude <= sqrRange)
                    {
                        fallbackBuffer.Add(other);
                    }
                }

                npc.Sensor.UpdateNPCsInRange(fallbackBuffer);
                npc.Sensor.SensorScan();
                return;
            }

            int scanRadius = Mathf.FloorToInt(npc.Sensor.Range / Grid.TileSize) + 1;

            for (int x = -scanRadius; x <= scanRadius; x++)
            {
                for (int y = -scanRadius; y <= scanRadius; y++)
                {
                    Vector2Int tilePosition = npc.GridPosition + new Vector2Int(x, y);

                    WorldTile tile = Grid.GetTile(tilePosition);

                    if (tile != null)
                    {
                        npc.Sensor.UpdateNPCsInRange(tile.NPCList);
                    }
                    
                }
            }


            npc.Sensor.SensorScan();
        }


        IEnumerator CR_Vision()
        {
            var scanWaitTime = new WaitForSeconds(visionScanRate);

            yield return null;

            while (true)
            {
                int npcsScanned = 0;

                for (int i=0; i<npcList.Count; i++)
                {
                    NonPC npc = npcList[i];

                    if (npc.Sensor != null && npc.Sensor.enabled && npc.Alive)
                    {
                        ScanNearbyNPCs(npc);
                        npcsScanned++;
                    }

                    if (npcsScanned >= 5)
                    {
                        yield return null;
                        npcsScanned = 0;
                    }
                }

                yield return scanWaitTime;
            }

        }


        void VisionUpdate()
        {
            foreach (NonPC npc in npcList)
            {
                npc.Sensor?.SensorUpdate();
            }
        }
    }
}
