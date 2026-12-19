using System;
using System.Collections.Generic;
using UnityEngine;

namespace JamOut.UI
{
    public enum UiIconKind
    {
        StarFilled,
        StarOutline,
        Clock,
        Moves,
        Coin,
        Gear,
        Pause,
        Play,
        Undo,
        Hint,
        Retry,
        Cars,
        Home,
        Lock,
        Sound,
        Music,
        Trophy,
        BackArrow
    }

    public static class ProceduralUiArt
    {
        private static Sprite _roundedPanelSprite;
        private static Sprite _glossyCardSprite;
        private static Sprite _circleSprite;
        private static Sprite _softGlowSprite;
        private static Sprite _verticalGradientSprite;
        private static readonly Dictionary<UiIconKind, Sprite> IconCache = new Dictionary<UiIconKind, Sprite>();
        private static readonly Dictionary<int, Sprite> AvatarCache = new Dictionary<int, Sprite>();

        public static Sprite GetRoundedBoxSprite()
        {
            if (_roundedPanelSprite != null) return _roundedPanelSprite;

            const int size = 96;
            const float radius = 22f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "UI_Rounded9Slice",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = RoundedRectSdf(x + 0.5f, y + 0.5f, size, size, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _roundedPanelSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(26f, 26f, 26f, 26f));
            return _roundedPanelSprite;
        }

