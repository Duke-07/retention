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
                _sharedLitMaterial.SetFloat("_Smoothness", 0.25f);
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
            Color shadowCol = new Color(0.08f, 0.10f, 0.14f, 0.28f);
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

        public static Color ResolveVehicleColor(string type, int colorIndex, SkinSetDefinition skin, bool useIndianTheme)
        {
            if (string.Equals(type, "cow", System.StringComparison.OrdinalIgnoreCase))
            {
                return useIndianTheme
                    ? new Color(0.95f, 0.92f, 0.85f, 1f) // Cream/white street cow
                    : new Color(0.45f, 0.48f, 0.54f, 1f); // Neutral stone bollard/blocker
            }

            Color[] palette = Constants.VehiclePalette;
            Color baseColor = palette[Mathf.Abs(colorIndex) % palette.Length];

            if (useIndianTheme)
            {
                if (string.Equals(type, "car", System.StringComparison.OrdinalIgnoreCase) && colorIndex % 3 == 0)
                {
                    baseColor = new Color(0.12f, 0.68f, 0.34f, 1f);
                }
                else if (string.Equals(type, "bus", System.StringComparison.OrdinalIgnoreCase))
                {
                    baseColor = new Color(0.88f, 0.24f, 0.20f, 1f);
                }
                else if (string.Equals(type, "truck", System.StringComparison.OrdinalIgnoreCase))
                {
                    baseColor = new Color(0.94f, 0.54f, 0.12f, 1f);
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
