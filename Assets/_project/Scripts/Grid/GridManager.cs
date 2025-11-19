using UnityEngine;
using System.Collections.Generic;

namespace SpaceportJam.Grid
{
    public class GridManager : MonoBehaviour
    {
        public static GridManager Instance { get; private set; }

        private ShipController[,,] _grid;
        private Vector3Int _gridSize;

        private void Awake()
        {
            Instance = this;
        }

        public void InitializeGrid(Vector3Int size)
        {
            _gridSize = size;
            _grid = new ShipController[size.x, size.y, size.z];
        }

        public bool IsValidPosition(Vector3Int pos)
        {
            if (_grid == null) return false;
            return pos.x >= 0 && pos.x < _gridSize.x &&
                   pos.y >= 0 && pos.y < _gridSize.y &&
                   pos.z >= 0 && pos.z < _gridSize.z;
        }

        public bool IsOccupied(Vector3Int pos)
        {
            if (!IsValidPosition(pos)) return false;
            return _grid[pos.x, pos.y, pos.z] != null;
        }

        public ShipController GetShip(Vector3Int pos)
        {
            if (!IsValidPosition(pos)) return null;
            return _grid[pos.x, pos.y, pos.z];
        }

        public void RegisterShip(Vector3Int pos, ShipController ship)
        {
            if (IsValidPosition(pos))
            {
                _grid[pos.x, pos.y, pos.z] = ship;
            }
        }

        public void RemoveShip(Vector3Int pos)
        {
            if (IsValidPosition(pos))
            {
                _grid[pos.x, pos.y, pos.z] = null;
            }
        }
        
        public Vector3 GetWorldPosition(Vector3Int gridPos)
        {
            // Center the grid around (0,0,0)
            // Offset is -size/2 + 0.5 (since pivot is usually center of cube)
            Vector3 offset = new Vector3(
                -(_gridSize.x - 1) * 0.5f,
                -(_gridSize.y - 1) * 0.5f,
                -(_gridSize.z - 1) * 0.5f
            );
            
            return new Vector3(gridPos.x, gridPos.y, gridPos.z) + offset;
        }
    }
}

