using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    public class WorldGrid : MonoBehaviour
    {
        public static WorldGrid Instance => NonPCManager.Instance.Grid;

        [Tooltip("Size of the grid in tiles along the x and z axis")]
        public Vector2Int Size = new Vector2Int(20, 20);

        [Tooltip("How big is a tile in meters")]
        public float TileSize = 5f;

        private WorldTile[,] _tiles = null;


        [Header("Gizmos")]
        [SerializeField] private bool _drawGizmos = false;
        [SerializeField] float _gizmoHeight = 1f;
        [SerializeField] Color _gizmoColor = Color.green;


        private void OnDrawGizmos()
        {
            if (!_drawGizmos) return;

            Gizmos.color = _gizmoColor;

            for (int x = 0; x <= Size.x; x++)
            {
                for (int y = 0; y <= Size.y; y++)
                {
                    Vector3 size = new Vector3(TileSize, _gizmoHeight, TileSize);
                    Vector3 center = GridToWorld(new Vector2Int(x, y), true);
                    center.y += size.y / 2f;

                    Gizmos.DrawWireCube(center, size);
                }
            }
        }


        internal void InitializeGridInternal()
        {
            _tiles = new WorldTile[Size.x, Size.y];

            for (int x = 0; x < Size.x; x++)
            {
                for (int y = 0; y < Size.y; y++)
                {
                    _tiles[x, y] = new WorldTile(new Vector2Int(x, y));
                }
            }
        }


        public bool IsGridPositionValid(Vector2Int p)
        {
            return p.x >= 0 && p.x < Size.x && p.y >= 0 && p.y < Size.y;
        }


        public WorldTile GetTile(Vector2Int gridPosition)
        {
            if (IsGridPositionValid(gridPosition))
            {
                return _tiles[gridPosition.x, gridPosition.y];
            }

            return null;
        }


        public Vector3 GridToWorld(Vector2Int gridPosition, bool atCenter = false)
        {
            float x = gridPosition.x * TileSize;
            float z = gridPosition.y * TileSize;

            if (atCenter)
            {
                x += TileSize / 2f;
                z += TileSize / 2f;
            }

            return new Vector3(x, 0f, z) + transform.position;
        }


        public Vector2Int WorldToGrid(Vector3 worldPosition)
        {
            Vector3 localPosition = worldPosition - transform.position;

            int x = Mathf.FloorToInt(localPosition.x / TileSize);
            int y = Mathf.FloorToInt(localPosition.z / TileSize);

            return new Vector2Int(x, y);
        }

    }
}
