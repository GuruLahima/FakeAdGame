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

        public void Add(Transform obj, Vector3 offset)
        {
            Vector2Int cell = GetCell(obj.position + offset);

            if (!_grid.ContainsKey(cell))
                _grid[cell] = new List<Transform>();

            _grid[cell].Add(obj);
        }

        public void Add(Transform obj)
        {
            Vector2Int cell = GetCell(obj.position);

            if (!_grid.ContainsKey(cell))
                _grid[cell] = new List<Transform>();

            _grid[cell].Add(obj);
        }

        public void Move(Transform obj)
        {

            Vector2Int cell = GetCell(obj.position);

            if (!_grid.ContainsKey(cell))
                _grid[cell] = new List<Transform>();

            if (!_grid[cell].Contains(obj))
            {
                _grid[cell].Add(obj);

                // remove the obj from the previous cell. we just search the nearby cells
                for (int x = -1; x <= 1; x++)
                {
                    for (int y = -1; y <= 1; y++)
                    {
                        Vector2Int nearbyCell = new Vector2Int(x, y);

                        if (_grid.TryGetValue(nearbyCell, out List<Transform> objects))
                        {
                            if (objects.Contains(obj))
                            {
                                _grid[nearbyCell].Remove(obj);
                            }
                        }
                    }
                }
            }

        }

        public void Move(Transform obj, Vector3 offset)
        {

            Vector2Int cell = GetCell(obj.position + offset);

            if (!_grid.ContainsKey(cell))
                _grid[cell] = new List<Transform>();

            if (!_grid[cell].Contains(obj))
            {
                // remove the obj from the previous cell. we just search the nearby cells
                for (int x = cell.x - 1; x <= cell.x + 1; x++)
                {
                    for (int y = cell.y - 1; y <= cell.y + 1; y++)
                    {
                        Vector2Int nearbyCell = new Vector2Int(x, y);

                        if (_grid.TryGetValue(nearbyCell, out List<Transform> objects))
                        {
                            if (objects.Contains(obj))
                            {
                                _grid[nearbyCell].Remove(obj);
                            }
                        }
                    }
                }

                _grid[cell].Add(obj);
            }

        }

        public void MoveFrom(Transform obj, Vector2Int fromCell)
        {

            Vector2Int toCell = GetCell(obj.position);

            if (!_grid.ContainsKey(toCell))
                _grid[toCell] = new List<Transform>();

            if (_grid[fromCell].Contains(obj))
            {
                _grid[fromCell].Remove(obj);
            }

            if (!_grid[toCell].Contains(obj))
            {
                _grid[toCell].Add(obj);
            }
        }


        public bool ShouldMove(Transform obj, Vector3 offset, Vector2Int fromCell)
        {

            Vector2Int toCell = GetCell(obj.position + offset);

            if (toCell == fromCell)
                return false;

            return true;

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

        public Vector2Int GetCell(Vector3 position)
        {
            return new Vector2Int(
                Mathf.FloorToInt(position.x / _cellSize),
                Mathf.FloorToInt(position.z / _cellSize)
            );
        }

        public List<Transform> GetObjectsInCell(Vector2Int cell)
        {
            return _grid[cell];
        }

        public Dictionary<Vector2Int, List<Transform>> Grid()
        {
            return _grid;
        }
    }
}