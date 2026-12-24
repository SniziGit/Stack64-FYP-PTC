using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    public class WorldTile
    {
        public Vector2Int GridPosition { get; private set; }

        public HashSet<NonPC> NPCList = new HashSet<NonPC>(); 

        public WorldTile(Vector2Int gridPosition)
        {
            this.GridPosition = gridPosition;
        }
    }
}