        public static Sprite GetGlossyCardSprite()
        {
            if (_glossyCardSprite != null) return _glossyCardSprite;

            const int size = 96;
            const float radius = 22f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "UI_Glossy9Slice",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size; // 0 bottom -> 1 top
                // Subtle vertical toy shading: brighter top sheen, soft depth bottom
                float shade = ny > 0.52f
                    ? Mathf.Lerp(0.95f, 1.00f, (ny - 0.52f) / 0.48f)
                    : Mathf.Lerp(0.84f, 0.94f, ny / 0.52f);

                for (int x = 0; x < size; x++)
                {
                    float d = RoundedRectSdf(x + 0.5f, y + 0.5f, size, size, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    // Crisp bright rim near inner top edge
                    float topRim = (ny > 0.85f && d < -1.5f && d > -4.5f) ? 0.08f : 0f;
                    byte c = (byte)(Mathf.Clamp01(shade + topRim) * 255f);
                    pixels[y * size + x] = new Color32(c, c, c, (byte)(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _glossyCardSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(26f, 26f, 26f, 26f));
            return _glossyCardSprite;
        }

        public static Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;

            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "UI_Circle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            float r = half - 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dy = (y + 0.5f) - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    float ny = (y + 0.5f) / size;
                    byte shade = (byte)(Mathf.Lerp(0.88f, 1.0f, ny) * 255f);
                    pixels[y * size + x] = new Color32(shade, shade, shade, (byte)(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _circleSprite;
        }

        public static Sprite GetSoftGlowSprite()
        {
            if (_softGlowSprite != null) return _softGlowSprite;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "UI_SoftGlow",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = ((x + 0.5f) - half) / half;
                    float dy = ((y + 0.5f) - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float falloff = Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(falloff * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _softGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _softGlowSprite;
        }

        public static Sprite GetVerticalGradientSprite()
        {
            if (_verticalGradientSprite != null) return _verticalGradientSprite;

            const int h = 128;
            var tex = new Texture2D(2, h, TextureFormat.RGBA32, false)
            {
                name = "UI_VertGrad",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[2 * h];
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                byte lum = (byte)(Mathf.Lerp(0.55f, 1.00f, t) * 255f);
                var c = new Color32(lum, lum, lum, 255);
                pixels[y * 2] = c;
                pixels[y * 2 + 1] = c;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _verticalGradientSprite = Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), 100f);
            return _verticalGradientSprite;
        }

        public static Sprite GetIconSprite(UiIconKind kind)
        {
            if (IconCache.TryGetValue(kind, out Sprite cached) && cached != null)
            {
                return cached;
            }

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"UI_Icon_{kind}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = ((x + 0.5f) / size) * 2f - 1f;
                    float v = ((y + 0.5f) / size) * 2f - 1f;
                    float a = SampleIconAlpha(kind, u, v);
                    byte ab = (byte)(Mathf.Clamp01(a) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, ab);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            IconCache[kind] = sp;
            return sp;
        }

        public static Sprite GetAvatarSprite(int avatarId)
        {
            int id = Mathf.Abs(avatarId) % 6;
            if (AvatarCache.TryGetValue(id, out Sprite cached) && cached != null)
            {
                return cached;
            }

            UiIconKind icon = id == 0 ? UiIconKind.Cars
                            : id == 1 ? UiIconKind.StarFilled
                            : id == 2 ? UiIconKind.Trophy
                            : id == 3 ? UiIconKind.Play
                            : id == 4 ? UiIconKind.Hint
                            : UiIconKind.Coin;

            const int size = 72;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"UI_Avatar_{id}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] bgColors =
            {
                new Color(0.11f, 0.56f, 1.00f, 1f),
                new Color(1.00f, 0.34f, 0.52f, 1f),
                new Color(0.56f, 0.25f, 0.96f, 1f),
                new Color(0.16f, 0.86f, 0.52f, 1f),
                new Color(1.00f, 0.52f, 0.12f, 1f),
                new Color(0.18f, 0.82f, 0.96f, 1f)
            };

            Color bg = bgColors[id];
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = ((x + 0.5f) / size) * 2f - 1f;
                    float v = ((y + 0.5f) / size) * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float circleA = Mathf.Clamp01((0.96f - r) * 24f);
                    float glyphA = SampleIconAlpha(icon, u * 1.42f, v * 1.42f);
                    float rim = r > 0.84f && r < 0.96f ? 1f : 0f;

                    Color col = Color.Lerp(bg, Color.white, Mathf.Clamp01(glyphA + rim));
                    col.a = circleA;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            AvatarCache[id] = sp;
            return sp;
        }

        private static float RoundedRectSdf(float px, float py, float w, float h, float r)
        {
            float hx = w * 0.5f - r;
            float hy = h * 0.5f - r;
            float dx = Mathf.Abs(px - w * 0.5f) - hx;
            float dy = Mathf.Abs(py - h * 0.5f) - hy;
            float outDist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
            float inDist = Mathf.Min(Mathf.Max(dx, dy), 0f);
            return outDist + inDist - r;
        }

        private static float SampleIconAlpha(UiIconKind kind, float u, float v)
        {
            const float pxScale = 22f;
            float d = 1f;

            switch (kind)
            {
                case UiIconKind.StarFilled:
                    d = StarSdf(u, v, 0.82f, 0.38f);
                    return Mathf.Clamp01(0.5f - d * pxScale);

                case UiIconKind.StarOutline:
                    d = StarSdf(u, v, 0.82f, 0.38f);
                    return Mathf.Clamp01(0.5f - (Mathf.Abs(d + 0.06f) - 0.07f) * pxScale);

                case UiIconKind.Clock:
                {
                    float ring = Mathf.Abs(Mathf.Sqrt(u * u + v * v) - 0.62f) - 0.11f;
                    float knob = BoxSdf(u, v - 0.78f, 0.18f, 0.09f);
                    float handV = BoxSdf(u, v - 0.16f, 0.07f, 0.24f);
                    float handH = BoxSdf(u - 0.13f, v, 0.20f, 0.07f);
                    d = Mathf.Min(Mathf.Min(ring, knob), Mathf.Min(handV, handH));
                    return Mathf.Clamp01(0.5f - d * pxScale);
                }

                case UiIconKind.Moves:
                {
                    float a1 = ArrowRightSdf(u - 0.05f, v - 0.25f, 0.62f, 0.20f);
                    float a2 = ArrowRightSdf(-u - 0.05f, v + 0.25f, 0.62f, 0.20f);
                    d = Mathf.Min(a1, a2);
                    return Mathf.Clamp01(0.5f - d * pxScale);
                }

                case UiIconKind.Coin:
                {
                    float rad = Mathf.Sqrt(u * u + v * v);
                    float outer = rad - 0.76f;
                    float innerHole = Mathf.Abs(rad - 0.50f) - 0.07f;
                    float centerBar = BoxSdf(u, v, 0.12f, 0.32f);
                    float visible = outer < 0f && !(innerHole < 0f && centerBar > 0f) ? -0.1f : 0.1f;
                    return Mathf.Clamp01(0.5f - Mathf.Max(outer, -Mathf.Min(-innerHole, centerBar)) * pxScale) * (visible < 0f ? 1f : Mathf.Clamp01(0.5f - outer * pxScale));
                }

                case UiIconKind.Gear:
                {
                    float rad = Mathf.Sqrt(u * u + v * v);
                    float ang = Mathf.Atan2(v, u);
                    float teeth = 0.62f + 0.14f * Mathf.Clamp(Mathf.Cos(ang * 8f) * 2.2f, -1f, 1f);
                    float outer = rad - teeth;
                    float hole = 0.25f - rad;
                    d = Mathf.Max(outer, hole);
                    return Mathf.Clamp01(0.5f - d * pxScale);
                }

                case UiIconKind.Pause:
                {
                    float left = BoxSdf(u + 0.24f, v, 0.14f, 0.56f) - 0.05f;
                    float right = BoxSdf(u - 0.24f, v, 0.14f, 0.56f) - 0.05f;
                    d = Mathf.Min(left, right);
                    return Mathf.Clamp01(0.5f - d * pxScale);
                }

                case UiIconKind.Play:
                {
                    d = TriangleRightSdf(u - 0.08f, v, 0.62f);
                    return Mathf.Clamp01(0.5f - d * pxScale);
                }

                case UiIconKind.Undo:
                {
                    float rad = Mathf.Sqrt(u * u + v * v);
                    float arc = Mathf.Max(Mathf.Abs(rad - 0.48f) - 0.11f, (u < 0f && v < 0f) ? 0.5f : -1f);
                    float tip = TriangleRightSdf(-u + 0.14f, v - 0.46f, 0.26f);
                    d = Mathf.Min(arc, tip);
                    return Mathf.Clamp01(0.5f - d * pxScale);
                }

                case UiIconKind.Hint:
                {
                    float bulb = Mathf.Sqrt(u * u + (v - 0.16f) * (v - 0.16f)) - 0.46f;
                    float baseNeck = BoxSdf(u, v + 0.34f, 0.22f, 0.22f);
                    float screw = BoxSdf(u, v + 0.62f, 0.16f, 0.08f);
                    d = Mathf.Min(Mathf.Min(bulb, baseNeck), screw);
                    return Mathf.Clamp01(0.5f - d * pxScale);
                }

                case UiIconKind.Retry:
                {
                    float rad = Mathf.Sqrt(u * u + v * v);
                    float ang = Mathf.Atan2(v, u);
                    float gap = (ang > 0.3f && ang < 1.35f) ? 0.4f : -1f;
                    float arc = Mathf.Max(Mathf.Abs(rad - 0.50f) - 0.11f, gap);
                    float tip = TriangleRightSdf(-u + 0.12f, v - 0.48f, 0.24f);
                    d = Mathf.Min(arc, tip);
                    return Mathf.Clamp01(0.5f - d * pxScale);
                }

                case UiIconKind.Cars:
                {
                    float body = BoxSdf(u, v + 0.14f, 0.68f, 0.24f) - 0.06f;
                    float roof = BoxSdf(u, v - 0.18f, 0.42f, 0.18f) - 0.06f;
                    float wL = Mathf.Sqrt((u + 0.40f) * (u + 0.40f) + (v + 0.42f) * (v + 0.42f)) - 0.16f;
                    float wR = Mathf.Sqrt((u - 0.40f) * (u - 0.40f) + (v + 0.42f) * (v + 0.42f)) - 0.16f;
                    d = Mathf.Min(Mathf.Min(body, roof), Mathf.Min(wL, wR));
                    return Mathf.Clamp01(0.5f - d * pxScale);
                }

                case UiIconKind.Home:
                {
                    float baseRect = BoxSdf(u, v + 0.26f, 0.48f, 0.36f) - 0.04f;
                    float roof = TriangleUpSdf(u, v - 0.22f, 0.72f, 0.46f);
                    float door = BoxSdf(u, v + 0.38f, 0.14f, 0.22f);
                    d = Mathf.Max(Mathf.Min(baseRect, roof), -door);
                    return Mathf.Clamp01(0.5f - d * pxScale);
                }

                case UiIconKind.Lock:
                {
                    float body = BoxSdf(u, v + 0.22f, 0.48f, 0.36f) - 0.06f;
                    float shackle = Mathf.Max(Mathf.Abs(Mathf.Sqrt(u * u + (v - 0.22f) * (v - 0.22f)) - 0.30f) - 0.09f, -v + 0.18f);
                    d = Mathf.Min(body, shackle);
                    return Mathf.Clamp01(0.5f - d * pxScale);
                }

                case UiIconKind.Sound:
                {
                    float cone = BoxSdf(u + 0.42f, v, 0.22f, 0.24f);
                    float horn = TriangleRightSdf(-u - 0.05f, v, 0.48f);
                    float r = Mathf.Sqrt((u + 0.05f) * (u + 0.05f) + v * v);
                    float wave = Mathf.Max(Mathf.Abs(r - 0.45f) - 0.06f, -u);
                    float wave2 = Mathf.Max(Mathf.Abs(r - 0.68f) - 0.06f, -u - 0.12f);
                    d = Mathf.Min(Mathf.Min(cone, horn), Mathf.Min(wave, wave2));
                    return Mathf.Clamp01(0.5f - d * pxScale);
                }

                case UiIconKind.Music:
                {
                    float nL = Mathf.Sqrt((u + 0.28f) * (u + 0.28f) + (v + 0.38f) * (v + 0.38f)) - 0.18f;
                    float nR = Mathf.Sqrt((u - 0.28f) * (u - 0.28f) + (v + 0.28f) * (v + 0.28f)) - 0.18f;
                    float sL = BoxSdf(u + 0.16f, v - 0.08f, 0.07f, 0.46f);
                    float sR = BoxSdf(u - 0.40f, v - 0.16f, 0.07f, 0.46f);
                    float bar = BoxSdf(u - 0.12f, v - 0.56f - u * 0.12f, 0.35f, 0.09f);
                    d = Mathf.Min(Mathf.Min(nL, nR), Mathf.Min(bar, Mathf.Min(sL, sR)));
                    return Mathf.Clamp01(0.5f - d * pxScale);
                }

                case UiIconKind.Trophy:
                {
                    float cup = BoxSdf(u, v - 0.24f, 0.42f, 0.36f) - 0.08f;
                    float stem = BoxSdf(u, v + 0.24f, 0.11f, 0.22f);
                    float pedestal = BoxSdf(u, v + 0.50f, 0.34f, 0.11f);
                    float hL = Mathf.Abs(Mathf.Sqrt((u + 0.46f) * (u + 0.46f) + (v - 0.26f) * (v - 0.26f)) - 0.18f) - 0.06f;
                    float hR = Mathf.Abs(Mathf.Sqrt((u - 0.46f) * (u - 0.46f) + (v - 0.26f) * (v - 0.26f)) - 0.18f) - 0.06f;
                    d = Mathf.Min(Mathf.Min(cup, stem), Mathf.Min(pedestal, Mathf.Min(hL, hR)));
                    return Mathf.Clamp01(0.5f - d * pxScale);
                }

                case UiIconKind.BackArrow:
                    d = ArrowRightSdf(-u, v, 0.68f, 0.26f);
                    return Mathf.Clamp01(0.5f - d * pxScale);
            }
            return 0f;
        }

        private static float BoxSdf(float u, float v, float halfW, float halfH)
        {
            float dx = Mathf.Abs(u) - halfW;
            float dy = Mathf.Abs(v) - halfH;
            return Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f)) + Mathf.Min(Mathf.Max(dx, dy), 0f);
        }

        private static float StarSdf(float u, float v, float rOuter, float rInner)
        {
            float ang = Mathf.Atan2(u, v);
            float sector = (2f * Mathf.PI) / 5f;
            float halfSec = sector * 0.5f;
            float a = Mathf.Abs(((ang % sector) + sector) % sector - halfSec);
            float r = Mathf.Sqrt(u * u + v * v);
            Vector2 p = new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r);
            Vector2 tip = new Vector2(0f, rOuter);
            Vector2 valley = new Vector2(Mathf.Sin(halfSec) * rInner, Mathf.Cos(halfSec) * rInner);
            Vector2 edge = valley - tip;
            float t = Mathf.Clamp01(Vector2.Dot(p - tip, edge) / Vector2.Dot(edge, edge));
            Vector2 closest = tip + edge * t;
            float dist = (p - closest).magnitude;
            float cross = edge.x * (p.y - tip.y) - edge.y * (p.x - tip.x);
            return cross > 0f ? dist : -dist;
        }

        private static float TriangleRightSdf(float u, float v, float size)
        {
            float d = Mathf.Max(-u - size * 0.5f, Mathf.Abs(v) * 0.866f + u * 0.5f - size * 0.45f);
            return d;
        }

        private static float TriangleUpSdf(float u, float v, float width, float height)
        {
            float d = Mathf.Max(-v - height * 0.35f, (Mathf.Abs(u) / width + (v + height * 0.35f) / height - 1f) * height * 0.5f);
            return d;
        }

        private static float ArrowRightSdf(float u, float v, float halfLen, float halfHead)
        {
            float shaft = BoxSdf(u + halfHead * 0.25f, v, halfLen * 0.65f, halfHead * 0.42f);
            float head = TriangleRightSdf(u - halfLen * 0.45f, v, halfHead * 1.35f);
            return Mathf.Min(shaft, head);
        }
    }
}
