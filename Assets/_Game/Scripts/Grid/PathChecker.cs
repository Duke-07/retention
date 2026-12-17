using System.Collections.Generic;
using UnityEngine;

namespace JamOut.Grid
{
    public static class PathChecker
    {
        public static bool CanExit(GridModel grid, int vehicleId)
        {
            return CanExit(grid, vehicleId, out _, out _);
        }

        public static bool CanExit(GridModel grid, int vehicleId, out Vector2Int blockerCell, out int exitSteps)
        {
            blockerCell = default;
            exitSteps = 0;

            if (grid == null || !grid.TryGetVehicle(vehicleId, out GridVehicleState v) || v.IsBlocker)
            {
                return false;
            }

            Vector2Int step = v.Direction.ToVector();
            if (step == Vector2Int.zero)
            {
                return false;
            }

            Vector2Int p = v.FrontCell + step;
            while (grid.InBounds(p))
            {
                if (grid.IsOccupied(p) && grid.Get(p) != v.Id)
                {
                    blockerCell = p;
                    return false;
                }
                exitSteps++;
                p += step;
            }

            return true;
        }

        public static List<int> GetBlockingVehicles(GridModel grid, int vehicleId)
        {
            var blockers = new List<int>();
            if (grid == null || !grid.TryGetVehicle(vehicleId, out GridVehicleState v) || v.IsBlocker)
            {
                return blockers;
            }

            Vector2Int step = v.Direction.ToVector();
            Vector2Int p = v.FrontCell + step;
            while (grid.InBounds(p))
            {
                int occ = grid.Get(p);
                if (occ != Cell.EmptyId && occ != v.Id && !blockers.Contains(occ))
                {
                    blockers.Add(occ);
                }
                p += step;
            }
            return blockers;
        }
    }
}
