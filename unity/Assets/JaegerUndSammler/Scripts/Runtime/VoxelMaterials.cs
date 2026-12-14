using JaegerUndSammler.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace JaegerUndSammler
{
    /// <summary>
    /// The three world materials (opaque, cutout, water) on URP/Lit, plus the palette textures.
    /// Seasons only change the 16x16 palette texture; all meshes stay as they are.
    /// </summary>
    public static class VoxelMaterials
    {
        public const string LitShader = "Universal Render Pipeline/Lit";

        public static Material Opaque { get; private set; }
        public static Material Cutout { get; private set; }
        public static Material Water { get; private set; }
        public static Texture2D Palette { get; private set; }
        public static Texture2D Emission { get; private set; }
        public static float EmissionStrength = 2.2f;

        static Rgba[][] seasonPalettes;
        static Color32[] pixels;
        static int lastA = -1, lastB = -1;
        static float lastT = -1;

        public static bool Ready => Opaque != null;

        public static void Init(VoxelWorldAssets assets)
        {
            if (Ready) return;
            seasonPalettes = new Rgba[4][];
            for (int s = 0; s < 4; s++) seasonPalettes[s] = VoxelPalette.Build((Season)s);
            Palette = MakeTexture("Voxel-Palette");
            Emission = MakeTexture("Voxel-Emission");
            Write(Emission, VoxelPalette.BuildEmission());
            pixels = new Color32[VoxelPalette.Count];
            SetSeason(Season.Summer, Season.Summer, 0);

            Opaque = Instantiate(assets != null ? assets.opaque : null, "Voxel Opaque");
            Cutout = Instantiate(assets != null ? assets.cutout : null, "Voxel Cutout");
            Water = Instantiate(assets != null ? assets.water : null, "Voxel Water");
            Configure(Opaque, Mode.Opaque, Palette, Emission);
            Configure(Cutout, Mode.Cutout, Palette, Emission);
            Configure(Water, Mode.Water, Palette, null);
        }

        static Material Instantiate(Material template, string name)
        {
            Material m;
            if (template != null) m = new Material(template);
            else
            {
                var shader = Shader.Find(LitShader);
                if (shader == null && GraphicsSettings.defaultRenderPipeline != null)
                    shader = GraphicsSettings.defaultRenderPipeline.defaultShader;
                if (shader == null)
                {
                    Debug.LogError("[Jäger & Sammler] URP/Lit not found. Please run the menu 'Jäger & Sammler > Demo-Szene erstellen'.");
                    shader = Shader.Find("Standard");
                }
                m = new Material(shader);
            }
            m.name = name;
            return m;
        }

        public enum Mode { Opaque, Cutout, Water }

        /// <summary>Sets URP/Lit properties and keywords (identical at runtime and in the editor setup).</summary>
        public static void Configure(Material m, Mode mode, Texture palette, Texture emission)
        {
            if (palette != null)
            {
                m.SetTexture("_BaseMap", palette);
                m.SetTexture("_MainTex", palette);
            }
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_WorkflowMode", 1f);
            m.SetFloat("_ReceiveShadows", 1f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.SetFloat("_SpecularHighlights", 0f);
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.enableInstancing = true;

            if (emission != null)
            {
                m.SetTexture("_EmissionMap", emission);
                m.SetColor("_EmissionColor", Color.white * EmissionStrength);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.SetColor("_EmissionColor", Color.black);
                m.DisableKeyword("_EMISSION");
            }

            switch (mode)
            {
                case Mode.Opaque:
                    m.SetFloat("_Surface", 0f);
                    m.SetFloat("_AlphaClip", 0f);
                    m.DisableKeyword("_ALPHATEST_ON");
                    m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.SetFloat("_Smoothness", 0.08f);
                    m.SetOverrideTag("RenderType", "Opaque");
                    m.SetFloat("_SrcBlend", (float)BlendMode.One);
                    m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    m.SetFloat("_ZWrite", 1f);
                    m.renderQueue = (int)RenderQueue.Geometry;
                    m.SetShaderPassEnabled("ShadowCaster", true);
                    break;

                case Mode.Cutout:
                    m.SetFloat("_Surface", 0f);
                    m.SetFloat("_AlphaClip", 1f);
                    m.SetFloat("_Cutoff", 0.5f);
                    m.EnableKeyword("_ALPHATEST_ON");
                    m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.SetFloat("_Smoothness", 0.12f);
                    m.SetOverrideTag("RenderType", "TransparentCutout");
                    m.SetFloat("_SrcBlend", (float)BlendMode.One);
                    m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    m.SetFloat("_ZWrite", 1f);
                    m.renderQueue = (int)RenderQueue.AlphaTest;
                    m.SetShaderPassEnabled("ShadowCaster", true);
                    break;

                case Mode.Water:
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_Blend", 0f);
                    m.SetFloat("_AlphaClip", 0f);
                    m.DisableKeyword("_ALPHATEST_ON");
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
                    m.SetFloat("_SpecularHighlights", 1f);
                    m.SetFloat("_Smoothness", 0.86f);
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                    m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_ZWrite", 0f);
                    m.renderQueue = (int)RenderQueue.Transparent;
                    m.SetShaderPassEnabled("ShadowCaster", false);
                    m.SetShaderPassEnabled("DepthOnly", false);
                    break;
            }
        }

        public static Texture2D MakeTexture(string name)
        {
            var t = new Texture2D(VoxelPalette.Side, VoxelPalette.Side, TextureFormat.RGBA32, false, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0,
            };
            return t;
        }

        public static void Write(Texture2D tex, Rgba[] colors)
        {
            var px = new Color32[VoxelPalette.Count];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(colors[i].r, colors[i].g, colors[i].b, colors[i].a);
            tex.SetPixels32(px);
            tex.Apply(false, false);
        }

        /// <summary>Blends from season a to b (t = 0..1). Cheap: 256 pixels.</summary>
        public static void SetSeason(Season a, Season b, float t)
        {
            if (Palette == null) return;
            t = Mathf.Clamp01(t);
            if ((int)a == lastA && (int)b == lastB && Mathf.Abs(t - lastT) < 0.004f) return;
            lastA = (int)a; lastB = (int)b; lastT = t;
            var pal = t <= 0f ? seasonPalettes[(int)a] : t >= 1f ? seasonPalettes[(int)b]
                : VoxelPalette.Blend(seasonPalettes[(int)a], seasonPalettes[(int)b], t);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(pal[i].r, pal[i].g, pal[i].b, pal[i].a);
            Palette.SetPixels32(pixels);
            Palette.Apply(false, false);
        }
    }
}
