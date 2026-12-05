using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roomwright.Lite
{
    /// <summary>
    /// Turns <see cref="SurfaceStyle"/>s into materials for the active render pipeline. Two template materials in
    /// Resources/RoomwrightLite (Standard and URP Lit) keep their shaders in builds, and the materials in its Variants
    /// folder keep the keyword variants the copies switch on (normal map, emission, transparency). Surfaces with the
    /// same values share one material.
    /// </summary>
    internal static class SurfaceMaterials
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static Material template;
        static bool? urp;

        /// <summary>True when a scriptable render pipeline (URP) is active.</summary>
        public static bool Urp => urp ??= GraphicsSettings.currentRenderPipeline != null;

        static Material Template
        {
            get
            {
                if (template != null) return template;
                template = Resources.Load<Material>(Urp ? "RoomwrightLite/Lit URP" : "RoomwrightLite/Lit Built-in");
                if (template == null)
                {
                    var shader = Shader.Find(Urp ? "Universal Render Pipeline/Lit" : "Standard");
                    template = new Material(shader != null ? shader : Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave };
                }
                return template;
            }
        }

        /// <summary>The material for a surface (shared between equal surfaces).</summary>
        public static Material Get(SurfaceStyle s)
        {
            if (s == null) return Template;
            string key = Key(s);
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = Make(s);
            cache[key] = m;
            return m;
        }

        /// <summary>Forgets the cached materials and the pipeline seen (after switching render pipeline).</summary>
        public static void Clear()
        {
            cache.Clear();
            urp = null;
            template = null;
        }

        /// <summary>Materials made so far (for the memory checks).</summary>
        public static int Count => cache.Count;

        static string Key(SurfaceStyle s)
            => $"{s.colour}|{(s.texture != null ? s.texture.GetInstanceID() : 0)}|{(s.normalMap != null ? s.normalMap.GetInstanceID() : 0)}|{s.normalStrength:F2}|{s.smoothness:F2}|{s.metallic:F2}|{s.emission}|{s.transparent}";

        static Material Make(SurfaceStyle s)
        {
            var m = new Material(Template) { name = "Roomwright Lite Surface", hideFlags = HideFlags.DontSave };
            bool u = Urp;
            m.SetColor(u ? "_BaseColor" : "_Color", s.colour);
            if (m.HasProperty("_Color")) m.SetColor("_Color", s.colour);
            m.SetFloat(u ? "_Smoothness" : "_Glossiness", s.smoothness);
            m.SetFloat("_Metallic", s.metallic);
            if (s.texture != null) m.SetTexture(u ? "_BaseMap" : "_MainTex", s.texture);
            if (s.normalMap != null)
            {
                m.SetTexture("_BumpMap", s.normalMap);
                m.SetFloat("_BumpScale", s.normalStrength);
                m.EnableKeyword("_NORMALMAP");
            }
            if (s.emission.maxColorComponent > 0.001f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", s.emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            if (s.transparent) Transparent(m, u);
            return m;
        }

        /// <summary>Switches a material to alpha-blended see-through (glass keeps its reflections).</summary>
        internal static void Transparent(Material m, bool u)
        {
            if (u)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.SetShaderPassEnabled("DepthOnly", false);
                m.SetShaderPassEnabled("ShadowCaster", false);
            }
            else
            {
                m.SetFloat("_Mode", 3f);
                m.SetInt("_SrcBlend", (int)BlendMode.One);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.DisableKeyword("_ALPHATEST_ON");
                m.DisableKeyword("_ALPHABLEND_ON");
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                m.SetShaderPassEnabled("ShadowCaster", false);
            }
            m.renderQueue = (int)RenderQueue.Transparent;
        }
    }
}
