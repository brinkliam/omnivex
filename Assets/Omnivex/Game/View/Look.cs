using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OMX.Game
{
    /// <summary>Everything that decides how a world feels: light, shade, haze and grading. All colours are sRGB hex.</summary>
    public struct Mood
    {
        public Color Sun, Sky, Ground, Shade, Rim, Fog, Under, Caustic, Back, Vig, Edge, Beam;
        /// <summary>EdgeA: how far the picture falls off to the Edge colour away from the player. Contour: dark outline on solid things (bright worlds). Drift: slow cloud shade on the ground.</summary>
        public float SunI, SkyI, ShadeA, RimI, FogA, UnderI, UnderH, CausticI, Sat, Exposure, Contrast, Bloom, BloomAt, VigI, Temp, EdgeA, Contour, Drift, BeamI;
        /// <summary>Nothing down there that could catch a shadow (space).</summary>
        public bool NoShadow;
        public Vector3 SunRot;

        public static Mood Lerp(Mood a, Mood b, float t)
        {
            float F(float x, float y) => x + (y - x) * t; Color C(Color x, Color y) => Color.Lerp(x, y, t);
            return new Mood
            {
                NoShadow = b.NoShadow, Sun = C(a.Sun, b.Sun), Sky = C(a.Sky, b.Sky), Ground = C(a.Ground, b.Ground), Shade = C(a.Shade, b.Shade), Rim = C(a.Rim, b.Rim), Fog = C(a.Fog, b.Fog), Under = C(a.Under, b.Under), Caustic = C(a.Caustic, b.Caustic), Back = C(a.Back, b.Back), Vig = C(a.Vig, b.Vig), Edge = C(a.Edge, b.Edge), EdgeA = F(a.EdgeA, b.EdgeA), Contour = F(a.Contour, b.Contour), Drift = F(a.Drift, b.Drift), Beam = C(a.Beam, b.Beam), BeamI = F(a.BeamI, b.BeamI),
                SunI = F(a.SunI, b.SunI), SkyI = F(a.SkyI, b.SkyI), ShadeA = F(a.ShadeA, b.ShadeA), RimI = F(a.RimI, b.RimI), FogA = F(a.FogA, b.FogA), UnderI = F(a.UnderI, b.UnderI), UnderH = F(a.UnderH, b.UnderH), CausticI = F(a.CausticI, b.CausticI),
                Sat = F(a.Sat, b.Sat), Exposure = F(a.Exposure, b.Exposure), Contrast = F(a.Contrast, b.Contrast), Bloom = F(a.Bloom, b.Bloom), BloomAt = F(a.BloomAt, b.BloomAt), VigI = F(a.VigI, b.VigI), Temp = F(a.Temp, b.Temp),
                SunRot = Quaternion.Slerp(Quaternion.Euler(a.SunRot), Quaternion.Euler(b.SunRot), t).eulerAngles,
            };
        }

        static Color H(uint c) => Palette.Hex(c);

        /// <summary>A sunlit rock pool: warm sand, turquoise water, dancing light.</summary>
        public static readonly Mood Pond = new Mood
        {
            Sun = H(0xFFEBC0), SunI = 1.50f, SunRot = new Vector3(52, -34, 0), Sky = H(0x9ADCF4), SkyI = 0.46f, Ground = H(0x2C8C98), Shade = H(0x3C93BC), ShadeA = 0.80f,
            Rim = H(0xBFFBFF), RimI = 0.22f, Fog = H(0x1FB4D0), FogA = 0.88f, Under = H(0x000000), UnderI = 0, UnderH = 1, Caustic = H(0xE8FFF0), CausticI = 0.50f,
            Edge = H(0x4CD2E6), EdgeA = 0.80f, Contour = 0.75f, Drift = 0.16f, Beam = H(0xE8FFF0), BeamI = 0.16f,
            Sat = 36, Exposure = 0.28f, Contrast = 24, Bloom = 0.42f, BloomAt = 1.15f, VigI = 0.15f, Vig = H(0x063A4A), Temp = 0, Back = H(0x1FB4D0),
        };
        /// <summary>The same pool, deeper: bluer water and bigger light for the fish years.</summary>
        public static readonly Mood Reef = new Mood
        {
            Sun = H(0xFFF4D4), SunI = 1.46f, SunRot = new Vector3(56, -22, 0), Sky = H(0x86CCFF), SkyI = 0.48f, Ground = H(0x2468A8), Shade = H(0x3C78CC), ShadeA = 0.80f,
            Rim = H(0xC8F0FF), RimI = 0.28f, Fog = H(0x1C86E0), FogA = 0.90f, Under = H(0x000000), UnderI = 0, UnderH = 1, Caustic = H(0xDCF8FF), CausticI = 0.50f,
            Edge = H(0x46AEF4), EdgeA = 0.84f, Contour = 0.70f, Drift = 0.22f, Beam = H(0xC8F4FF), BeamI = 0.18f,
            Sat = 38, Exposure = 0.26f, Contrast = 24, Bloom = 0.42f, BloomAt = 1.15f, VigI = 0.17f, Vig = H(0x052A5A), Temp = -2, Back = H(0x1C86E0),
        };
        /// <summary>Harrowgate at golden hour.</summary>
        public static readonly Mood Town = new Mood
        {
            Sun = H(0xFFDDA0), SunI = 1.18f, SunRot = new Vector3(46, 38, 0), Sky = H(0xA8C8FF), SkyI = 0.38f, Ground = H(0x9A8A78), Shade = H(0x7C84D8), ShadeA = 0.80f,
            Edge = H(0xE8A878), EdgeA = 0.45f, Contour = 0.6f, Drift = 0.18f, Beam = H(0xFFE0A8), BeamI = 0.05f,
            Rim = H(0xFFE8C0), RimI = 0.22f, Fog = H(0xFFD2A0), FogA = 0.80f, Under = H(0x000000), UnderI = 0, UnderH = 1, Caustic = H(0x000000), CausticI = 0,
            Sat = 12, Exposure = 0f, Contrast = 8, Bloom = 0.35f, BloomAt = 1.1f, VigI = 0.18f, Vig = H(0x5A2A3A), Temp = 4, Back = H(0xFFD2A0),
        };
        /// <summary>Kessler Metropolis: a violet night full of neon, bright enough to read every silhouette.</summary>
        public static readonly Mood City = new Mood
        {
            Sun = H(0xA8A0FF), SunI = 0.90f, SunRot = new Vector3(52, 30, 0), Sky = H(0x6A78F0), SkyI = 0.48f, Ground = H(0x7A3AA8), Shade = H(0x5A48C8), ShadeA = 0.72f,
            Edge = H(0x7A5AD8), EdgeA = 0.50f, Contour = 0f, Drift = 0f,
            Rim = H(0x7AE8FF), RimI = 0.75f, Fog = H(0x3A2A8A), FogA = 0.90f, Under = H(0xFF4AC8), UnderI = 0.55f, UnderH = 0.16f, Caustic = H(0x000000), CausticI = 0,
            Sat = 20, Exposure = 0.22f, Contrast = 14, Bloom = 0.8f, BloomAt = 0.95f, VigI = 0.28f, Vig = H(0x10083A), Temp = -4, Back = H(0x3A2A8A),
        };
        /// <summary>From high above a whole sunny planet.</summary>
        public static readonly Mood Planet = new Mood
        {
            Sun = H(0xFFF2D0), SunI = 1.15f, SunRot = new Vector3(48, -40, 0), Sky = H(0xA0D0FF), SkyI = 0.40f, Ground = H(0x7AA88A), Shade = H(0x6A90E0), ShadeA = 0.78f,
            Edge = H(0x7AA8E8), EdgeA = 0.45f, Contour = 0.6f, Drift = 0.20f,
            Rim = H(0xE0F4FF), RimI = 0.22f, Fog = H(0xA8DCFF), FogA = 0.85f, Under = H(0x000000), UnderI = 0, UnderH = 1, Caustic = H(0x000000), CausticI = 0,
            Sat = 14, Exposure = 0f, Contrast = 8, Bloom = 0.35f, BloomAt = 1.1f, VigI = 0.18f, Vig = H(0x1A3A7A), Temp = 0, Back = H(0xA8DCFF),
        };
        /// <summary>The Hungering Dark: a warm star on one side, violet and cyan starlight on the other.</summary>
        public static readonly Mood Space = new Mood
        {
            NoShadow = true, Sun = H(0xFFE4B8), SunI = 1.25f, SunRot = new Vector3(40, 60, 0), Sky = H(0x9A8CFF), SkyI = 0.36f, Edge = Color.white, EdgeA = 0, Contour = 0, Drift = 0, Ground = H(0x4A2A9A), Shade = H(0x5A48C8), ShadeA = 0.5f,
            Rim = H(0x8AE4FF), RimI = 0.95f, Fog = H(0x120A3A), FogA = 0.0f, Under = H(0x000000), UnderI = 0, UnderH = 1, Caustic = H(0x000000), CausticI = 0,
            Sat = 16, Exposure = 0.05f, Contrast = 10, Bloom = 0.8f, BloomAt = 0.95f, VigI = 0.26f, Vig = H(0x0A0428), Temp = 0, Back = H(0x120A3A),
        };

        public static Mood For(int stage, bool fish) => stage switch { 2 => Town, 3 => City, 4 => Planet, 5 => Space, _ => fish ? Reef : Pond };
    }

    /// <summary>Owns the sun, the grading and the handful of local lights, and eases from one world's mood to the next.</summary>
    public sealed class Look : MonoBehaviour
    {
        public static Look I { get; private set; }
        public CameraRig Rig;
        Light _sun; Volume _vol; Beams _beams; Bloom _bloom; Vignette _vig; ColorAdjustments _ca; ChromaticAberration _chroma; WhiteBalance _wb;
        Mood _from, _to, _now; float _t = 1, _dur = 1;
        public Mood Now => _now;
        /// <summary>0..1 extra red vignette and colour split when hurt; set by the player each frame.</summary>
        public float Hurt, LowHealth;
        /// <summary>0..1 golden glow while a feast is on.</summary>
        public float Feast;

        struct L { public Vector3 p; public Color c; public float range, score; }
        readonly List<L> _want = new List<L>();
        sealed class Timed { public Vector3 p; public Color c; public float range, age, life; }
        readonly List<Timed> _timed = new List<Timed>();
        static readonly Vector4[] LPos = new Vector4[4], LCol = new Vector4[4];

        public void Init(CameraRig rig)
        {
            I = this; Rig = rig;
            DetailTex.Build();
            var s = new GameObject("Sun"); s.transform.SetParent(transform); _sun = s.AddComponent<Light>();
            _sun.type = LightType.Directional; _sun.shadows = LightShadows.Soft; _sun.shadowStrength = 1f; _sun.shadowBias = 0.6f; _sun.shadowNormalBias = 0.4f;
            RenderSettings.sun = _sun; RenderSettings.skybox = null; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black;

            _vol = new GameObject("PostFX").AddComponent<Volume>(); _vol.transform.SetParent(transform); _vol.isGlobal = true; _vol.priority = 10;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            p.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            _bloom = p.Add<Bloom>(true); _bloom.scatter.Override(0.66f); _bloom.intensity.Override(0.4f); _bloom.threshold.Override(1); _bloom.highQualityFiltering.Override(false);
            _vig = p.Add<Vignette>(true); _vig.smoothness.Override(0.55f); _vig.intensity.Override(0.2f); _vig.color.Override(Color.black);
            _ca = p.Add<ColorAdjustments>(true); _ca.saturation.Override(10); _ca.contrast.Override(8); _ca.postExposure.Override(0); _ca.colorFilter.Override(Color.white);
            _chroma = p.Add<ChromaticAberration>(true); _chroma.intensity.Override(0);
            _wb = p.Add<WhiteBalance>(true); _wb.temperature.Override(0);
            _vol.sharedProfile = p;
            _beams = new GameObject("Beams").AddComponent<Beams>(); _beams.Init(rig);
            Set(Mood.Pond, 0);
        }

        public void Set(Mood m, float seconds)
        {
            _from = _now; _to = m; _dur = Mathf.Max(0.0001f, seconds); _t = seconds <= 0 ? 1 : 0;
            if (seconds <= 0) { _now = m; Apply(); }
        }

        public void SetShadows(bool on) { if (_sun != null) _sun.shadows = on ? LightShadows.Soft : LightShadows.None; }
        public void SetBloom(bool on) { if (_bloom != null) _bloom.active = on; }

        /// <summary>Ask for a local light this frame (lures, cores, vents). The four that matter most are drawn.</summary>
        public static void Glow(Vector3 p, Color c, float range, float intensity)
        {
            if (I == null || intensity <= 0.01f) return;
            float d = Vector3.Distance(p, I._focus); var lin = c.linear * intensity;
            I._want.Add(new L { p = p, c = lin, range = range, score = lin.maxColorComponent * range / (d + range + 1) });
        }

        /// <summary>A flash of light that fades by itself (blasts, bites, tier-ups).</summary>
        public static void Flash(Vector3 p, Color c, float range, float intensity, float life = 0.35f)
        {
            if (I == null) return;
            if (I._timed.Count > 12) I._timed.RemoveAt(0);
            I._timed.Add(new Timed { p = p, c = c.linear * intensity, range = range, life = life });
        }

        Vector3 _focus;

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (_t < 1) { _t = Mathf.Min(1, _t + dt / _dur); _now = Mood.Lerp(_from, _to, Mathf.SmoothStep(0, 1, _t)); }
            Apply();
        }

        static readonly int IdSky = Shader.PropertyToID("_OMX_AmbSky"), IdGround = Shader.PropertyToID("_OMX_AmbGround"), IdShade = Shader.PropertyToID("_OMX_ShadeTint"), IdRim = Shader.PropertyToID("_OMX_RimCol"), IdFog = Shader.PropertyToID("_OMX_FogCol"),
            IdPaint = Shader.PropertyToID("_OMX_Paint"), IdFocus = Shader.PropertyToID("_OMX_Focus"), IdUnder = Shader.PropertyToID("_OMX_Under"), IdCaustic = Shader.PropertyToID("_OMX_Caustic"), IdEdge = Shader.PropertyToID("_OMX_Edge"), IdStyle = Shader.PropertyToID("_OMX_Style"), IdLP = Shader.PropertyToID("_OMX_LightPos"), IdLC = Shader.PropertyToID("_OMX_LightCol");

        static Vector4 Lin(Color c, float k, float a) { var l = c.linear; return new Vector4(l.r * k, l.g * k, l.b * k, a); }

        void Apply()
        {
            var m = _now;
            _sun.color = m.Sun; _sun.intensity = m.SunI; _sun.transform.rotation = Quaternion.Euler(m.SunRot + new Vector3(0, Rig != null ? Rig.Yaw : 0, 0));
            Shader.SetGlobalVector(IdSky, Lin(m.Sky, m.SkyI, 1)); Shader.SetGlobalVector(IdGround, Lin(m.Ground, m.SkyI, 1)); Shader.SetGlobalVector(IdShade, Lin(m.Shade, 0.9f, m.ShadeA)); Shader.SetGlobalVector(IdRim, Lin(m.Rim, m.RimI, 1));
            Shader.SetGlobalVector(IdFog, Lin(m.Fog, 1, m.FogA)); Shader.SetGlobalVector(IdEdge, Lin(m.Edge, 1, m.EdgeA)); Shader.SetGlobalVector(IdStyle, new Vector4(m.Contour, m.Drift, 0, 0)); Shader.SetGlobalVector(IdUnder, Lin(m.Under, m.UnderI, m.UnderH)); Shader.SetGlobalVector(IdCaustic, Lin(m.Caustic, m.CausticI, m.CausticI > 0.01f ? 1 : 0));
            if (Rig != null && Rig.Cam != null)
            {
                Rig.Cam.backgroundColor = m.Back; _focus = Rig.Focus;
                Shader.SetGlobalVector(IdFocus, new Vector4(_focus.x, _focus.y, _focus.z, Mathf.Max(6, Rig.Distance * 1.02f)));
                if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
                {
                    float want = m.NoShadow ? 0 : Mathf.Clamp(Mathf.Ceil(Rig.Distance * 1.75f / 4) * 4, 24, 600);
                    if (Mathf.Abs(urp.shadowDistance - want) > 0.5f) urp.shadowDistance = want;
                }
            }
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6);
            float red = Mathf.Max(Hurt, LowHealth * (0.45f + 0.55f * pulse));
            _vig.color.value = Color.Lerp(Color.Lerp(m.Vig, Palette.Hex(0xFFB020), Feast * 0.7f), Palette.Hex(0xC01030), red);
            _vig.intensity.value = m.VigI + Mathf.Max(Hurt * 0.22f, LowHealth * 0.16f) + Feast * 0.06f;
            _chroma.intensity.value = Hurt * 0.55f;
            _ca.saturation.value = m.Sat + Feast * 14 - LowHealth * 12; _ca.contrast.value = m.Contrast; _ca.postExposure.value = m.Exposure + Feast * 0.06f; Shader.SetGlobalFloat(IdPaint, Mathf.Pow(2, -m.Exposure));
            _ca.colorFilter.value = Color.Lerp(Color.white, Palette.Hex(0xFFECC8), Feast * 0.32f);   // warmer, but white things stay white
            if (_beams != null) _beams.Set(m.Beam, m.BeamI);
            _bloom.intensity.value = m.Bloom + Feast * 0.25f; _bloom.threshold.value = m.BloomAt; _wb.temperature.value = m.Temp;

            float dt = Time.deltaTime;
            for (int i = _timed.Count - 1; i >= 0; i--)
            {
                var t = _timed[i]; t.age += dt; float u = t.age / t.life;
                if (u >= 1) { _timed.RemoveAt(i); continue; }
                var c = t.c * ((1 - u) * (1 - u)); _want.Add(new L { p = t.p, c = c, range = t.range, score = c.maxColorComponent * t.range / (Vector3.Distance(t.p, _focus) + t.range + 1) * 1.5f });
            }
            _want.Sort((a, b) => b.score.CompareTo(a.score));
            for (int i = 0; i < 4; i++)
            {
                if (i < _want.Count) { var w = _want[i]; LPos[i] = new Vector4(w.p.x, w.p.y, w.p.z, 1f / Mathf.Max(0.1f, w.range)); LCol[i] = new Vector4(w.c.r, w.c.g, w.c.b, 1); }
                else { LPos[i] = new Vector4(0, -9999, 0, 1); LCol[i] = Vector4.zero; }
            }
            Shader.SetGlobalVectorArray(IdLP, LPos); Shader.SetGlobalVectorArray(IdLC, LCol); _want.Clear();
        }
    }
}
