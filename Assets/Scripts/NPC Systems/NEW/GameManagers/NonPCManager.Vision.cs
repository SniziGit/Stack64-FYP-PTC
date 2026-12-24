using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    public partial class NonPCManager
    {
        [SerializeField] float visionScanRate = 1f;


        void ScanNearbyNPCs(NonPC npc)
        {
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
