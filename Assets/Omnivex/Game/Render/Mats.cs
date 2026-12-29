using System.Collections.Generic;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>Material factory over the Omnivex shaders. A null Shader.Find is an error, never a silent pink.</summary>
    public static class Mats
    {
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static Shader _glow, _particle, _life, _ground, _space, _stone;

        /// <summary>The one material for solid things. Paint, animation and hit effects are per renderer (see LifePart), so everything instances.</summary>
        public static Material Life(string key = "life", float gloss = 1, float rim = 1, float wind = 0, float wobble = 0, bool twoSided = false, bool instanced = true)
        {
            key = "life:" + key;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Find(ref _life, "Omnivex/Life")) { name = key, enableInstancing = instanced };
            m.SetVector("_Misc", new Vector4(gloss, rim, wind, wobble)); m.SetFloat("_Cull", twoSided ? 0 : 2);
            Cache[key] = m;
            return m;
        }
        /// <summary>The player's own material: the same shader with the skin patterns switched on. Uncached, one per creature.</summary>
        public static Material Hero()
        {
            var m = new Material(Find(ref _life, "Omnivex/Life")) { name = "hero", enableInstancing = true };
            m.SetVector("_Misc", new Vector4(1, 1.15f, 0, 0)); m.SetFloat("_Cull", 2); m.EnableKeyword("_PATTERN");
            return m;
        }
        public static Material Plant(float wind) => Life("plant" + wind.ToString("0.00"), 0.7f, 1, wind, 0, true, false);
        public static Material Static() => Life("static", 1, 1, 0, 0, false, false);
        /// <summary>Big rocks: layers, cracks and moss are painted per pixel, so they stay crisp from up close (OMX_Stone).</summary>
        public static Material Stone(string key, Color mossLow, Color mossHigh, float cover, float scale = 1, float layers = 1)
        {
            key = "stone:" + key;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Find(ref _stone, "Omnivex/Stone")) { name = key };
            m.SetColor("_Moss", mossLow); m.SetColor("_MossSun", mossHigh); m.SetFloat("_Cover", cover); m.SetFloat("_Scale", scale); m.SetFloat("_Layers", layers);
            Cache[key] = m;
            return m;
        }
        public static Material Gooey() => Life("gooey", 1, 1.25f, 0, 0.035f);

        public static Material Ground(string key, float scale, float bump = 0.6f, float contrast = 1f, Color sheen = default, Color sheen2 = default, float swell = 1, float gravel = 0)
        {
            key = "ground:" + key;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Find(ref _ground, "Omnivex/Ground")) { name = key };
            m.SetFloat("_Scale", scale); m.SetFloat("_Bump", bump); m.SetFloat("_Contrast", contrast); m.SetFloat("_Swell", swell); m.SetFloat("_Gravel", gravel);
            m.SetColor("_Sheen", sheen); m.SetColor("_Sheen2", sheen2);
            Cache[key] = m;
            return m;
        }

        public static Material Space() => new Material(Find(ref _space, "Omnivex/Space")) { name = "space" };

        static Shader Find(ref Shader s, string name)
        {
            if (s != null) return s;
            s = Shader.Find(name);
            if (s == null) Debug.LogError("[OMX] Missing shader " + name);
            return s;
        }

        public static Material Glow(Color hdr, float shape = 0, float thickness = 0.15f, bool unique = false)
        {
            string key = "glow" + hdr + shape + thickness;
            if (!unique && Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Find(ref _glow, "Omnivex/Glow")) { name = "glow" };
            m.SetColor("_Color", hdr); m.SetFloat("_Shape", shape); m.SetFloat("_Thickness", thickness);
            if (!unique) Cache[key] = m;
            return m;
        }

        /// <summary>A marking painted on the ground (attack warnings, the ring under a hunter). Not light: it reads on bright sand and on a dark street alike.</summary>
        public static Material Paint(Color c, float shape, float thickness = 0.15f)
        {
            string key = "paint" + c + shape + thickness;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Find(ref _glow, "Omnivex/Glow")) { name = "paint", renderQueue = 2600 };   // after the sky (space has no ground), before any light
            m.SetColor("_Color", c); m.SetFloat("_Shape", shape); m.SetFloat("_Thickness", thickness); m.SetFloat("_Src", 5); m.SetFloat("_Dst", 10);
            Cache[key] = m;
            return m;
        }

        /// <summary>Soft shade painted on the ground: multiplies what is under it. Drawn before any light.</summary>
        public static Material Shade()
        {
            if (Cache.TryGetValue("shade", out var m) && m != null) return m;
            m = new Material(Find(ref _glow, "Omnivex/Glow")) { name = "shade", renderQueue = 2460 };
            m.SetColor("_Color", Color.white); m.SetFloat("_Shape", 4); m.SetFloat("_Src", 2); m.SetFloat("_Dst", 0);   // destination colour x source
            Cache["shade"] = m;
            return m;
        }

        /// <summary>
        /// Particle and line colours are stored with 8 bits, so anything above 1 is cut off and an orange spark turns pale yellow.
        /// Glowing ones carry their strength in the alpha instead: Hot() packs it, the additive material multiplies it back.
        /// </summary>
        const float HotScale = 4;
        public static Color Hot(Color hdr) { float m = Mathf.Max(1, hdr.maxColorComponent); return new Color(hdr.r / m, hdr.g / m, hdr.b / m, Mathf.Clamp01(hdr.a * m / HotScale)); }

        /// <summary>Additive materials expect their particle or line colours to come from Hot().</summary>
        public static Material Particle(bool additive, float softness = 0.6f, float shape = 0)
        {
            string key = "p" + additive + softness + shape;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Find(ref _particle, "Omnivex/Particle")) { name = key };
            m.SetFloat("_Softness", softness); m.SetFloat("_Shape", shape);
            m.SetFloat("_SrcBlend", additive ? 1 : 5); m.SetFloat("_DstBlend", additive ? 1 : 10);
            m.SetFloat("_FogAmount", additive ? 0.3f : 1f); m.SetColor("_Color", new Color(1, 1, 1, additive ? HotScale : 1));
            Cache[key] = m;
            return m;
        }
    }
}
