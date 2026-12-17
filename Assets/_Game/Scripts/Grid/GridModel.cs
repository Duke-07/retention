using System;
using System.Collections.Generic;
using UnityEngine;

namespace JamOut.Grid
{
    public sealed class GridVehicleState
    {
        public int Id { get; }
        public Vector2Int[] Cells { get; }
        public Direction Direction { get; }
        public string Type { get; }
        public int ColorIndex { get; }
        public Vector2Int FrontCell { get; }
        public bool IsBlocker => Direction == Direction.None || string.Equals(Type, "cow", StringComparison.OrdinalIgnoreCase);

        public GridVehicleState(int id, Vector2Int[] cells, Direction direction, string type, int colorIndex)
        {
            if (cells == null || cells.Length == 0 || cells.Length > 4)
            {
                throw new ArgumentException($"Vehicle {id} must occupy 1-4 cells.");
            }

            Id = id;
            Cells = (Vector2Int[])cells.Clone();
            Direction = direction;
            Type = string.IsNullOrEmpty(type) ? "car" : type;
            ColorIndex = colorIndex;
            FrontCell = ComputeFrontCell(Cells, Direction);
        }

        private static Vector2Int ComputeFrontCell(Vector2Int[] cells, Direction dir)
        {
            if (dir == Direction.None || cells.Length == 1)
            {
                return cells[0];
            }

            Vector2Int step = dir.ToVector();
            Vector2Int best = cells[0];
            int bestProj = best.x * step.x + best.y * step.y;
            for (int i = 1; i < cells.Length; i++)
            {
                int proj = cells[i].x * step.x + cells[i].y * step.y;
                if (proj > bestProj)
                {
                    bestProj = proj;
                    best = cells[i];
                }
            }
            return best;
        }
    }

    public sealed class GridModel
    {
        public int Width { get; }
        public int Height { get; }

        private readonly int[,] _occupancy;
        private readonly Dictionary<int, GridVehicleState> _vehicles = new Dictionary<int, GridVehicleState>();

        public GridModel(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException("Grid dimensions must be positive.");
            }

            Width = width;
            Height = height;
            _occupancy = new int[width, height];
            Clear();
        }

        public IReadOnlyDictionary<int, GridVehicleState> Vehicles => _vehicles;

        public int MovableVehicleCount
        {
            get
            {
                int count = 0;
                foreach (var v in _vehicles.Values)
                {
                    if (!v.IsBlocker)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public void Clear()
        {
            _vehicles.Clear();
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    _occupancy[x, y] = Cell.EmptyId;
                }
            }
        }

        public bool InBounds(Vector2Int p)
        {
            return p.x >= 0 && p.x < Width && p.y >= 0 && p.y < Height;
        }

        public bool IsOccupied(Vector2Int p)
        {
            return InBounds(p) && _occupancy[p.x, p.y] != Cell.EmptyId;
        }

        public int Get(Vector2Int p)
        {
            return InBounds(p) ? _occupancy[p.x, p.y] : Cell.EmptyId;
        }

        public bool TryGetVehicle(int id, out GridVehicleState vehicle)
        {
            return _vehicles.TryGetValue(id, out vehicle);
        }

        public bool CanPlace(Vector2Int[] cells, int ignoreId = Cell.EmptyId)
        {
            if (cells == null || cells.Length == 0 || cells.Length > 4)
            {
                return false;
            }

            for (int i = 0; i < cells.Length; i++)
            {
                Vector2Int c = cells[i];
                if (!InBounds(c))
                {
                    return false;
                }
                int occupant = _occupancy[c.x, c.y];
                if (occupant != Cell.EmptyId && occupant != ignoreId)
                {
                    return false;
                }
                for (int j = i + 1; j < cells.Length; j++)
                {
                    if (cells[j] == c)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        public void AddVehicle(GridVehicleState vehicle)
        {
            if (_vehicles.ContainsKey(vehicle.Id))
            {
                throw new InvalidOperationException($"Duplicate vehicle id {vehicle.Id}");
            }
            if (!CanPlace(vehicle.Cells))
            {
                throw new InvalidOperationException($"Cannot place vehicle {vehicle.Id}: out of bounds or overlapping.");
            }

            _vehicles[vehicle.Id] = vehicle;
            foreach (Vector2Int c in vehicle.Cells)
            {
                _occupancy[c.x, c.y] = vehicle.Id;
            }
        }

        public bool RemoveVehicle(int id)
        {
            if (!_vehicles.TryGetValue(id, out GridVehicleState vehicle))
            {
                return false;
            }

            foreach (Vector2Int c in vehicle.Cells)
            {
                if (InBounds(c) && _occupancy[c.x, c.y] == id)
                {
                    _occupancy[c.x, c.y] = Cell.EmptyId;
                }
            }
            _vehicles.Remove(id);
            return true;
        }

        public GridModel Clone()
        {
            var copy = new GridModel(Width, Height);
            foreach (var v in _vehicles.Values)
            {
                copy.AddVehicle(new GridVehicleState(v.Id, v.Cells, v.Direction, v.Type, v.ColorIndex));
            }
            return copy;
        }
    }
}
