using System.Collections.Generic;
using UnityEngine;

namespace Patterns.Optimization.SpatialPartition
{
    public class SpatialGrid
    {
        private float _cellSize;
        private Dictionary<Vector2Int, List<Transform>> _grid = new();

        public SpatialGrid(float cellSize)
        {
            this._cellSize = cellSize;
        }

        public void Clear()
        {
            _grid.Clear();
        }

        public void Add(Transform obj)
        {
            Vector2Int cell = GetCell(obj.position);

            if (!_grid.ContainsKey(cell))
                _grid[cell] = new List<Transform>();

            _grid[cell].Add(obj);
        }

        public List<Transform> GetNearby(Vector3 position)
        {
            List<Transform> nearby = new();
            Vector2Int centerCell = GetCell(position);

            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    Vector2Int cell = centerCell + new Vector2Int(x, y);

                    if (_grid.TryGetValue(cell, out List<Transform> objects))
                    {
                        nearby.AddRange(objects);
                    }
                }
            }

            return nearby;
        }

        private Vector2Int GetCell(Vector3 position)
        {
            return new Vector2Int(
                Mathf.FloorToInt(position.x / _cellSize),
                Mathf.FloorToInt(position.z / _cellSize)
            );
        }
    }
}