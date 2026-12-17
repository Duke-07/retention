using System;
using System.Collections.Generic;
using JamOut.Grid;
using UnityEngine;

namespace JamOut.Levels
{
    public sealed class LevelSolveResult
    {
        public bool IsSolvable { get; set; }
        public List<int> SolutionOrder { get; } = new List<int>();
        public List<int> RemainingCyclicIds { get; } = new List<int>();
        public int VehicleCount { get; set; }
        public int BlockerCount { get; set; }
        public int DependencyDepth { get; set; }
        public int InitialFreeMoves { get; set; }
        public int TrapCount { get; set; }
    }

    public static class LevelSolver
    {
        public static LevelSolveResult Solve(LevelData level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            GridModel grid = level.ToGridModel();
            return Solve(grid);
        }

        public static LevelSolveResult Solve(GridModel sourceGrid)
        {
            var result = new LevelSolveResult();
            if (sourceGrid == null)
            {
                return result;
            }

            GridModel work = sourceGrid.Clone();
            var movableIds = new List<int>();
            var blockerIds = new HashSet<int>();

            foreach (var v in work.Vehicles.Values)
            {
                if (v.IsBlocker)
                {
                    blockerIds.Add(v.Id);
                }
                else
                {
                    movableIds.Add(v.Id);
                }
            }

            movableIds.Sort();
            result.VehicleCount = movableIds.Count;
            result.BlockerCount = blockerIds.Count;

            if (movableIds.Count == 0)
            {
                result.IsSolvable = false;
                return result;
            }

            // Build initial "blocked-by" adjacency:
            // blockersOf[v] = vehicles/blockers that sit on v's exit ray.
            // blocksWho[u] = vehicles whose exit ray hits u.
            var blockersOf = new Dictionary<int, List<int>>();
            var blocksWho = new Dictionary<int, List<int>>();
            foreach (int id in movableIds)
            {
                blockersOf[id] = PathChecker.GetBlockingVehicles(work, id);
                blocksWho[id] = new List<int>();
            }
            foreach (int id in movableIds)
            {
                foreach (int b in blockersOf[id])
                {
                    if (blocksWho.TryGetValue(b, out var list))
                    {
                        list.Add(id);
                    }
                }
            }

            int initialFree = 0;
            int trapCount = 0;
            foreach (int id in movableIds)
            {
                if (blockersOf[id].Count == 0)
                {
                    initialFree++;
                }
                else
                {
                    // Looks free immediately ahead (first cell in front is empty) and blocks others
                    GridVehicleState v = work.Vehicles[id];
                    Vector2Int ahead = v.FrontCell + v.Direction.ToVector();
                    if (work.InBounds(ahead) && !work.IsOccupied(ahead) && blocksWho[id].Count >= 1)
                    {
                        trapCount++;
                    }
                }
            }
            result.InitialFreeMoves = initialFree;
            result.TrapCount = trapCount;

            // If any movable vehicle is directly blocked by a static blocker, it can never exit.
            bool blockedByStatic = false;
            foreach (int id in movableIds)
            {
                foreach (int b in blockersOf[id])
                {
                    if (blockerIds.Contains(b))
                    {
                        blockedByStatic = true;
                        break;
                    }
                }
            }

            if (!blockedByStatic)
            {
                // Greedy peeling (exact because vehicles only leave the grid, never re-enter)
                var remaining = new List<int>(movableIds);
                bool progressed = true;
                while (remaining.Count > 0 && progressed)
                {
                    progressed = false;
                    for (int i = 0; i < remaining.Count; i++)
                    {
                        int id = remaining[i];
                        if (PathChecker.CanExit(work, id))
                        {
                            work.RemoveVehicle(id);
                            result.SolutionOrder.Add(id);
                            remaining.RemoveAt(i);
                            progressed = true;
                            break;
                        }
                    }
                }
            }

            foreach (var v in work.Vehicles.Values)
            {
                if (!v.IsBlocker)
                {
                    result.RemainingCyclicIds.Add(v.Id);
                }
            }

            result.IsSolvable = result.RemainingCyclicIds.Count == 0;
            if (result.IsSolvable)
            {
                result.DependencyDepth = ComputeLongestChain(movableIds, blockersOf);
            }

            return result;
        }

        private static int ComputeLongestChain(List<int> movableIds, Dictionary<int, List<int>> blockersOf)
        {
            var memo = new Dictionary<int, int>();
            int maxDepth = 0;
            foreach (int id in movableIds)
            {
                int d = DepthOf(id, blockersOf, memo);
                if (d > maxDepth)
                {
                    maxDepth = d;
                }
            }
            return maxDepth;
        }

        private static int DepthOf(int id, Dictionary<int, List<int>> blockersOf, Dictionary<int, int> memo)
        {
            if (memo.TryGetValue(id, out int cached))
            {
                return cached;
            }

            int bestBlockerDepth = 0;
            if (blockersOf.TryGetValue(id, out var blockers))
            {
                foreach (int b in blockers)
                {
                    if (blockersOf.ContainsKey(b))
                    {
                        int d = DepthOf(b, blockersOf, memo);
                        if (d > bestBlockerDepth)
                        {
                            bestBlockerDepth = d;
                        }
                    }
                }
            }

            int total = 1 + bestBlockerDepth;
            memo[id] = total;
            return total;
        }
    }
}
