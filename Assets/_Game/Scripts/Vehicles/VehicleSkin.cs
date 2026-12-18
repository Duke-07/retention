using JamOut.Core;
using JamOut.Meta;
using UnityEngine;

namespace JamOut.Vehicles
{
    public static class VehicleSkin
    {
        private static Material _sharedLitMaterial;
        private static Material _sharedShadowMaterial;
        private static Material _sharedParticleMaterial;

        public static Material GetSharedBodyMaterial()
        {
            if (_sharedLitMaterial != null) return _sharedLitMaterial;

            Material assetMat = Resources.Load<Material>("Materials/JamOut_BodyMat");
            if (assetMat != null)
            {
                _sharedLitMaterial = assetMat;
                return _sharedLitMaterial;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                            ?? Shader.Find("Standard");
            _sharedLitMaterial = new Material(shader)
            {
                name = "JamOut_SharedVehicleMat",
                enableInstancing = true
            };
            if (_sharedLitMaterial.HasProperty("_Smoothness"))
            {
                _sharedLitMaterial.SetFloat("_Smoothness", 0.58f);
            }
            return _sharedLitMaterial;
        }

        public static Material GetSharedBlobShadowMaterial()
        {
            if (_sharedShadowMaterial != null) return _sharedShadowMaterial;

            Material assetMat = Resources.Load<Material>("Materials/JamOut_ShadowMat");
            if (assetMat != null)
            {
                _sharedShadowMaterial = assetMat;
                return _sharedShadowMaterial;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Unlit/Color")
                            ?? Shader.Find("Standard");
            _sharedShadowMaterial = new Material(shader)
            {
                name = "JamOut_BlobShadowMat",
                enableInstancing = true
            };
            Color shadowCol = new Color(0.08f, 0.12f, 0.22f, 0.30f);
            if (_sharedShadowMaterial.HasProperty("_BaseColor"))
            {
                _sharedShadowMaterial.SetColor("_BaseColor", shadowCol);
            }
            if (_sharedShadowMaterial.HasProperty("_Color"))
            {
                _sharedShadowMaterial.SetColor("_Color", shadowCol);
            }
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
                name = "JamOut_ParticleMat"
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
                    ? new Color(1.00f, 0.96f, 0.88f, 1f) // Cream street cow
                    : new Color(1.00f, 0.46f, 0.12f, 1f); // Bright toy traffic cone orange
            }

            Color[] palette = Constants.VehiclePalette;
            Color baseColor = palette[Mathf.Abs(colorIndex) % palette.Length];

            if (useIndianTheme)
            {
                if (string.Equals(type, "car", System.StringComparison.OrdinalIgnoreCase) && colorIndex % 3 == 0)
                {
                    baseColor = new Color(0.14f, 0.78f, 0.36f, 1f); // Bright auto-rickshaw green
                }
                else if (string.Equals(type, "bus", System.StringComparison.OrdinalIgnoreCase))
                {
                    baseColor = new Color(0.98f, 0.24f, 0.24f, 1f); // Vivid red city bus
                }
                else if (string.Equals(type, "truck", System.StringComparison.OrdinalIgnoreCase))
                {
                    baseColor = new Color(1.00f, 0.58f, 0.10f, 1f); // Bright saffron/gold truck
                }
            }

            if (skin != null)
            {
                baseColor *= skin.tintMultiplier;
                baseColor.a = 1f;
            }
            return baseColor;
        }
    }
}
