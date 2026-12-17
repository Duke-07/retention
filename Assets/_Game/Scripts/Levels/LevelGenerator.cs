using System;
using System.Collections.Generic;
using JamOut.Grid;
using UnityEngine;

namespace JamOut.Levels
{
    public struct LevelBandSpec
    {
        public int Width;
        public int Height;
        public int MinVehicles;
        public int MaxVehicles;
        public int MinDepth;
        public int MaxDepth;
        public int MinFreeMoves;
        public int MaxFreeMoves;
        public int BlockerCount;
        public bool AllowBuses;
        public bool AllowTrucks;
        public bool IsBoss;
    }

    public static class LevelGenerator
    {
        private static readonly Direction[] AllDirs = { Direction.U, Direction.D, Direction.L, Direction.R };

        public static LevelBandSpec GetBandForLevel(int levelId)
        {
            // G8 Difficulty Curve + pacing rule:
            // After every hard/boss level (10, 20, 30, 40, 50), give two easy breather levels.
            bool isBoss = levelId >= 10 && levelId % 10 == 0;
            bool isBreatherAfterBoss = levelId > 10 && ((levelId - 1) % 10 == 0 || (levelId - 2) % 10 == 0);

            if (levelId <= 5)
            {
                bool small = levelId <= 2;
                return new LevelBandSpec
                {
                    Width = small ? 4 : 5,
                    Height = small ? 4 : 5,
                    MinVehicles = levelId == 1 ? 3 : (small ? 3 : 4),
                    MaxVehicles = levelId == 1 ? 3 : (small ? 4 : 6),
                    MinDepth = levelId == 1 ? 2 : 1,
                    MaxDepth = 2,
                    MinFreeMoves = 1,
                    MaxFreeMoves = levelId == 1 ? 1 : 3,
                    BlockerCount = 0,
                    AllowBuses = false,
                    AllowTrucks = false,
                    IsBoss = false
                };
            }

            if (levelId <= 15)
            {
                if (isBoss)
                {
                    return new LevelBandSpec
                    {
                        Width = 5, Height = 6,
                        MinVehicles = 10, MaxVehicles = 12,
                        MinDepth = 3, MaxDepth = 4,
                        MinFreeMoves = 1, MaxFreeMoves = 2,
                        BlockerCount = 0,
                        AllowBuses = true, AllowTrucks = false, IsBoss = true
                    };
                }
                if (isBreatherAfterBoss)
                {
                    return new LevelBandSpec
                    {
                        Width = 5, Height = 6,
                        MinVehicles = 6, MaxVehicles = 8,
                        MinDepth = 2, MaxDepth = 2,
                        MinFreeMoves = 2, MaxFreeMoves = 4,
                        BlockerCount = 0,
                        AllowBuses = true, AllowTrucks = false, IsBoss = false
                    };
                }
                return new LevelBandSpec
                {
                    Width = 5, Height = 6,
                    MinVehicles = 7, MaxVehicles = 11,
                    MinDepth = 2, MaxDepth = 4,
                    MinFreeMoves = 1, MaxFreeMoves = 3,
                    BlockerCount = 0,
                    AllowBuses = true, AllowTrucks = false, IsBoss = false
                };
            }

            if (levelId <= 30)
            {
                if (isBoss)
                {
                    return new LevelBandSpec
                    {
                        Width = 6, Height = 7,
                        MinVehicles = 15, MaxVehicles = 18,
                        MinDepth = 5, MaxDepth = 6,
                        MinFreeMoves = 1, MaxFreeMoves = 2,
                        BlockerCount = 2,
                        AllowBuses = true, AllowTrucks = true, IsBoss = true
                    };
                }
                if (isBreatherAfterBoss)
                {
                    return new LevelBandSpec
                    {
                        Width = 6, Height = 7,
                        MinVehicles = 10, MaxVehicles = 12,
                        MinDepth = 3, MaxDepth = 4,
                        MinFreeMoves = 2, MaxFreeMoves = 4,
                        BlockerCount = 1,
                        AllowBuses = true, AllowTrucks = true, IsBoss = false
                    };
                }
                return new LevelBandSpec
                {
                    Width = 6, Height = 7,
                    MinVehicles = 11, MaxVehicles = 16,
                    MinDepth = 3, MaxDepth = 6,
                    MinFreeMoves = 1, MaxFreeMoves = 3,
                    BlockerCount = 1,
                    AllowBuses = true, AllowTrucks = true, IsBoss = false
                };
            }

            if (levelId <= 60)
            {
                if (isBoss)
                {
                    return new LevelBandSpec
                    {
                        Width = 7, Height = 9,
                        MinVehicles = 22, MaxVehicles = 26,
                        MinDepth = 6, MaxDepth = 8,
                        MinFreeMoves = 1, MaxFreeMoves = 2,
                        BlockerCount = 2,
                        AllowBuses = true, AllowTrucks = true, IsBoss = true
                    };
                }
                if (isBreatherAfterBoss)
                {
                    return new LevelBandSpec
                    {
                        Width = 7, Height = 9,
                        MinVehicles = 14, MaxVehicles = 17,
                        MinDepth = 4, MaxDepth = 5,
                        MinFreeMoves = 2, MaxFreeMoves = 5,
                        BlockerCount = 1,
                        AllowBuses = true, AllowTrucks = true, IsBoss = false
                    };
                }
                return new LevelBandSpec
                {
                    Width = 7, Height = 9,
                    MinVehicles = 15, MaxVehicles = 24,
                    MinDepth = 4, MaxDepth = 8,
                    MinFreeMoves = 1, MaxFreeMoves = 4,
                    BlockerCount = 2,
                    AllowBuses = true, AllowTrucks = true, IsBoss = false
                };
            }

            // 61+ (G8)
            return new LevelBandSpec
            {
                Width = 9, Height = 11,
                MinVehicles = isBreatherAfterBoss ? 20 : 24,
                MaxVehicles = isBoss ? 40 : (isBreatherAfterBoss ? 26 : 36),
                MinDepth = isBoss ? 8 : 6,
                MaxDepth = 12,
                MinFreeMoves = isBreatherAfterBoss ? 2 : 1,
                MaxFreeMoves = isBoss ? 2 : 5,
                BlockerCount = 3,
                AllowBuses = true, AllowTrucks = true, IsBoss = isBoss
            };
        }

