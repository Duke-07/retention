using System;
using UnityEngine;

namespace JamOut.Levels
{
    public enum DifficultyTier
    {
        Easy = 0,
        Medium = 1,
        Hard = 2,
        Expert = 3
    }

    public enum WorldTheme
    {
        SunnySuburbs = 0,
        CandyHarbor = 1,
        TwilightCity = 2,
        RoyalGrandPrix = 3
    }

    public readonly struct LevelBalanceInfo
    {
        public readonly DifficultyTier Tier;
        public readonly WorldTheme World;
        public readonly string WorldName;
        public readonly string DifficultyLabel;
        public readonly int MinRequiredMoves;
        public readonly int MaxMoves;
        public readonly float TimeLimitSeconds;

        public LevelBalanceInfo(
            DifficultyTier tier,
            WorldTheme world,
            string worldName,
            string difficultyLabel,
            int minRequiredMoves,
            int maxMoves,
            float timeLimitSeconds)
        {
            Tier = tier;
            World = world;
            WorldName = worldName;
            DifficultyLabel = difficultyLabel;
            MinRequiredMoves = minRequiredMoves;
            MaxMoves = maxMoves;
            TimeLimitSeconds = timeLimitSeconds;
        }

        public int ComputeStars(int movesUsed, float elapsedSeconds)
        {
            int threeStarExtra = Tier == DifficultyTier.Easy ? 1 : (Tier == DifficultyTier.Medium ? 1 : 0);
            float threeStarTimeBudget = TimeLimitSeconds * 0.62f;
            if (movesUsed <= MinRequiredMoves + threeStarExtra && elapsedSeconds <= threeStarTimeBudget)
            {
                return 3;
            }

            int twoStarExtra = Mathf.Max(2, (MaxMoves - MinRequiredMoves) / 2);
            float twoStarTimeBudget = TimeLimitSeconds * 0.82f;
            if (movesUsed <= MinRequiredMoves + twoStarExtra && elapsedSeconds <= twoStarTimeBudget)
            {
                return 2;
            }

            return 1;
        }
    }

    public static class LevelDifficulty
    {
        public static WorldTheme GetWorldForLevel(int levelId)
        {
            if (levelId <= 40) return WorldTheme.SunnySuburbs;
            if (levelId <= 90) return WorldTheme.CandyHarbor;
            if (levelId <= 145) return WorldTheme.TwilightCity;
            return WorldTheme.RoyalGrandPrix;
        }

        public static string GetWorldName(WorldTheme world)
        {
            switch (world)
            {
                case WorldTheme.SunnySuburbs: return "Sunny Suburbs";
                case WorldTheme.CandyHarbor: return "Candy Harbor";
                case WorldTheme.TwilightCity: return "Twilight City";
                default: return "Royal Grand Prix";
            }
        }

        public static DifficultyTier GetDifficultyTier(int levelId, bool isBoss)
        {
            WorldTheme world = GetWorldForLevel(levelId);
            switch (world)
            {
                case WorldTheme.SunnySuburbs:
                    return isBoss ? DifficultyTier.Medium : DifficultyTier.Easy;
                case WorldTheme.CandyHarbor:
                    return isBoss ? DifficultyTier.Hard : DifficultyTier.Medium;
                case WorldTheme.TwilightCity:
                    return isBoss ? DifficultyTier.Expert : DifficultyTier.Hard;
                default:
                    return DifficultyTier.Expert;
            }
        }

        public static string GetDifficultyLabel(DifficultyTier tier)
        {
            switch (tier)
            {
                case DifficultyTier.Easy: return "EASY";
                case DifficultyTier.Medium: return "MEDIUM";
                case DifficultyTier.Hard: return "HARD";
                default: return "EXPERT";
            }
        }

        public static LevelBalanceInfo Calculate(LevelData level, LevelSolveResult solveResult)
        {
            int levelId = level != null ? level.id : 1;
            bool isBoss = level != null && level.isBoss;
            WorldTheme world = GetWorldForLevel(levelId);
            DifficultyTier tier = GetDifficultyTier(levelId, isBoss);

            int vehicles = solveResult != null && solveResult.VehicleCount > 0
                ? solveResult.VehicleCount
                : CountMovableFallback(level);
            int depth = solveResult != null ? Mathf.Max(1, solveResult.DependencyDepth) : 2;
            int traps = solveResult != null ? solveResult.TrapCount : 0;

            int extraMoves;
            float baseTime;
            float secPerVehicle;
            float secPerDepth;

            switch (tier)
            {
                case DifficultyTier.Easy:
                    extraMoves = Mathf.Max(5, Mathf.CeilToInt(vehicles * 0.60f));
                    baseTime = 32f;
                    secPerVehicle = 4.5f;
                    secPerDepth = 2.0f;
                    break;
                case DifficultyTier.Medium:
                    extraMoves = Mathf.Max(4, Mathf.CeilToInt(vehicles * 0.45f));
                    baseTime = 28f;
                    secPerVehicle = 3.6f;
                    secPerDepth = 1.8f;
                    break;
                case DifficultyTier.Hard:
                    extraMoves = Mathf.Max(3, Mathf.CeilToInt(vehicles * 0.30f));
                    baseTime = 26f;
                    secPerVehicle = 3.0f;
                    secPerDepth = 1.5f;
                    break;
                default:
                    extraMoves = Mathf.Max(2, Mathf.CeilToInt(vehicles * 0.22f));
                    baseTime = 24f;
                    secPerVehicle = 2.6f;
                    secPerDepth = 1.4f;
                    break;
            }

            if (isBoss)
            {
                baseTime += 8f;
                extraMoves += 1;
            }

            int maxMoves = Math.Max(vehicles + 1, vehicles + extraMoves);
            float timeLimit = Mathf.Round(Mathf.Clamp(baseTime + vehicles * secPerVehicle + depth * secPerDepth + traps * 1.2f, 35f, 115f));

            return new LevelBalanceInfo(
                tier,
                world,
                GetWorldName(world),
                GetDifficultyLabel(tier),
                vehicles,
                maxMoves,
                timeLimit);
        }

        private static int CountMovableFallback(LevelData level)
        {
            if (level == null || level.vehicles == null) return 3;
            int count = 0;
            for (int i = 0; i < level.vehicles.Count; i++)
            {
                if (!level.vehicles[i].IsBlocker) count++;
            }
            return Mathf.Max(1, count);
        }
    }
}
