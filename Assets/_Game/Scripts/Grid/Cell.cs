using UnityEngine;

namespace JamOut.Grid
{
    public struct Cell
    {
        public const int EmptyId = -1;

        public Vector2Int Coord;
        public int OccupantVehicleId;

        public bool IsOccupied => OccupantVehicleId != EmptyId;

        public Cell(Vector2Int coord, int occupantId = EmptyId)
        {
            Coord = coord;
            OccupantVehicleId = occupantId;
        }
    }
}
