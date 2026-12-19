using UnityEngine;

namespace JamOut.Vehicles
{
    public static class ProceduralWorldTextures
    {
        private static Texture2D _concreteTex;
        private static Texture2D _hexPaverTex;
        private static Texture2D _asphaltTex;
        private static Texture2D _stripedBarrierTex;
        private static Texture2D _softShadowTex;

        public static Texture2D GetConcreteTexture()
        {
            if (_concreteTex != null) return _concreteTex;

            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "World_ParkingConcrete",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = PseudoNoise(x, y);
                    float fine = PseudoNoise(x * 3, y * 3);
                    float seam = (x % 64 < 2 || y % 64 < 2) ? 0.86f : 1.0f;
                    float lum = Mathf.Clamp01((0.90f + (n - 0.5f) * 0.08f + (fine - 0.5f) * 0.05f) * seam);
                    byte b = (byte)(lum * 255f);
                    pixels[y * size + x] = new Color32(b, b, b, 255);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _concreteTex = tex;
            return _concreteTex;
        }

        public static Texture2D GetHexPaverTexture()
        {
            if (_hexPaverTex != null) return _hexPaverTex;

            // Interlocking harbor/parking cobblestone paver look (inspired by ref image 3)
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "World_HexPaver",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float row = y / 16f;
                    int rIdx = Mathf.FloorToInt(row);
                    float offX = (rIdx % 2 == 0) ? 0f : 12f;
                    float cellX = ((x + offX) % 24f) / 24f;
                    float cellY = (y % 16f) / 16f;

                    float edge = Mathf.Min(Mathf.Min(cellX, 1f - cellX), Mathf.Min(cellY, 1f - cellY));
                    float grout = Mathf.SmoothStep(0.04f, 0.14f, edge);
                    float bevel = 0.86f + cellY * 0.10f + (PseudoNoise(x, y) - 0.5f) * 0.06f;
                    float lum = Mathf.Clamp01(Mathf.Lerp(0.68f, bevel, grout));
                    byte b = (byte)(lum * 255f);
                    pixels[y * size + x] = new Color32(b, b, b, 255);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _hexPaverTex = tex;
            return _hexPaverTex;
        }

        public static Texture2D GetAsphaltTexture()
        {
            if (_asphaltTex != null) return _asphaltTex;

            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "World_Asphalt",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float grain = PseudoNoise(x * 2, y * 2);
                    float patch = PseudoNoise(x / 4, y / 4);
                    float lum = Mathf.Clamp01(0.84f + (grain - 0.5f) * 0.16f + (patch - 0.5f) * 0.08f);
                    byte b = (byte)(lum * 255f);
                    pixels[y * size + x] = new Color32(b, b, b, 255);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _asphaltTex = tex;
            return _asphaltTex;
        }

        public static Texture2D GetStripedTexture()
        {
            if (_stripedBarrierTex != null) return _stripedBarrierTex;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "World_StripedHazard",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool bright = ((x + y) / 16) % 2 == 0;
                    pixels[y * size + x] = bright
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(38, 42, 52, 255);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _stripedBarrierTex = tex;
            return _stripedBarrierTex;
        }

        public static Texture2D GetSoftShadowTexture()
        {
            if (_softShadowTex != null) return _softShadowTex;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "World_SoftShadowTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) - half) / half;
                    float dy = Mathf.Abs((y + 0.5f) - half) / half;
                    float r = Mathf.Pow(Mathf.Pow(dx, 2.8f) + Mathf.Pow(dy, 2.8f), 1f / 2.8f);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 1.65f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _softShadowTex = tex;
            return _softShadowTex;
        }

        private static float PseudoNoise(int x, int y)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263;
                n = (n ^ (n >> 13)) * 1274126177;
                n = n ^ (n >> 16);
                return (n & 0xFFFF) / 65535f;
            }
        }
    }
}
