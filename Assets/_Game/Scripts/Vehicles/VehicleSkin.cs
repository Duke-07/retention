using JamOut.Core;
using JamOut.Meta;
using UnityEngine;

namespace JamOut.Vehicles
{
    public static class VehicleSkin
    {
        private static Material _sharedLitMaterial;
        private static Material _sharedTileMaterial;
        private static Material _sharedShadowMaterial;
        private static Material _sharedParticleMaterial;

        public static Material GetSharedBodyMaterial()
        {
            if (_sharedLitMaterial != null) return _sharedLitMaterial;

            Material assetMat = Resources.Load<Material>("Materials/JamOut_BodyMat");
            if (assetMat != null)
            {
                _sharedLitMaterial = assetMat;
                if (_sharedLitMaterial.HasProperty("_Smoothness"))
                {
                    _sharedLitMaterial.SetFloat("_Smoothness", 0.68f);
                }
                return _sharedLitMaterial;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                            ?? Shader.Find("Standard");
            _sharedLitMaterial = new Material(shader)
            {
                name = "TurboJam_SharedVehicleMat",
                enableInstancing = true
            };
            if (_sharedLitMaterial.HasProperty("_Smoothness"))
            {
                _sharedLitMaterial.SetFloat("_Smoothness", 0.68f);
            }
            return _sharedLitMaterial;
        }

        public static Material GetSharedTileMaterial()
        {
            if (_sharedTileMaterial != null) return _sharedTileMaterial;

            Material baseMat = GetSharedBodyMaterial();
            _sharedTileMaterial = new Material(baseMat)
            {
                name = "TurboJam_PaverTileMat",
                enableInstancing = true
            };
            Texture2D tex = ProceduralWorldTextures.GetPaverTileTexture();
            if (_sharedTileMaterial.HasProperty("_BaseMap")) _sharedTileMaterial.SetTexture("_BaseMap", tex);
            if (_sharedTileMaterial.HasProperty("_MainTex")) _sharedTileMaterial.SetTexture("_MainTex", tex);
            if (_sharedTileMaterial.HasProperty("_Smoothness")) _sharedTileMaterial.SetFloat("_Smoothness", 0.42f);
            return _sharedTileMaterial;
        }

        public static Material GetSharedBlobShadowMaterial()
        {
            if (_sharedShadowMaterial != null) return _sharedShadowMaterial;

            // Use Particles/Unlit shader base with soft radial shadow texture so contact shadows feather cleanly
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                            ?? Shader.Find("Particles/Standard Unlit")
                            ?? Shader.Find("Sprites/Default")
                            ?? Shader.Find("Universal Render Pipeline/Unlit");
            Material template = Resources.Load<Material>("Materials/JamOut_ParticleMat");
            _sharedShadowMaterial = template != null ? new Material(template) : new Material(shader);
            _sharedShadowMaterial.name = "TurboJam_SoftShadowMat";
            Texture2D shadowTex = ProceduralWorldTextures.GetSoftShadowTexture();
            if (_sharedShadowMaterial.HasProperty("_BaseMap")) _sharedShadowMaterial.SetTexture("_BaseMap", shadowTex);
            if (_sharedShadowMaterial.HasProperty("_MainTex")) _sharedShadowMaterial.SetTexture("_MainTex", shadowTex);

            // Configure alpha blend if URP Particles shader supports _Surface
            if (_sharedShadowMaterial.HasProperty("_Surface")) _sharedShadowMaterial.SetFloat("_Surface", 1f);
            if (_sharedShadowMaterial.HasProperty("_Blend")) _sharedShadowMaterial.SetFloat("_Blend", 0f);
            _sharedShadowMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _sharedShadowMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _sharedShadowMaterial.SetInt("_ZWrite", 0);
            _sharedShadowMaterial.renderQueue = 3000;

            Color shadowCol = new Color(0.06f, 0.08f, 0.18f, 0.42f);
            if (_sharedShadowMaterial.HasProperty("_BaseColor")) _sharedShadowMaterial.SetColor("_BaseColor", shadowCol);
            if (_sharedShadowMaterial.HasProperty("_Color")) _sharedShadowMaterial.SetColor("_Color", shadowCol);
            return _sharedShadowMaterial;
        }

        public static Material GetSharedParticleMaterial()
        {
            if (_sharedParticleMaterial != null) return _sharedParticleMaterial;

            Material assetMat = Resources.Load<Material>("Materials/JamOut_ParticleMat");
            if (assetMat != null)
            {
                _sharedParticleMaterial = assetMat;
                return _sharedParticleMaterial;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                            ?? Shader.Find("Particles/Standard Unlit")
                            ?? Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Standard");
            _sharedParticleMaterial = new Material(shader)
            {
                name = "TurboJam_ParticleMat"
            };
            return _sharedParticleMaterial;
        }

        public static void ApplyColor(Renderer renderer, Color color, MaterialPropertyBlock mpb = null)
        {
            if (renderer == null) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", color);
            mpb.SetColor("_Color", color);
            renderer.SetPropertyBlock(mpb);
        }

        public static Color ResolveVehicleColor(string type, int colorIndex, SkinSetDefinition skin, bool useIndianTheme)
        {
            if (string.Equals(type, "cow", System.StringComparison.OrdinalIgnoreCase))
            {
                return useIndianTheme
                    ? new Color(1.00f, 0.96f, 0.88f, 1f)
                    : new Color(1.00f, 0.46f, 0.12f, 1f);
            }

            Color[] palette = Constants.VehiclePalette;
            Color baseColor = palette[Mathf.Abs(colorIndex) % palette.Length];

            if (useIndianTheme)
            {
                if (string.Equals(type, "car", System.StringComparison.OrdinalIgnoreCase) && colorIndex % 3 == 0)
                {
                    baseColor = new Color(0.14f, 0.82f, 0.42f, 1f);
                }
                else if (string.Equals(type, "bus", System.StringComparison.OrdinalIgnoreCase))
                {
                    baseColor = new Color(1.00f, 0.28f, 0.34f, 1f);
                }
                else if (string.Equals(type, "truck", System.StringComparison.OrdinalIgnoreCase))
                {
                    baseColor = new Color(1.00f, 0.56f, 0.12f, 1f);
                }
            }

            if (skin != null)
            {
                baseColor *= skin.tintMultiplier;
                baseColor.r = Mathf.Clamp01(baseColor.r);
                baseColor.g = Mathf.Clamp01(baseColor.g);
                baseColor.b = Mathf.Clamp01(baseColor.b);
                baseColor.a = 1f;
            }
            return baseColor;
        }
    }
}
