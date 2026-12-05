using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronFront.Core
{
    /// <summary>
    /// Shader-safe material factory. Resolves URP Lit once, falls back to
    /// Standard/Unlit if the render pipeline asset is not assigned yet, and
    /// caches materials by colour so the whole map shares a small palette
    /// (SRP Batcher friendly, low memory on mobile).
    /// </summary>
    public static class Mats
    {
        static Shader _lit;
        static readonly Dictionary<int, Material> _cache = new Dictionary<int, Material>();

        static bool _urpChecked;
        static bool _useUrp;

        /// <summary>
        /// True when a URP pipeline asset is actually active. With URP Lit as
        /// the pipeline default, rendering falls back to Standard/Built-in
        /// automatically, so using those shaders without an assigned asset is
        /// safe (and avoids magenta even on first launch).
        /// </summary>
        public static bool UseUrp
        {
            get
            {
                if (!_urpChecked)
                {
                    _urpChecked = true;
                    var rp = GraphicsSettings.currentRenderPipeline;
                    _useUrp = rp != null && rp.GetType().Name.Contains("Universal");
                }
                return _useUrp;
            }
        }

        /// <summary>
        /// Resolves the lit shader that MATCHES the active render pipeline.
        /// This order matters: under URP the built-in "Standard" shader still
        /// exists, so a null check never falls through to URP Lit — and URP
        /// silently refuses to draw a Standard material, which renders the
        /// whole world black while the overlay HUD stays visible. Pick by
        /// pipeline first, not by availability.
        /// </summary>
        public static Shader LitShader
        {
            get
            {
                if (_lit == null)
                {
                    if (UseUrp)
                    {
                        _lit = Shader.Find("Universal Render Pipeline/Lit");
                        if (_lit == null) _lit = Shader.Find("Universal Render Pipeline/Simple Lit");
                    }
                    else
                    {
                        // Built-in pipeline. Prefer the project's own one-variant
                        // shader: "Standard" carries 10,000+ variants and made
                        // Android builds take hours. Fall back to Standard only
                        // if the custom shader is somehow missing.
                        _lit = Shader.Find("IronFront/VertexLit");
                        if (_lit == null) _lit = Shader.Find("Standard");
                    }
                    // Last resort so a misconfigured pipeline still draws something.
                    if (_lit == null) _lit = Shader.Find("Sprites/Default");
                    Debug.Log("[Mats] render pipeline: " + (UseUrp ? "URP" : "Built-in") +
                              " | lit shader: " + (_lit != null ? _lit.name : "NULL"));
                }
                return _lit;
            }
        }

        public static Material New(Color color)
        {
            Material m = new Material(LitShader);
            SetColor(m, color);
            m.SetFloat("_Smoothness", 0.25f);
            return m;
        }

        /// <summary>Cached material for palette colours (shared by hundreds of parts).</summary>
        public static Material Cached(Color color)
        {
            int key = ColorKey(color);
            if (_cache.TryGetValue(key, out Material m) && m != null) return m;
            m = New(color);
            _cache[key] = m;
            return m;
        }

        public static Material Unlit(Color color)
        {
            Shader s = UseUrp ? Shader.Find("Universal Render Pipeline/Unlit") : Shader.Find("Unlit/Color");
            if (s == null) s = UseUrp ? Shader.Find("Universal Render Pipeline/Simple Lit") : Shader.Find("Sprites/Default");
            if (s == null) s = LitShader;
            Material m = new Material(s);
            SetColor(m, color);
            return m;
        }

        /// <summary>Transparent unlit material (safe zone wall, night vision overlay).</summary>
        public static Material Transparent(Color color)
        {
            // Prefer the built-in blended unlit shader; fall back to URP unlit
            // with alpha blending configured, then to the plain colour shader.
            Shader s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Unlit/Transparent");
            if (s != null)
            {
                Material shared = new Material(s);
                SetColor(shared, color);
                shared.renderQueue = 3000;
                return shared;
            }
            Material m = Unlit(color);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f); // URP transparent
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", (float)CullMode.Off);
            m.renderQueue = 3000;
            return m;
        }

        static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            m.color = c;
        }

        static int ColorKey(Color c)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(c.r * 31f), 0, 31);
            int g = Mathf.Clamp(Mathf.RoundToInt(c.g * 31f), 0, 31);
            int b = Mathf.Clamp(Mathf.RoundToInt(c.b * 31f), 0, 31);
            return (r << 10) | (g << 5) | b;
        }
    }
}
