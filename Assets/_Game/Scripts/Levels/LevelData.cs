using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using JamOut.Grid;
using UnityEngine;

namespace JamOut.Levels
{
    [Serializable]
    public sealed class VehicleSpec
    {
        public int id;
        public List<Vector2Int> cells = new List<Vector2Int>();
        public string dir = "R";
        public string type = "car";
        public int color;

        public Direction GetDirection() => DirectionExtensions.Parse(dir);

        public bool IsBlocker => GetDirection() == Direction.None ||
                                 string.Equals(type, "cow", StringComparison.OrdinalIgnoreCase);

        public VehicleSpec Clone()
        {
            return new VehicleSpec
            {
                id = id,
                cells = new List<Vector2Int>(cells),
                dir = dir,
                type = type,
                color = color
            };
        }
    }

    [Serializable]
    public sealed class LevelData
    {
        public int id = 1;
        public int width = 5;
        public int height = 5;
        public int lives = 3;
        public bool isBoss;
        public List<VehicleSpec> vehicles = new List<VehicleSpec>();

        public GridModel ToGridModel()
        {
            var grid = new GridModel(width, height);
            foreach (VehicleSpec v in vehicles)
            {
                grid.AddVehicle(new GridVehicleState(
                    v.id,
                    v.cells.ToArray(),
                    v.GetDirection(),
                    v.type,
                    v.color));
            }
            return grid;
        }

        public LevelData Clone()
        {
            var copy = new LevelData
            {
                id = id,
                width = width,
                height = height,
                lives = lives,
                isBoss = isBoss
            };
            foreach (VehicleSpec v in vehicles)
            {
                copy.vehicles.Add(v.Clone());
            }
            return copy;
        }

        public string ToJson(bool pretty = true)
        {
            var sb = new StringBuilder();
            string nl = pretty ? "\n" : "";
            string ind1 = pretty ? "  " : "";
            string ind2 = pretty ? "    " : "";
            string sp = pretty ? " " : "";

            sb.Append('{').Append(nl);
            sb.Append(ind1).Append("\"id\":").Append(sp).Append(id).Append(',').Append(nl);
            sb.Append(ind1).Append("\"width\":").Append(sp).Append(width).Append(',').Append(nl);
            sb.Append(ind1).Append("\"height\":").Append(sp).Append(height).Append(',').Append(nl);
            sb.Append(ind1).Append("\"lives\":").Append(sp).Append(lives).Append(',').Append(nl);
            if (isBoss)
            {
                sb.Append(ind1).Append("\"isBoss\":").Append(sp).Append("true,").Append(nl);
            }
            sb.Append(ind1).Append("\"vehicles\":").Append(sp).Append('[').Append(nl);

            for (int i = 0; i < vehicles.Count; i++)
            {
                VehicleSpec v = vehicles[i];
                sb.Append(ind2).Append('{').Append(sp);
                sb.Append("\"id\":").Append(sp).Append(v.id).Append(',').Append(sp);
                sb.Append("\"cells\":").Append(sp).Append('[');
                for (int c = 0; c < v.cells.Count; c++)
                {
                    if (c > 0) sb.Append(',');
                    sb.Append('[').Append(v.cells[c].x).Append(',').Append(v.cells[c].y).Append(']');
                }
                sb.Append("],").Append(sp);
                sb.Append("\"dir\":").Append(sp).Append('"').Append(EscapeJson(v.dir)).Append("\",").Append(sp);
                sb.Append("\"type\":").Append(sp).Append('"').Append(EscapeJson(v.type)).Append("\",").Append(sp);
                sb.Append("\"color\":").Append(sp).Append(v.color);
                sb.Append(sp).Append('}');
                if (i < vehicles.Count - 1) sb.Append(',');
                sb.Append(nl);
            }

            sb.Append(ind1).Append(']').Append(nl);
            sb.Append('}');
            return sb.ToString();
        }

        private static string EscapeJson(string s)
        {
            return string.IsNullOrEmpty(s) ? string.Empty : s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        public static LevelData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("Level JSON cannot be empty.");
            }

            var parser = new MiniJsonParser(json);
            var root = parser.ParseValue() as Dictionary<string, object>;
            if (root == null)
            {
                throw new FormatException("Level JSON root must be an object.");
            }

            var level = new LevelData
            {
                id = GetInt(root, "id", 1),
                width = GetInt(root, "width", 5),
                height = GetInt(root, "height", 5),
                lives = GetInt(root, "lives", 3),
                isBoss = GetBool(root, "isBoss", false)
            };

            if (root.TryGetValue("vehicles", out object vehiclesObj) && vehiclesObj is List<object> list)
            {
                foreach (object item in list)
                {
                    if (!(item is Dictionary<string, object> dict))
                    {
                        continue;
                    }

                    var v = new VehicleSpec
                    {
                        id = GetInt(dict, "id", level.vehicles.Count),
                        dir = GetString(dict, "dir", "R"),
                        type = GetString(dict, "type", "car"),
                        color = GetInt(dict, "color", 0)
                    };

                    if (dict.TryGetValue("cells", out object cellsObj) && cellsObj is List<object> cellList)
                    {
                        foreach (object cellObj in cellList)
                        {
                            if (cellObj is List<object> pair && pair.Count >= 2)
                            {
                                int x = Convert.ToInt32(pair[0], CultureInfo.InvariantCulture);
                                int y = Convert.ToInt32(pair[1], CultureInfo.InvariantCulture);
                                v.cells.Add(new Vector2Int(x, y));
                            }
                        }
                    }

                    level.vehicles.Add(v);
                }
            }