        public static LevelData GenerateLevel(int levelId, int? seed = null)
        {
            if (levelId == 1)
            {
                return BuildTutorialLevel1();
            }

            LevelBandSpec band = GetBandForLevel(levelId);
            var rng = new System.Random(seed ?? (levelId * 7919 + 104729));

            const int maxAttempts = 600;
            LevelData bestFallback = null;
            int bestScore = int.MinValue;

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                LevelData candidate = BuildRandomCandidate(levelId, band, rng);
                LevelSolveResult solved = ResolveOrBreakCycles(candidate, rng);
                if (!solved.IsSolvable)
                {
                    continue;
                }

                // Exact band fit check
                if (solved.VehicleCount >= band.MinVehicles &&
                    solved.VehicleCount <= band.MaxVehicles &&
                    solved.DependencyDepth >= band.MinDepth &&
                    solved.DependencyDepth <= band.MaxDepth &&
                    solved.InitialFreeMoves >= band.MinFreeMoves &&
                    solved.InitialFreeMoves <= band.MaxFreeMoves)
                {
                    RenumberIds(candidate);
                    return candidate;
                }

                // Keep closest valid solvable candidate in case strict band is tight
                int penalty = DistancePenalty(solved, band);
                if (penalty > bestScore)
                {
                    bestScore = penalty;
                    bestFallback = candidate;
                }
            }

            if (bestFallback != null)
            {
                RenumberIds(bestFallback);
                return bestFallback;
            }

            // Deterministic constructive fallback guarantees 100% solvability
            LevelData constructed = BuildConstructiveFallback(levelId, band, rng);
            RenumberIds(constructed);
            return constructed;
        }

