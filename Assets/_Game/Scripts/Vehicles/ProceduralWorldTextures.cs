using UnityEngine;

namespace JamOut.Vehicles
{
    public static class ProceduralWorldTextures
    {
        private static Texture2D _paverTileTex;
        private static Texture2D _lawnTex;
        private static Texture2D _softShadowTex;

        public static Texture2D GetPaverTileTexture()
        {
            if (_paverTileTex != null) return _paverTileTex;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "World_PaverTileTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size;
                    float edge = Mathf.Min(Mathf.Min(nx, 1f - nx), Mathf.Min(ny, 1f - ny));

                    // Soft bevel highlight on top-left and gentle shaded recessed rim around borders
                    float rim = Mathf.SmoothStep(0.02f, 0.11f, edge);
                    float topLight = (nx * 0.25f + ny * 0.75f) * 0.10f;
                    float innerRing = (edge > 0.08f && edge < 0.12f) ? 0.06f : 0f;
                    float val = Mathf.Clamp01(0.84f * rim + 0.16f + topLight + innerRing);

                    byte b = (byte)(val * 255f);
                    pixels[y * size + x] = new Color32(b, b, b, 255);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _paverTileTex = tex;
            return _paverTileTex;
        }

        public static Texture2D GetLawnTexture()
        {
            if (_lawnTex != null) return _lawnTex;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "World_LawnTex",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Gentle stylized meadow checker + soft blade speckles
                    float u = x / (float)size * Mathf.PI * 4f;
                    float v = y / (float)size * Mathf.PI * 4f;
                    float wave = 0.94f + 0.06f * Mathf.Sin(u) * Mathf.Cos(v);
                    byte b = (byte)(Mathf.Clamp01(wave) * 255f);
                    pixels[y * size + x] = new Color32(b, b, b, 255);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _lawnTex = tex;
            return _lawnTex;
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
                    // Rounded-pill radial falloff for natural under-car contact shadow
                    float r = Mathf.Pow(Mathf.Pow(dx, 2.6f) + Mathf.Pow(dy, 2.6f), 1f / 2.6f);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 1.8f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _softShadowTex = tex;
            return _softShadowTex;
        }
    }
}
