using System.Collections.Generic;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// Every effect in the game, pooled: glows add light, droplets / puffs / chips / bubbles are little solid things that
    /// read on bright sand. Callers say what happened (Chomp, Boom, Dust, Confetti ...); nothing allocates per hit.
    /// </summary>
    public sealed class Fx : MonoBehaviour
    {
        public static Fx I { get; private set; }
        ParticleSystem _spark, _drop, _puff, _glint, _bub, _chip, _star, _motes;
        Transform _follow; int _stage = 1; bool _water = true; float _bubT, _scale = 1;

        sealed class RingFx { public Transform t; public MeshRenderer r; public float age, life, r0, r1; public Color c; }
        readonly List<RingFx> _rings = new List<RingFx>();
        sealed class Arc { public LineRenderer lr; public float age, life; }
        readonly List<Arc> _arcs = new List<Arc>();
        MaterialPropertyBlock _mpb;
        public float Quality = 1f;

        /// <summary>How big one screen is compared with the first minutes of a run (motes and gravity follow it).</summary>
        public float ViewScale => _scale;

        public void Init(Transform follow)
        {
            I = this; _follow = follow; _mpb = new MaterialPropertyBlock();
            _puff = Make("Puffs", Mats.Particle(false, 0.34f, 7), 420, Curve(0.45f, 0.86f, 1f), Fade(0.95f, 0.25f), 2.2f);
            _drop = Make("Drops", Mats.Particle(false, 0.1f, 3), 700, Curve(1f, 0.95f, 0f), Fade(1, 0.9f), 1.1f);
            _chip = Make("Chips", Mats.Particle(false, 0.1f, 6), 500, Curve(1f, 1f, 0.2f), Fade(1, 0.8f), 1.5f, spin: 5);
            _bub = Make("Bubbles", Mats.Particle(false, 0.1f, 4), 260, Curve(0.55f, 1f, 1.12f), Fade(1, 0.9f), 0.6f);
            _spark = Make("Sparks", Mats.Particle(true, 0.7f), 1400, Curve(1f, 0.62f, 0f), Fade(1, 0.6f), 2.2f, stretch: 0.035f);
            _glint = Make("Glints", Mats.Particle(true, 0.5f, 5), 200, new AnimationCurve(new Keyframe(0, 0.1f), new Keyframe(0.3f, 1), new Keyframe(1, 0)), Fade(1, 0.8f), 1.5f, spin: 1.2f);
            _star = Make("Stars", Mats.Particle(false, 0.1f, 8), 160, new AnimationCurve(new Keyframe(0, 0.1f), new Keyframe(0.16f, 1.15f), new Keyframe(0.7f, 1), new Keyframe(1, 0)), Fade(1, 0.95f), 1.6f, spin: 2.2f);
            _motes = Ambient();
            foreach (var p in new[] { _puff, _drop, _chip, _bub }) p.GetComponent<ParticleSystemRenderer>().sortingFudge = p == _puff ? 4 : 0;
        }

        /// <summary>
        /// One invisible piece of everything, drawn while the game is still opening. A phone gets each kind of drawing ready the first time it is needed,
        /// and that would otherwise be the first bite, the first dash and the first red ring: a stutter each time.
        /// </summary>
        public void Rehearse(Vector3 at)
        {
            foreach (var ps in new[] { _puff, _drop, _chip, _bub, _spark, _glint, _star }) ps.Emit(new ParticleSystem.EmitParams { position = at, startColor = Color.clear, startSize = 0.01f, startLifetime = 0.3f }, 1);
            Ring(at, Color.clear, 0.01f, 0.01f, 0.3f); Lightning(at, at + Vector3.right * 0.01f, Color.clear);
            Graphics.RenderMesh(new RenderParams(Mats.Paint(Color.clear, 2)), MeshKit.QuadXZ(), 0, Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * 0.01f));
        }

        // ---------------------------------------------------------------- systems

        static AnimationCurve Curve(float a, float b, float c) => new AnimationCurve(new Keyframe(0, a), new Keyframe(0.55f, b), new Keyframe(1, c));
        static Gradient Fade(float a, float hold)
        {
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(a, 0), new GradientAlphaKey(a, hold), new GradientAlphaKey(0, 1) }); return g;
        }

        ParticleSystem Make(string name, Material mat, int max, AnimationCurve size, Gradient fade, float drag, float stretch = 0, float spin = 0)
        {
            var go = new GameObject(name); go.transform.SetParent(transform);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 1; main.startSpeed = 0; main.startSize = 0.2f;
            var em = ps.emission; em.enabled = false; var shape = ps.shape; shape.enabled = false;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1, size);
            var col = ps.colorOverLifetime; col.enabled = true; col.color = fade;
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.dampen = 0; lim.limit = 1e6f; lim.drag = drag; lim.multiplyDragByParticleSize = false; lim.multiplyDragByParticleVelocity = false;
            if (spin > 0) { var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-spin, spin); }
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.renderMode = stretch > 0 ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (stretch > 0) { r.velocityScale = stretch; r.lengthScale = 1; r.cameraVelocityScale = 0; }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 1.5f;
            ps.Play();
            return ps;
        }

        ParticleSystem Ambient()
        {
            var ps = Make("Motes", Mats.Particle(true, 0.9f), 260, Curve(0.7f, 1, 0.7f), Fade(1, 0.6f), 0);
            var main = ps.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(5, 9); main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.35f); main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
            var em = ps.emission; em.enabled = true; em.rateOverTime = 26;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(44, 5, 34); sh.position = new Vector3(0, 2.5f, 0);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.25f; noise.quality = ParticleSystemNoiseQuality.Low;
            var col = ps.colorOverLifetime; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) }); col.color = g;
            ps.Play();
            return ps;
        }

        static ParticleSystem.MinMaxGradient Motes(Color a, Color b) => new ParticleSystem.MinMaxGradient(Mats.Hot(a), Mats.Hot(b));

        /// <summary>What drifts through the air (or water) of each world.</summary>
        public void SetAmbientStage(int stage)
        {
            _stage = stage; _water = stage <= 1;
            var main = _motes.main; var em = _motes.emission; em.enabled = stage <= 3;
            if (stage > 3) { _motes.Clear(); return; }
            main.startColor = stage == 2 ? Motes(new Color(1.0f, 0.86f, 0.50f, 0.9f), new Color(1.0f, 0.96f, 0.80f, 0.6f)) : stage == 3 ? Motes(new Color(1.7f, 0.50f, 1.45f, 0.9f), new Color(0.55f, 1.45f, 1.6f, 0.8f)) : Motes(new Color(0.75f, 1.0f, 0.92f, 0.75f), new Color(1.0f, 1.0f, 0.85f, 0.45f));
            _motes.Clear(); if (!_motes.isPlaying) _motes.Play();
        }

        // ---------------------------------------------------------------- emitting

        static Color Plain(Color c) { float m = Mathf.Max(1, c.maxColorComponent); return new Color(c.r / m, c.g / m, c.b / m, 1); }
        static Color Vary(Color c, float k) { float q = 1 + Random.Range(-k, k); return new Color(c.r * q, c.g * q, c.b * q, c.a); }
        int N(float n) => Mathf.Max(1, Mathf.RoundToInt(n * Quality));

        void Emit(ParticleSystem ps, Vector3 p, Vector3 v, Color c, float size, float life, bool turned = false)
        {
            // particle colours can't go above 1: glows pack their strength (Mats.Hot), solid things only keep their hue
            if (ps == _spark || ps == _glint) c = Mats.Hot(c); else { float m = Mathf.Max(1, c.maxColorComponent); c.r /= m; c.g /= m; c.b /= m; }
            var e = new ParticleSystem.EmitParams { position = p, velocity = v, startColor = c, startSize = size, startLifetime = life };
            if (turned) e.rotation3D = new Vector3(0, 0, Random.Range(0f, 360f));
            ps.Emit(e, 1);
        }

        static Vector3 Up(float flat) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * flat; return d; }

        /// <summary>Glowing sparks; with goo they are droplets of that colour, or puffs of smoke when the colour is grey.</summary>
        public void Burst(Vector3 p, Color hdr, int count, float speed, float size, float life = 0.6f, bool goo = false)
        {
            int n = N(count);
            if (goo)
            {
                var c = Plain(hdr); Color.RGBToHSV(c, out _, out float sat, out _);
                if (sat < 0.26f) { for (int i = 0; i < n; i++) { var d = Up(0.7f); Emit(_puff, p + d * size * 0.5f, d * speed * Random.Range(0.3f, 1f) + Vector3.up * speed * 0.25f, Vary(c, 0.08f), size * Random.Range(1.0f, 1.9f), life * Random.Range(0.8f, 1.3f), true); } return; }
                for (int i = 0; i < n; i++) { var d = Up(1f); Emit(_drop, p + d * size * 0.4f, d * speed * Random.Range(0.5f, 1.25f) + Vector3.up * speed * 0.35f, Vary(c, 0.14f), size * Random.Range(0.35f, 0.85f), life * Random.Range(0.7f, 1.2f)); }
                return;
            }
            for (int i = 0; i < n; i++) { var d = Up(0.6f); Emit(_spark, p + d * size * 0.5f, d * speed * Random.Range(0.4f, 1.2f), hdr, size * Random.Range(0.4f, 1f), life * Random.Range(0.6f, 1.2f)); }
        }

        /// <summary>A bite: juice in the colours of the meal, a glint on the teeth.</summary>
        public void Chomp(Vector3 p, Vector3 dir, Color a, Color b, float r, float strength)
        {
            int n = N(3 + strength * 9);
            for (int i = 0; i < n; i++)
            {
                var d = (Up(1f) + dir * 0.5f).normalized; Emit(_drop, p + d * r * 0.3f, d * r * Random.Range(4f, 10f) + Vector3.up * r * 3, Vary(i % 3 == 0 ? b : a, 0.12f), r * Random.Range(0.16f, 0.42f), Random.Range(0.35f, 0.7f));
            }
            Emit(_glint, p + Vector3.up * r * 0.5f, Vector3.zero, new Color(1.6f, 1.6f, 1.4f, 1), r * (1.6f + strength), 0.28f, true);
        }

        /// <summary>Little lights that say "this was worth something".</summary>
        public void Glints(Vector3 p, Color hdr, int count, float r)
        {
            for (int i = N(count); i > 0; i--) Emit(_glint, p + Random.insideUnitSphere * r + Vector3.up * r * 0.4f, Vector3.up * r * Random.Range(0.2f, 1.2f), hdr, r * Random.Range(0.35f, 0.9f), Random.Range(0.35f, 0.8f), true);
        }

        public void Stars(Vector3 p, Color c, int count, float r, float speed)
        {
            for (int i = N(count); i > 0; i--) { var d = Up(1f); Emit(_star, p + d * r * 0.6f, d * speed * Random.Range(0.6f, 1.2f) + Vector3.up * speed * 0.6f, Vary(c, 0.08f), r * Random.Range(0.35f, 0.7f), Random.Range(0.7f, 1.2f), true); }
        }

        static readonly Color[] Party = { new Color(1f, 0.36f, 0.42f), new Color(1f, 0.78f, 0.22f), new Color(0.38f, 0.90f, 0.48f), new Color(0.32f, 0.72f, 1f), new Color(0.78f, 0.46f, 1f) };
        public void Confetti(Vector3 p, float r, int count)
        {
            for (int i = N(count); i > 0; i--) { var d = Up(1.4f); Emit(_chip, p + d * r * 0.4f, d * r * Random.Range(4f, 11f) + Vector3.up * r * 5, Party[i % Party.Length], r * Random.Range(0.14f, 0.30f), Random.Range(0.9f, 1.8f), true); }
        }

        /// <summary>Splinters of something solid breaking.</summary>
        public void Chips(Vector3 p, Color a, Color b, int count, float speed, float size, float life = 0.9f)
        {
            for (int i = N(count); i > 0; i--) { var d = Up(1.2f); Emit(_chip, p + d * size, d * speed * Random.Range(0.4f, 1.1f) + Vector3.up * speed * 0.5f, Vary(i % 3 == 0 ? b : a, 0.12f), size * Random.Range(0.5f, 1.3f), life * Random.Range(0.7f, 1.2f), true); }
        }

        static readonly Color StarA = new Color(1.0f, 2.0f, 2.4f, 1), StarB = new Color(2.2f, 1.1f, 2.4f, 1);
        /// <summary>A ring of dust running outwards along the ground (landings, stomps, falling walls). The night city's is violet; space has no ground, so stardust it is.</summary>
        public void Dust(Vector3 p, float r, Color c, int count = 12, float speed = 3)
        {
            int n = N(count); float a0 = Random.Range(0f, 6.28f); if (_stage == 3) c = Color.Lerp(c, new Color(0.60f, 0.55f, 0.84f, c.a), 0.65f);
            if (_stage >= 5) { for (int i = 0; i < n; i++) { float a = a0 + i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a)); Emit(i % 3 == 0 ? _glint : _spark, p + d * r * Random.Range(0.6f, 0.9f), d * speed * r * Random.Range(0.8f, 1.5f), i % 2 == 0 ? StarA : StarB, r * Random.Range(0.22f, 0.5f), Random.Range(0.45f, 0.8f), true); } return; }
            for (int i = 0; i < n; i++) { float a = a0 + i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Cos(a), 0.12f, Mathf.Sin(a)); Emit(_puff, p + d * r * Random.Range(0.5f, 0.9f), d * speed * r * Random.Range(0.7f, 1.2f), Vary(c, 0.07f), r * Random.Range(0.55f, 1.05f), Random.Range(0.55f, 1.0f), true); }
        }

        /// <summary>An explosion: flash, fireball, sparks, smoke, splinters, shock ring.</summary>
        public void Boom(Vector3 p, float r, Color hot)
        {
            Look.Flash(p + Vector3.up * r, hot, r * 7, 3.2f, 0.4f); Emit(_spark, p + Vector3.up * r * 0.7f, Vector3.up * r * 0.01f, Palette.Hdr(hot, 2.2f), r * 4.2f, 0.20f);
            for (int i = N(9); i > 0; i--) { var d = Up(1f); Emit(_puff, p + d * r * 0.5f, d * r * Random.Range(1f, 3f) + Vector3.up * r * 1.2f, Color.Lerp(new Color(1f, 0.80f, 0.34f), new Color(1f, 0.42f, 0.16f), Random.value), r * Random.Range(0.9f, 1.6f), Random.Range(0.25f, 0.5f), true); }
            for (int i = N(8); i > 0; i--) { var d = Up(0.8f); Emit(_puff, p + d * r * 0.7f, d * r * Random.Range(0.8f, 2f) + Vector3.up * r * 1.5f, Vary(new Color(0.36f, 0.33f, 0.38f, 0.9f), 0.15f), r * Random.Range(1.0f, 1.9f), Random.Range(0.8f, 1.5f), true); }
            Burst(p + Vector3.up * r * 0.3f, Palette.Hdr(hot, 2.4f), 16, r * 9, r * 0.28f, 0.5f);
            Ring(p, Palette.Hdr(hot, 1.2f), r * 0.4f, r * 2.6f, 0.45f, 0.10f);
        }

        public void Bubbles(Vector3 p, int count, float size, float spread)
        {
            if (!_water) return;
            for (int i = N(count); i > 0; i--) Emit(_bub, p + Random.insideUnitSphere * spread, Vector3.up * size * Random.Range(3f, 7f) + Random.insideUnitSphere * size * 1.6f, new Color(0.80f, 0.97f, 1f, 1), size * Random.Range(0.4f, 1.1f), Random.Range(0.9f, 2.0f));
        }

        /// <summary>What a dash leaves behind: bubbles under water, dust on land, light in space.</summary>
        public void Wake(Vector3 p, Vector3 back, float r, Color glow)
        {
            if (_water) Bubbles(p + back * r * 0.8f, 3, r * 0.42f, r * 0.5f);
            else if (_stage < 5) Emit(_puff, p + back * r * 0.8f + Vector3.down * r * 0.6f, back * r * 2 + Vector3.up * r * 0.5f, _stage == 3 ? new Color(0.62f, 0.58f, 0.82f, 0.8f) : new Color(0.95f, 0.88f, 0.74f, 0.85f), r * Random.Range(0.7f, 1.1f), 0.6f, true);
            Emit(_spark, p + Random.insideUnitSphere * r * 0.7f, back * r * 5, glow, r * 0.4f, 0.35f);
        }

        /// <summary>Glowing motes that fly from the meal into the mouth.</summary>
        public void Absorb(Vector3 from, Vector3 to, Color hdr, int count, float size)
        {
            for (int i = N(count); i > 0; i--)
            {
                float life = Random.Range(0.25f, 0.45f); var start = from + Random.insideUnitSphere * size;
                Emit(_spark, start, (to - start) / life * 1.6f, hdr, size * Random.Range(0.25f, 0.55f), life);   // drag slows them, so overshoot the speed
            }
        }

        // ---------------------------------------------------------------- rings, lightning, every frame

        void Update()
        {
            float dt = Time.deltaTime;
            if (Look.I != null && Look.I.Rig != null) _scale = Mathf.Max(0.5f, Look.I.Rig.Distance / 14f);
            if (_follow != null) _motes.transform.position = _follow.position;
            var sh = _motes.shape; sh.scale = new Vector3(44, 5, 34) * _scale; var mm = _motes.main; mm.startSizeMultiplier = 0.15f * _scale;
            float g = (_water ? 0.12f : _stage >= 5 ? 0 : 1.3f) * _scale; SetGravity(_drop, g); SetGravity(_chip, g * 0.8f); SetGravity(_star, g * 0.6f); SetGravity(_puff, _water || _stage >= 5 ? 0 : -0.05f * _scale); SetGravity(_bub, -0.08f * _scale);
            if (_water && _follow != null && (_bubT -= dt) <= 0)
            {
                _bubT = Random.Range(0.35f, 1.1f) / Mathf.Max(0.3f, Quality); var o = Random.insideUnitCircle * 13 * _scale; Bubbles(_follow.position + new Vector3(o.x * 1.5f, -0.3f, o.y), Random.Range(1, 5), 0.22f * _scale, 0.25f * _scale);
            }
            for (int i = 0; i < _rings.Count; i++)
            {
                var r = _rings[i]; if (!r.t.gameObject.activeSelf) continue;
                r.age += dt; float u = r.age / r.life;
                if (u >= 1) { r.t.gameObject.SetActive(false); continue; }
                float e = 1 - (1 - u) * (1 - u) * (1 - u), rad = Mathf.Lerp(r.r0, r.r1, e); r.t.localScale = new Vector3(rad * 2, 1, rad * 2);
                _mpb.SetColor("_Color", r.c * (1 - u)); r.r.SetPropertyBlock(_mpb);
            }
            for (int i = 0; i < _arcs.Count; i++)
            {
                var a = _arcs[i]; if (!a.lr.enabled) continue;
                a.age += dt; if (a.age >= a.life) a.lr.enabled = false; else a.lr.widthMultiplier = (0.12f * (1 - a.age / a.life) + 0.02f) * _scale;
            }
        }

        static void SetGravity(ParticleSystem ps, float g) { var m = ps.main; m.gravityModifier = g; }

        public void Ring(Vector3 p, Color hdr, float r0, float r1, float life, float thickness = 0.12f)
        {
            RingFx ring = null;
            foreach (var r in _rings) if (!r.t.gameObject.activeSelf) { ring = r; break; }
            if (ring == null)
            {
                var go = new GameObject("Ring"); go.transform.SetParent(transform);
                go.AddComponent<MeshFilter>().sharedMesh = MeshKit.QuadXZ();
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Mats.Glow(Color.white, 1, thickness, true); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _rings.Add(ring = new RingFx { t = go.transform, r = mr });
            }
            ring.r.sharedMaterial.SetFloat("_Thickness", thickness);
            ring.t.position = p + Vector3.up * 0.06f; ring.age = 0; ring.life = life; ring.r0 = r0; ring.r1 = r1; ring.c = hdr;
            ring.t.localScale = new Vector3(r0 * 2, 1, r0 * 2); ring.t.gameObject.SetActive(true);
        }

        public void Lightning(Vector3 a, Vector3 b, Color hdr)
        {
            Arc arc = null;
            foreach (var x in _arcs) if (!x.lr.enabled) { arc = x; break; }
            if (arc == null)
            {
                var go = new GameObject("Arc"); go.transform.SetParent(transform);
                var lr = go.AddComponent<LineRenderer>(); lr.sharedMaterial = Mats.Particle(true, 0.9f, 1); lr.applyActiveColorSpace = true; lr.positionCount = 8; lr.useWorldSpace = true; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _arcs.Add(arc = new Arc { lr = lr });
            }
            arc.lr.startColor = arc.lr.endColor = Mats.Hot(hdr);
            float len = Vector3.Distance(a, b); var side = Vector3.Cross((b - a).normalized, Vector3.up);
            for (int i = 0; i < 8; i++)
            {
                float u = i / 7f; var p = Vector3.Lerp(a, b, u);
                if (i > 0 && i < 7) p += side * Random.Range(-0.18f, 0.18f) * len + Vector3.up * Random.Range(0, 0.1f) * len;
                arc.lr.SetPosition(i, p);
            }
            arc.age = 0; arc.life = 0.16f; arc.lr.enabled = true;
            Look.Flash(b, hdr, len * 1.5f, 1.2f, 0.15f); Emit(_glint, b, Vector3.zero, hdr, len * 0.35f, 0.2f, true);
        }
    }
}
