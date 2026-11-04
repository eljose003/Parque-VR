using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SafeZone.EditorTools
{
    /// <summary>
    /// Crea materiales de color plano y mate, adaptados al render pipeline del proyecto
    /// (URP, Built-in o HDRP). No cambia ninguna configuración del proyecto.
    /// </summary>
    internal static class SafeZoneMaterialLibrary
    {
        public enum Pipeline { BuiltIn, URP, HDRP }

        public const string Folder = "Assets/SafeZone/Generated/Materials";
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static Pipeline Current
        {
            get
            {
                var rp = GraphicsSettings.currentRenderPipeline;
                if (rp == null) return Pipeline.BuiltIn;
                string n = rp.GetType().Name;
                if (n.Contains("HD")) return Pipeline.HDRP;
                return Pipeline.URP;
            }
        }

        public static void ResetCache() { cache.Clear(); }

        static Shader LitShader()
        {
            Shader s = null;
            switch (Current)
            {
                case Pipeline.URP: s = Shader.Find("Universal Render Pipeline/Lit"); break;
                case Pipeline.HDRP: s = Shader.Find("HDRP/Lit"); break;
            }
            return s != null ? s : Shader.Find("Standard");
        }

        static Material GetOrCreate(string name, Shader shader)
        {
            Material m;
            if (cache.TryGetValue(name, out m) && m != null) return m;

            string path = Folder + "/" + name + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader)
            {
                m.shader = shader;
            }
            cache[name] = m;
            return m;
        }

        static void SetBase(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        static void MakeMatte(Material m, float smoothness)
        {
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_SpecularHighlights")) { m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); }
            if (m.HasProperty("_EnvironmentReflections")) { m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); }
            if (m.HasProperty("_GlossyReflections")) { m.SetFloat("_GlossyReflections", 0f); m.EnableKeyword("_GLOSSYREFLECTIONS_OFF"); }
        }

        /// <summary>Material opaco, color plano, sin brillos. Con GPU instancing.</summary>
        public static Material Opaque(string name, Color color, float smoothness = 0.05f)
        {
            Material m = GetOrCreate(name, LitShader());
            SetBase(m, color);
            MakeMatte(m, smoothness);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Material translúcido (esfera de respiración, aro guía).</summary>
        public static Material Transparent(string name, Color color, bool emissive, int renderQueue)
        {
            Material m = GetOrCreate(name, LitShader());
            SetBase(m, color);
            MakeMatte(m, 0.35f);

            if (m.HasProperty("_Surface")) // URP
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHATEST_ON");
                if (m.HasProperty("_ReceiveShadows")) { m.SetFloat("_ReceiveShadows", 0f); m.EnableKeyword("_RECEIVE_SHADOWS_OFF"); }
            }
            else if (m.HasProperty("_SurfaceType")) // HDRP
            {
                m.SetFloat("_SurfaceType", 1f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
            }
            else // Built-in Standard, modo Fade
            {
                m.SetFloat("_Mode", 2f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }

            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * 0.2f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }

            m.renderQueue = renderQueue;
            m.enableInstancing = false;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Material sin iluminación con transparencia (manchas de luz entre hojas, fundido).</summary>
        public static Material UnlitTransparent(string name, Color color)
        {
            Shader s = Shader.Find("Sprites/Default");
            Material m = GetOrCreate(name, s);
            m.color = color;
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Skybox(string name, Vector3 towardSun)
        {
            Shader s = Shader.Find("SafeZone/GradientSky");
            bool custom = s != null;
            if (!custom) s = Shader.Find("Skybox/Procedural");
            Material m = GetOrCreate(name, s);
            if (custom)
            {
                m.SetVector("_SunDirection", towardSun.normalized);
            }
            else
            {
                m.SetColor("_SkyTint", new Color(0.62f, 0.78f, 0.88f));
                m.SetColor("_GroundColor", new Color(0.66f, 0.72f, 0.62f));
                m.SetFloat("_AtmosphereThickness", 0.55f);
                m.SetFloat("_Exposure", 1.25f);
                m.SetFloat("_SunSize", 0.02f);
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
