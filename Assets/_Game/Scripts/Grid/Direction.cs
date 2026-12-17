using System;
using UnityEngine;

namespace JamOut.Grid
{
    public enum Direction
    {
        U = 0,
        D = 1,
        L = 2,
        R = 3,
        None = 4
    }

    public static class DirectionExtensions
    {
        public static Vector2Int ToVector(this Direction dir)
        {
            switch (dir)
            {
                case Direction.U: return new Vector2Int(0, 1);
                case Direction.D: return new Vector2Int(0, -1);
                case Direction.L: return new Vector2Int(-1, 0);
                case Direction.R: return new Vector2Int(1, 0);
                default: return Vector2Int.zero;
            }
        }

        public static Vector3 ToWorldVector(this Direction dir)
        {
            Vector2Int v = dir.ToVector();
            return new Vector3(v.x, 0f, v.y);
        }

        public static float ToYawDegrees(this Direction dir)
        {
            switch (dir)
            {
                case Direction.U: return 0f;
                case Direction.R: return 90f;
                case Direction.D: return 180f;
                case Direction.L: return 270f;
                default: return 0f;
            }
        }

        public static Direction Opposite(this Direction dir)
        {
            switch (dir)
            {
                case Direction.U: return Direction.D;
                case Direction.D: return Direction.U;
                case Direction.L: return Direction.R;
                case Direction.R: return Direction.L;
                default: return Direction.None;
            }
        }

        public static string ToShortString(this Direction dir)
        {
            switch (dir)
            {
                case Direction.U: return "U";
                case Direction.D: return "D";
                case Direction.L: return "L";
                case Direction.R: return "R";
                default: return "NONE";
            }
        }

        public static Direction Parse(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return Direction.None;
            }

            switch (raw.Trim().ToUpperInvariant())
            {
                case "U":
                case "UP":
                    return Direction.U;
                case "D":
                case "DOWN":
                    return Direction.D;
                case "L":
                case "LEFT":
                    return Direction.L;
                case "R":
                case "RIGHT":
                    return Direction.R;
                case "NONE":
                case "N":
                    return Direction.None;
                default:
                    throw new ArgumentException($"Unknown direction: '{raw}'");
            }
        }
    }
}