        private static LevelData BuildTutorialLevel1()
        {
            // Level 1: 4x4, 3 vehicles, depth 2, exactly 1 free vehicle (id 0) so onboarding hand is crystal clear.
            return new LevelData
            {
                id = 1,
                width = 4,
                height = 4,
                lives = 3,
                isBoss = false,
                vehicles = new List<VehicleSpec>
                {
                    new VehicleSpec
                    {
                        id = 0,
                        cells = new List<Vector2Int> { new Vector2Int(2, 1), new Vector2Int(2, 2) },
                        dir = "U",
                        type = "car",
                        color = 1
                    },
                    new VehicleSpec
                    {
                        id = 1,
                        cells = new List<Vector2Int> { new Vector2Int(0, 1), new Vector2Int(1, 1) },
                        dir = "R",
                        type = "car",
                        color = 0
                    },
                    new VehicleSpec
                    {
                        id = 2,
                        cells = new List<Vector2Int> { new Vector2Int(0, 2), new Vector2Int(1, 2) },
                        dir = "R",
                        type = "car",
                        color = 2
                    }
                }
            };
        }

        private static LevelData BuildRandomCandidate(int levelId, LevelBandSpec band, System.Random rng)
        {
            var level = new LevelData
            {
                id = levelId,
                width = band.Width,
                height = band.Height,
                lives = 3,
                isBoss = band.IsBoss
            };

            var grid = new GridModel(band.Width, band.Height);
            int nextId = 0;

            // Place static cow blockers away from edges when possible
            for (int b = 0; b < band.BlockerCount; b++)
            {
                for (int tries = 0; tries < 25; tries++)
                {
                    int x = rng.Next(1, Math.Max(2, band.Width - 1));
                    int y = rng.Next(1, Math.Max(2, band.Height - 1));
                    var cell = new Vector2Int(x, y);
                    if (!grid.IsOccupied(cell))
                    {
                        var blocker = new GridVehicleState(nextId, new[] { cell }, Direction.None, "cow", 0);
                        grid.AddVehicle(blocker);
                        level.vehicles.Add(new VehicleSpec
                        {
                            id = nextId,
                            cells = new List<Vector2Int> { cell },
                            dir = "NONE",
                            type = "cow",
                            color = 0
                        });
                        nextId++;
                        break;
                    }
                }
            }

            int targetVehicles = rng.Next(band.MinVehicles, band.MaxVehicles + 1);
            int placementFailures = 0;

            while (grid.MovableVehicleCount < targetVehicles && placementFailures < 120)
            {
                Direction dir = AllDirs[rng.Next(AllDirs.Length)];
                (string vType, int len) = PickVehicleTypeAndLength(band, rng);

                int x = rng.Next(band.Width);
                int y = rng.Next(band.Height);
                Vector2Int[] cells = BuildLineCells(new Vector2Int(x, y), dir, len);

                if (!grid.CanPlace(cells) || PointsIntoBlocker(grid, cells, dir))
                {
                    placementFailures++;
                    continue;
                }

                int color = rng.Next(8);
                var gv = new GridVehicleState(nextId, cells, dir, vType, color);
                grid.AddVehicle(gv);
                level.vehicles.Add(new VehicleSpec
                {
                    id = nextId,
                    cells = new List<Vector2Int>(cells),
                    dir = dir.ToShortString(),
                    type = vType,
                    color = color
                });
                nextId++;
            }

            return level;
        }

        private static LevelSolveResult ResolveOrBreakCycles(LevelData level, System.Random rng)
        {
            const int repairSteps = 20;
            LevelSolveResult solved = LevelSolver.Solve(level);

            for (int step = 0; step < repairSteps && !solved.IsSolvable; step++)
            {
                if (solved.RemainingCyclicIds.Count == 0)
                {
                    break;
                }

                int pickId = solved.RemainingCyclicIds[rng.Next(solved.RemainingCyclicIds.Count)];
                int idx = level.vehicles.FindIndex(v => v.id == pickId);
                if (idx < 0) break;

                VehicleSpec target = level.vehicles[idx];
                Direction current = target.GetDirection();
                Direction flipped = current.Opposite();

                // First try reversing the vehicle along its axis if doing so doesn't aim at a cow
                GridModel grid = level.ToGridModel();
                if (!PointsIntoBlocker(grid, target.cells.ToArray(), flipped) && rng.NextDouble() < 0.7)
                {
                    target.dir = flipped.ToShortString();
                }
                else
                {
                    level.vehicles.RemoveAt(idx);
                }

                solved = LevelSolver.Solve(level);
            }

            return solved;
        }

