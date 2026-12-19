using JamOut.Core;
using JamOut.Meta;
using UnityEngine;

namespace JamOut.Vehicles
{
    public static class VehicleSkin
    {
        private static Material _sharedLitMaterial;
        private static Material _sharedGlassMaterial;
        private static Material _sharedConcreteMaterial;
        private static Material _sharedHexPaverMaterial;
        private static Material _sharedAsphaltMaterial;
        private static Material _sharedHazardMaterial;
        private static Material _sharedShadowMaterial;
        private static Material _sharedParticleMaterial;

        public static Material GetSharedBodyMaterial()
        {
            if (_sharedLitMaterial != null) return _sharedLitMaterial;

            Material assetMat = Resources.Load<Material>("Materials/JamOut_BodyMat");
            if (assetMat != null)
            {
                _sharedLitMaterial = assetMat;
            }
            else
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                                ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                                ?? Shader.Find("Standard");
                _sharedLitMaterial = new Material(shader)
                {
                    name = "TurboJam_SharedVehicleMat",
                    enableInstancing = true
                };
            }
            // Glossy clearcoat automotive reflection sheen
            if (_sharedLitMaterial.HasProperty("_Smoothness")) _sharedLitMaterial.SetFloat("_Smoothness", 0.78f);
            if (_sharedLitMaterial.HasProperty("_Metallic")) _sharedLitMaterial.SetFloat("_Metallic", 0.16f);
            return _sharedLitMaterial;
        }

        public static Material GetSharedGlassMaterial()
        {
            if (_sharedGlassMaterial != null) return _sharedGlassMaterial;

            _sharedGlassMaterial = new Material(GetSharedBodyMaterial())
            {
                name = "TurboJam_GlassMat",
                enableInstancing = true
            };
            if (_sharedGlassMaterial.HasProperty("_Smoothness")) _sharedGlassMaterial.SetFloat("_Smoothness", 0.94f);
            if (_sharedGlassMaterial.HasProperty("_Metallic")) _sharedGlassMaterial.SetFloat("_Metallic", 0.55f);
            return _sharedGlassMaterial;
        }

        public static Material GetSharedConcreteMaterial()
        {
            if (_sharedConcreteMaterial != null) return _sharedConcreteMaterial;

            _sharedConcreteMaterial = new Material(GetSharedBodyMaterial())
            {
                name = "TurboJam_ConcreteMat",
                enableInstancing = true
            };
            Texture2D tex = ProceduralWorldTextures.GetConcreteTexture();
            ApplyTiledTexture(_sharedConcreteMaterial, tex, new Vector2(3f, 3f));
            if (_sharedConcreteMaterial.HasProperty("_Smoothness")) _sharedConcreteMaterial.SetFloat("_Smoothness", 0.22f);
            if (_sharedConcreteMaterial.HasProperty("_Metallic")) _sharedConcreteMaterial.SetFloat("_Metallic", 0.0f);
            return _sharedConcreteMaterial;
        }

        public static Material GetSharedHexPaverMaterial()
        {
            if (_sharedHexPaverMaterial != null) return _sharedHexPaverMaterial;

            _sharedHexPaverMaterial = new Material(GetSharedBodyMaterial())
            {
                name = "TurboJam_HexPaverMat",
                enableInstancing = true
            };
            Texture2D tex = ProceduralWorldTextures.GetHexPaverTexture();
            ApplyTiledTexture(_sharedHexPaverMaterial, tex, new Vector2(4f, 4f));
            if (_sharedHexPaverMaterial.HasProperty("_Smoothness")) _sharedHexPaverMaterial.SetFloat("_Smoothness", 0.28f);
            if (_sharedHexPaverMaterial.HasProperty("_Metallic")) _sharedHexPaverMaterial.SetFloat("_Metallic", 0.0f);
            return _sharedHexPaverMaterial;
        }

        public static Material GetSharedAsphaltMaterial()
        {
            if (_sharedAsphaltMaterial != null) return _sharedAsphaltMaterial;

            _sharedAsphaltMaterial = new Material(GetSharedBodyMaterial())
            {
                name = "TurboJam_AsphaltMat",
                enableInstancing = true
            };
            Texture2D tex = ProceduralWorldTextures.GetAsphaltTexture();
            ApplyTiledTexture(_sharedAsphaltMaterial, tex, new Vector2(6f, 6f));
            if (_sharedAsphaltMaterial.HasProperty("_Smoothness")) _sharedAsphaltMaterial.SetFloat("_Smoothness", 0.14f);
            if (_sharedAsphaltMaterial.HasProperty("_Metallic")) _sharedAsphaltMaterial.SetFloat("_Metallic", 0.0f);
            return _sharedAsphaltMaterial;
        }

        public static Material GetSharedHazardStripeMaterial()
        {
            if (_sharedHazardMaterial != null) return _sharedHazardMaterial;

            _sharedHazardMaterial = new Material(GetSharedBodyMaterial())
            {
                name = "TurboJam_HazardStripeMat",
                enableInstancing = true
            };
            Texture2D tex = ProceduralWorldTextures.GetStripedTexture();
            ApplyTiledTexture(_sharedHazardMaterial, tex, new Vector2(2f, 1f));
            if (_sharedHazardMaterial.HasProperty("_Smoothness")) _sharedHazardMaterial.SetFloat("_Smoothness", 0.35f);
            if (_sharedHazardMaterial.HasProperty("_Metallic")) _sharedHazardMaterial.SetFloat("_Metallic", 0.0f);
            return _sharedHazardMaterial;
        }

        public static Material GetSharedBlobShadowMaterial()
        {
            if (_sharedShadowMaterial != null) return _sharedShadowMaterial;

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

            if (_sharedShadowMaterial.HasProperty("_Surface")) _sharedShadowMaterial.SetFloat("_Surface", 1f);
            if (_sharedShadowMaterial.HasProperty("_Blend")) _sharedShadowMaterial.SetFloat("_Blend", 0f);
            _sharedShadowMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _sharedShadowMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _sharedShadowMaterial.SetInt("_ZWrite", 0);
            _sharedShadowMaterial.renderQueue = 3000;

            Color shadowCol = new Color(0.05f, 0.06f, 0.12f, 0.56f);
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

        private static void ApplyTiledTexture(Material mat, Texture2D tex, Vector2 scale)
        {
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", scale);
            }
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", tex);
                mat.SetTextureScale("_MainTex", scale);
            }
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
                    : new Color(0.95f, 0.24f, 0.22f, 1f); // Red plastic highway barrier (matches ref images!)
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
