using System;
using System.Collections.Generic;
using System.IO;
using JamOut.Core;
using JamOut.Grid;
using JamOut.Levels;
using UnityEngine;

internal static class Program
{
    private static int Main(string[] args)
    {
        RunUnitTests();

        if (args.Length >= 2 && args[0] == "--generate-levels")
        {
            string outDir = args[1];
            int count = args.Length >= 3 ? int.Parse(args[2]) : 50;
            GenerateAndVerifyLevels(outDir, count);
        }
        else if (args.Length >= 2 && args[0] == "--verify-levels")
        {
            VerifyLevelsDirectory(args[1]);
        }

        return 0;
    }

    private static void RunUnitTests()
    {
        // 1. Test G7 example JSON round-trip and solvability
        const string sampleJson = @"{
          ""id"": 1, ""width"": 5, ""height"": 5, ""lives"": 3,
          ""vehicles"": [
            { ""id"": 0, ""cells"": [[1,2],[2,2]], ""dir"": ""R"", ""type"": ""car"", ""color"": 2 },
            { ""id"": 1, ""cells"": [[3,0]], ""dir"": ""U"", ""type"": ""car"", ""color"": 0 }
          ]
        }";
        LevelData parsed = LevelData.FromJson(sampleJson);
        Assert(parsed.id == 1 && parsed.width == 5 && parsed.height == 5 && parsed.vehicles.Count == 2, "JSON parse count");
        LevelSolveResult res = LevelSolver.Solve(parsed);
        Assert(res.IsSolvable, "Sample G7 level should be solvable");
        Assert(res.DependencyDepth == 1, $"Expected depth 1 for G7 example, got {res.DependencyDepth}");
        Assert(res.InitialFreeMoves == 2, $"Expected 2 initial free moves for G7 example, got {res.InitialFreeMoves}");

        // 1b. Test explicit 3-step dependency chain: Car 2 (R) blocks Car 1 (U) blocks Car 0 (R)
        var chain = new LevelData
        {
            id = 97, width = 5, height = 5, lives = 3,
            vehicles = new List<VehicleSpec>
            {
                new VehicleSpec { id = 0, cells = new List<Vector2Int>{ new Vector2Int(1,2), new Vector2Int(2,2) }, dir = "R", type = "car", color = 2 },
                new VehicleSpec { id = 1, cells = new List<Vector2Int>{ new Vector2Int(3,1), new Vector2Int(3,2) }, dir = "U", type = "car", color = 0 },
                new VehicleSpec { id = 2, cells = new List<Vector2Int>{ new Vector2Int(2,4), new Vector2Int(3,4) }, dir = "R", type = "car", color = 1 }
            }
        };
        LevelSolveResult chainRes = LevelSolver.Solve(chain);
        Assert(chainRes.IsSolvable, "3-car chain must be solvable");
        Assert(chainRes.DependencyDepth == 3, $"Expected depth 3, got {chainRes.DependencyDepth}");
        Assert(chainRes.InitialFreeMoves == 1, $"Expected 1 initial free move, got {chainRes.InitialFreeMoves}");
        Assert(chainRes.SolutionOrder.Count == 3 && chainRes.SolutionOrder[0] == 2 && chainRes.SolutionOrder[1] == 1 && chainRes.SolutionOrder[2] == 0,
            "3-car chain solution order must be [2, 1, 0]");

        // 2. Test cycle detection (unsolvable 2-car deadlock / 4-car cycle)
        var cyclic = new LevelData
        {
            id = 99, width = 4, height = 4, lives = 3,
            vehicles = new List<VehicleSpec>
            {
                new VehicleSpec { id = 0, cells = new List<Vector2Int>{ new Vector2Int(1,2) }, dir = "R", type = "car", color = 0 },
                new VehicleSpec { id = 1, cells = new List<Vector2Int>{ new Vector2Int(2,2) }, dir = "D", type = "car", color = 1 },
                new VehicleSpec { id = 2, cells = new List<Vector2Int>{ new Vector2Int(2,1) }, dir = "L", type = "car", color = 2 },
                new VehicleSpec { id = 3, cells = new List<Vector2Int>{ new Vector2Int(1,1) }, dir = "U", type = "car", color = 3 },
            }
        };
        LevelSolveResult cyclicRes = LevelSolver.Solve(cyclic);
        Assert(!cyclicRes.IsSolvable && cyclicRes.RemainingCyclicIds.Count == 4, "4-car pinwheel must be detected as unsolvable");