        private static LevelData BuildConstructiveFallback(int levelId, LevelBandSpec band, System.Random rng)
        {
            // Reverse construction: start with an empty grid and only add vehicles whose exit ray is currently clear
            // (or blocked only by already-placed vehicles if we add in exit order -> guarantees acyclic DAG!).
            var level = new LevelData
            {
                id = levelId,
                width = band.Width,
                height = band.Height,
                lives = 3,
                isBoss = band.IsBoss
            };
            var grid = new GridModel(band.Width, band.Height);
            int nextId = 0;
            int target = band.MinVehicles;

            for (int i = 0; i < 300 && grid.MovableVehicleCount < target; i++)
            {
                Direction dir = AllDirs[rng.Next(AllDirs.Length)];
                (string vType, int len) = PickVehicleTypeAndLength(band, rng);
                Vector2Int origin = new Vector2Int(rng.Next(band.Width), rng.Next(band.Height));
                Vector2Int[] cells = BuildLineCells(origin, dir, len);

                if (!grid.CanPlace(cells)) continue;

                // Ensure the new vehicle can either exit right now or is placed behind existing ones without cycle:
                var candidate = new GridVehicleState(nextId, cells, dir, vType, rng.Next(8));
                grid.AddVehicle(candidate);
                var testSpec = new VehicleSpec
                {
                    id = nextId,
                    cells = new List<Vector2Int>(cells),
                    dir = dir.ToShortString(),
                    type = vType,
                    color = candidate.ColorIndex
                };
                level.vehicles.Add(testSpec);

                if (!LevelSolver.Solve(level).IsSolvable)
                {
                    grid.RemoveVehicle(nextId);
                    level.vehicles.RemoveAt(level.vehicles.Count - 1);
                }
                else
                {
                    nextId++;
                }
            }

            return level;
        }

        private static (string, int) PickVehicleTypeAndLength(LevelBandSpec band, System.Random rng)
        {
            double roll = rng.NextDouble();
            if (band.AllowTrucks && roll < 0.20)
            {
                return ("truck", rng.NextDouble() < 0.5 ? 3 : 4);
            }
            if (band.AllowBuses && roll < 0.42)
            {
                return ("bus", 3);
            }
            return ("car", rng.NextDouble() < 0.22 ? 1 : 2);
        }

        private static Vector2Int[] BuildLineCells(Vector2Int start, Direction dir, int length)
        {
            Vector2Int step = dir.ToVector();
            var cells = new Vector2Int[length];
            for (int i = 0; i < length; i++)
            {
                cells[i] = start + step * i;
            }
            return cells;
        }

        private static bool PointsIntoBlocker(GridModel grid, Vector2Int[] cells, Direction dir)
        {
            if (dir == Direction.None) return false;
            Vector2Int step = dir.ToVector();
            Vector2Int front = cells[0];
            int best = front.x * step.x + front.y * step.y;
            for (int i = 1; i < cells.Length; i++)
            {
                int proj = cells[i].x * step.x + cells[i].y * step.y;
                if (proj > best)
                {
                    best = proj;
                    front = cells[i];
                }
            }

            Vector2Int p = front + step;
            while (grid.InBounds(p))
            {
                int occ = grid.Get(p);
                if (occ != Cell.EmptyId && grid.TryGetVehicle(occ, out var v) && v.IsBlocker)
                {
                    return true;
                }
                p += step;
            }
            return false;
        }

        private static int DistancePenalty(LevelSolveResult r, LevelBandSpec band)
        {
            int pen = 0;
            if (r.VehicleCount < band.MinVehicles) pen -= (band.MinVehicles - r.VehicleCount) * 10;
            if (r.VehicleCount > band.MaxVehicles) pen -= (r.VehicleCount - band.MaxVehicles) * 10;
            if (r.DependencyDepth < band.MinDepth) pen -= (band.MinDepth - r.DependencyDepth) * 15;
            if (r.DependencyDepth > band.MaxDepth) pen -= (r.DependencyDepth - band.MaxDepth) * 15;
            if (r.InitialFreeMoves < band.MinFreeMoves) pen -= (band.MinFreeMoves - r.InitialFreeMoves) * 20;
            if (r.InitialFreeMoves > band.MaxFreeMoves) pen -= (r.InitialFreeMoves - band.MaxFreeMoves) * 8;
            return pen;
        }

        private static void RenumberIds(LevelData level)
        {
            for (int i = 0; i < level.vehicles.Count; i++)
            {
                level.vehicles[i].id = i;
            }
        }
    }
}