            return level;
        }

        private static int GetInt(Dictionary<string, object> d, string key, int fallback)
        {
            return d.TryGetValue(key, out object val) && val != null
                ? Convert.ToInt32(val, CultureInfo.InvariantCulture)
                : fallback;
        }

        private static bool GetBool(Dictionary<string, object> d, string key, bool fallback)
        {
            return d.TryGetValue(key, out object val) && val is bool b ? b : fallback;
        }

        private static string GetString(Dictionary<string, object> d, string key, string fallback)
        {
            return d.TryGetValue(key, out object val) && val != null ? val.ToString() : fallback;
        }

        private sealed class MiniJsonParser
        {
            private readonly string _s;
            private int _pos;

            public MiniJsonParser(string s)
            {
                _s = s;
            }

            public object ParseValue()
            {
                SkipWhitespace();
                if (_pos >= _s.Length) throw new FormatException("Unexpected end of JSON.");
                char ch = _s[_pos];
                switch (ch)
                {
                    case '{': return ParseObject();
                    case '[': return ParseArray();
                    case '"': return ParseString();
                    case 't': ConsumeLiteral("true"); return true;
                    case 'f': ConsumeLiteral("false"); return false;
                    case 'n': ConsumeLiteral("null"); return null;
                    default:
                        if (ch == '-' || char.IsDigit(ch)) return ParseNumber();
                        throw new FormatException($"Unexpected char '{ch}' at index {_pos}.");
                }
            }

            private Dictionary<string, object> ParseObject()
            {
                var obj = new Dictionary<string, object>();
                _pos++; // '{'
                SkipWhitespace();
                if (_pos < _s.Length && _s[_pos] == '}')
                {
                    _pos++;
                    return obj;
                }

                while (true)
                {
                    SkipWhitespace();
                    string key = ParseString();
                    SkipWhitespace();
                    Expect(':');
                    object val = ParseValue();
                    obj[key] = val;
                    SkipWhitespace();
                    if (_pos < _s.Length && _s[_pos] == ',')
                    {
                        _pos++;
                        continue;
                    }
                    Expect('}');
                    return obj;
                }
            }

            private List<object> ParseArray()
            {
                var arr = new List<object>();
                _pos++; // '['
                SkipWhitespace();
                if (_pos < _s.Length && _s[_pos] == ']')
                {
                    _pos++;
                    return arr;
                }

                while (true)
                {
                    arr.Add(ParseValue());
                    SkipWhitespace();
                    if (_pos < _s.Length && _s[_pos] == ',')
                    {
                        _pos++;
                        continue;
                    }
                    Expect(']');
                    return arr;
                }
            }

            private string ParseString()
            {
                Expect('"');
                var sb = new StringBuilder();
                while (_pos < _s.Length)
                {
                    char c = _s[_pos++];
                    if (c == '"') return sb.ToString();
                    if (c == '\\')
                    {
                        if (_pos >= _s.Length) throw new FormatException("Unterminated escape.");
                        char esc = _s[_pos++];
                        switch (esc)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                string hex = _s.Substring(_pos, 4);
                                sb.Append((char)Convert.ToInt32(hex, 16));
                                _pos += 4;
                                break;
                            default:
                                sb.Append(esc);
                                break;
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                throw new FormatException("Unterminated JSON string.");
            }

            private object ParseNumber()
            {
                int start = _pos;
                if (_s[_pos] == '-') _pos++;
                while (_pos < _s.Length && char.IsDigit(_s[_pos])) _pos++;
                bool isFloat = false;
                if (_pos < _s.Length && _s[_pos] == '.')
                {
                    isFloat = true;
                    _pos++;
                    while (_pos < _s.Length && char.IsDigit(_s[_pos])) _pos++;
                }
                if (_pos < _s.Length && (_s[_pos] == 'e' || _s[_pos] == 'E'))
                {
                    isFloat = true;
                    _pos++;
                    if (_pos < _s.Length && (_s[_pos] == '+' || _s[_pos] == '-')) _pos++;
                    while (_pos < _s.Length && char.IsDigit(_s[_pos])) _pos++;
                }
                string slice = _s.Substring(start, _pos - start);
                return isFloat
                    ? (object)double.Parse(slice, CultureInfo.InvariantCulture)
                    : long.Parse(slice, CultureInfo.InvariantCulture);
            }

            private void ConsumeLiteral(string lit)
            {
                if (_s.IndexOf(lit, _pos, StringComparison.Ordinal) != _pos)
                {
                    throw new FormatException($"Expected '{lit}' at index {_pos}.");
                }
                _pos += lit.Length;
            }

            private void Expect(char c)
            {
                if (_pos >= _s.Length || _s[_pos] != c)
                {
                    throw new FormatException($"Expected '{c}' at index {_pos}.");
                }
                _pos++;
            }

            private void SkipWhitespace()
            {
                while (_pos < _s.Length && char.IsWhiteSpace(_s[_pos])) _pos++;
            }
        }
    }
}