        // 3. Test cow static blocker blocks a vehicle pointed at it
        var blockedByCow = new LevelData
        {
            id = 98, width = 4, height = 4, lives = 3,
            vehicles = new List<VehicleSpec>
            {
                new VehicleSpec { id = 0, cells = new List<Vector2Int>{ new Vector2Int(0,1) }, dir = "R", type = "car", color = 0 },
                new VehicleSpec { id = 1, cells = new List<Vector2Int>{ new Vector2Int(3,1) }, dir = "NONE", type = "cow", color = 0 }
            }
        };
        LevelSolveResult cowRes = LevelSolver.Solve(blockedByCow);
        Assert(!cowRes.IsSolvable, "Car pointing into static cow blocker must be unsolvable");

        // 4. Test JSON serialize -> parse round-trip preserves exact fields
        string roundTripJson = parsed.ToJson();
        LevelData reparsed = LevelData.FromJson(roundTripJson);
        Assert(reparsed.vehicles.Count == 2 && reparsed.vehicles[0].cells.Count == 2 && reparsed.vehicles[0].dir == "R", "Round-trip JSON");

        // 5. Test ServiceLocator registration and lookup
        ServiceLocator.Clear();
        ServiceLocator.Register(parsed);
        Assert(ServiceLocator.Get<LevelData>() == parsed, "ServiceLocator should return registered instance");
        ServiceLocator.Clear();

        Console.WriteLine("PASS: All unit tests passed (JSON, PathChecker, Cycle detection, Static blockers, ServiceLocator).");
    }

    private static void GenerateAndVerifyLevels(string outDir, int count)
    {
        Directory.CreateDirectory(outDir);
        Console.WriteLine($"Generating {count} levels into {outDir}...");

        for (int id = 1; id <= count; id++)
        {
            LevelData level = LevelGenerator.GenerateLevel(id);
            string json = level.ToJson(true);
            string path = Path.Combine(outDir, $"level_{id:000}.json");
            File.WriteAllText(path, json + "\n");

            // Re-read from disk and verify solvability via LevelSolver
            LevelData loaded = LevelData.FromJson(File.ReadAllText(path));
            LevelSolveResult solved = LevelSolver.Solve(loaded);
            Assert(solved.IsSolvable, $"Generated level {id} failed LevelSolver verification!");
            Assert(solved.InitialFreeMoves > 0, $"Level {id} has 0 initial free moves!");

            Console.WriteLine($"  level_{id:000}.json | {loaded.width}x{loaded.height} | vehicles={solved.VehicleCount} | blockers={solved.BlockerCount} | depth={solved.DependencyDepth} | free0={solved.InitialFreeMoves} | traps={solved.TrapCount} | boss={loaded.isBoss}");
        }

        Console.WriteLine($"PASS: Generated and verified {count}/{count} solvable levels.");
    }

    private static void VerifyLevelsDirectory(string dir)
    {
        string[] files = Directory.GetFiles(dir, "level_*.json");
        Array.Sort(files, StringComparer.Ordinal);
        Assert(files.Length == 200, $"Expected 200 level files, found {files.Length}");

        int bosses = 0;
        int blockerLevels = 0;
        foreach (string file in files)
        {
            LevelData loaded = LevelData.FromJson(File.ReadAllText(file));
            LevelSolveResult solved = LevelSolver.Solve(loaded);
            Assert(solved.IsSolvable, $"Level {loaded.id} ({file}) is unsolvable!");
            Assert(solved.InitialFreeMoves > 0, $"Level {loaded.id} has 0 initial free moves!");
            if (loaded.isBoss) bosses++;
            if (solved.BlockerCount > 0) blockerLevels++;
        }
        Console.WriteLine($"PASS: Verified {files.Length}/200 level JSON files solvable (bossLevels={bosses}, levelsWithBlockers={blockerLevels}).");
    }

    private static void Assert(bool cond, string message)
    {
        if (!cond)
        {
            throw new InvalidOperationException("ASSERT FAILED: " + message);
        }
    }
}
