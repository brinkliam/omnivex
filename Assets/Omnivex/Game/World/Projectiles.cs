using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// Pooled projectiles. Player: acid globs and railspine slugs. Enemies: Matriarch spores, rifle bullets, homing
    /// missiles, and artillery strikes that land on a filling ground telegraph.
    /// </summary>
    public sealed class Projectiles : MonoBehaviour
    {
        public static Projectiles I { get; private set; }
        public Ecosystem Eco; public PlayerCreature Player; public WorldBase Arena; public AudioDirector Audio; public CameraRig Rig;
        public System.Func<Vector3, float, float, bool> HitBoss;   // (pos, radius, damage) -> hit?

        /// <summary>Which world's shells rain down: bombs, rockets, lava rocks or star shards.</summary>
        public int Stage = 1;
        static string Shell(int stage) => stage switch { 3 => "rocket", 4 => "shot_lava", 5 => "shot_shard", _ => "shot_shell" };

        enum Kind { Acid, Spore, Bullet, Missile, Bolt }
        static readonly string[] Models = { "shot_acid", "shot_spore", "shot_bullet", "rocket", "shot_bolt" };
        /// <summary>What flies at you fits its world: nobody in space has built a gun or a rocket, so suns throw fireballs and meteors glowing stones (grey ones look like food).</summary>
        static string Model(Kind kind, int stage) => stage >= 5 && (kind == Kind.Missile || kind == Kind.Bullet) ? "shot_lava" : Models[(int)kind];
        static readonly Color[] Lights = { new Color(0.6f, 1f, 0.2f), new Color(1f, 0.2f, 0.4f), new Color(1f, 0.8f, 0.3f), new Color(1f, 0.5f, 0.1f), new Color(0.4f, 0.8f, 1f) };
        sealed class P { public LifePart part; public Transform t; public Vector3 pos, vel; public float dmg, r, life, spin; public bool hostile, alive; public Kind kind; }
        readonly List<P> _list = new List<P>();
        sealed class StrikeFx { public Vector3 pos; public float t, delay, radius, dmg; public Transform decal; public MeshRenderer mr; public LifePart shell; public bool alive, comes; }
        readonly List<StrikeFx> _strikes = new List<StrikeFx>();
        MaterialPropertyBlock _mpb;

        public void Init() { I = this; _mpb = new MaterialPropertyBlock(); }

        P Get(Kind kind)
        {
            P p = null;
            foreach (var x in _list) if (!x.alive) { p = x; break; }
            if (p == null)
            {
                p = new P { part = new LifePart(transform, Model(kind, Stage), Color.white, Color.white, null, false) { Detail = 1 } };
                p.t = p.part.T; _list.Add(p);
            }
            p.part.SetModel(Model(kind, Stage));
            p.kind = kind; p.alive = true; p.spin = Random.Range(0f, 360f);
            p.t.gameObject.SetActive(true);
            return p;
        }

        public void Spit(Vector3 from, Vector3 to, float speed, float dmg, float r)
        {
            var p = Get(Kind.Acid);
            var dir = to - from; dir.y = 0;
            p.pos = from; p.vel = dir.normalized * speed; p.dmg = dmg; p.r = Mathf.Max(0.12f, r); p.life = 1.6f; p.hostile = false;
        }

        public void Slug(Vector3 from, Vector3 to, float dmg, float r)
        {
            var p = Get(Kind.Bolt);
            var dir = to - from; dir.y = 0;
            p.pos = from; p.vel = dir.normalized * 34; p.dmg = dmg; p.r = Mathf.Max(0.2f, r); p.life = 1.2f; p.hostile = false;
            Fx.I.Burst(from, Palette.Hdr(Palette.Of(Dna.Alloy), 3f), 6, 6, r, 0.25f);
        }

        public void Spore(Vector3 from, Vector3 dir, float speed, float dmg, float r)
        {
            var p = Get(Kind.Spore);
            dir.y = 0;
            p.pos = from; p.vel = dir.normalized * speed; p.dmg = dmg; p.r = r; p.life = 6f; p.hostile = true;
        }

        public void Bullet(Vector3 from, Vector3 dir, float speed, float dmg)
        {
            var p = Get(Kind.Bullet);
            dir.y = 0;
            p.pos = from + Vector3.up * 0.4f; p.vel = dir.normalized * speed; p.dmg = dmg; p.r = Stage >= 5 ? 0.3f : 0.16f; p.life = 2.2f; p.hostile = true;
            if (Audio != null && Player != null && (from - Player.transform.position).sqrMagnitude < 900) Audio.Play(Stage >= 5 ? "swish" : "gun", Stage >= 5 ? 0.35f : 0.25f, Random.Range(0.9f, 1.15f));
        }

        public void Missile(Vector3 from, float dmg)
        {
            var p = Get(Kind.Missile);
            var dir = Player.transform.position - from; dir.y = 0;
            p.pos = from; p.vel = dir.normalized * 6; p.dmg = dmg; p.r = 0.35f; p.life = 5f; p.hostile = true;
            Audio?.At("missile", from, 0.6f);
        }

        /// <summary>Artillery: a ground ring fills for `delay` seconds, then the shell lands.</summary>
        public void Strike(Vector3 at, float delay, float radius, float dmg, string shell = null)
        {
            StrikeFx s = null;
            foreach (var x in _strikes) if (!x.alive) { s = x; break; }
            if (s == null)
            {
                var go = new GameObject("StrikeTelegraph"); go.transform.SetParent(transform);
                go.AddComponent<MeshFilter>().sharedMesh = MeshKit.QuadXZ();
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Mats.Paint(Palette.Danger, 2);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                s = new StrikeFx { decal = go.transform, mr = mr, shell = new LifePart(transform, Shell(Stage), Color.white, Color.white) };
                _strikes.Add(s);
            }
            s.comes = shell != null;   // a shooting star streaks across the screen instead of dropping out of the sky
            s.shell.SetModel(shell ?? Shell(Stage)); s.shell.T.localScale = Vector3.one * Mathf.Clamp(radius * (s.comes ? 0.95f : 0.55f), 1.2f, 7f); s.shell.T.gameObject.SetActive(false);
            at = Arena.Clamp(at, 2); at.y = Arena.HeightAt(at.x, at.z) + 0.2f;
            s.pos = at; s.t = 0; s.delay = delay; s.radius = radius; s.dmg = dmg; s.alive = true;
            s.decal.position = at; s.decal.localScale = new Vector3(radius * 2, 1, radius * 2);
            s.decal.gameObject.SetActive(true);
        }

        public void ClearHostile()
        {
            foreach (var p in _list) if (p.alive && p.hostile) Kill(p);
            foreach (var s in _strikes) if (s.alive) { s.alive = false; s.decal.gameObject.SetActive(false); s.shell.T.gameObject.SetActive(false); }
        }
        public void ClearAll() { foreach (var p in _list) if (p.alive) Kill(p); ClearHostile(); }

        void Kill(P p) { p.alive = false; p.t.gameObject.SetActive(false); }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            foreach (var p in _list)
            {
                if (!p.alive) continue;
                p.life -= dt;
                if (p.kind == Kind.Missile && Player.IsAlive)
                {
                    var to = Player.transform.position - p.pos; to.y = 0;
                    p.vel = Vector3.RotateTowards(p.vel, to.normalized * 13, dt * 1.6f, dt * 6);
                    if (Random.value < dt * 36) { Fx.I.Burst(p.pos - p.vel.normalized * p.r, Palette.Hdr(Palette.Warning, 2.5f), 1, 0.6f, 0.4f, 0.3f); Fx.I.Burst(p.pos - p.vel.normalized * p.r * 2, new Color(0.75f, 0.72f, 0.78f, 1), 1, 0.4f, 0.45f, 0.7f, true); }
                }
                if (p.kind == Kind.Bullet && Stage >= 5 && Random.value < dt * 24) Fx.I.Burst(p.pos, Palette.Hdr(Palette.Warning, 2.2f), 1, 0.5f, 0.3f, 0.3f);
                p.pos += p.vel * dt;
                float ground = Arena.HeightAt(p.pos.x, p.pos.z) + p.r * 2 + 0.3f;
                p.pos.y = Mathf.Lerp(p.pos.y, ground, dt * (p.kind == Kind.Missile ? 1.2f : 5));
                p.t.position = p.pos;
                bool blob = p.kind == Kind.Acid || p.kind == Kind.Spore; float size = p.r * (p.kind == Kind.Missile ? 3.4f : p.kind == Kind.Bullet ? 3f : 2.5f), wob = blob ? Mathf.Sin(Time.time * 18 + p.spin) * 0.12f : 0;
                p.t.localScale = new Vector3(1 + wob, 1 - wob, (p.kind == Kind.Bullet && Stage < 5) || p.kind == Kind.Bolt ? 2.2f : 1f) * size; p.spin += dt * (p.kind == Kind.Spore ? 260 : p.kind == Kind.Bolt ? 700 : 90);
                if (p.vel.sqrMagnitude > 0.01f) p.t.rotation = Quaternion.LookRotation(p.vel) * Quaternion.Euler(0, 0, p.spin);
                if (p.kind != Kind.Bullet || Stage >= 5) Look.Glow(p.pos, Lights[(int)p.kind], 1.5f + p.r * 7, 0.9f);
                if (p.life <= 0 || new Vector2(p.pos.x, p.pos.z).magnitude > Arena.Bound + 1) { Kill(p); continue; }
                if (p.hostile)
                {
                    var d = Player.transform.position - p.pos; d.y = 0;
                    if (Player.IsAlive && d.magnitude < Player.Radius * 0.9f + p.r)
                    {
                        Player.TakeDamage(p.dmg, p.pos);
                        if (p.kind == Kind.Missile) { Fx.I.Boom(p.pos, 0.5f + p.r * 2, Palette.Warning); Audio?.Play("boom", 0.6f, 1.25f); Rig?.Shake(0.15f); }
                        else Fx.I.Burst(p.pos, Palette.Hdr(Palette.Danger, 2f), 6, 4, p.r * 2, 0.5f);
                        Kill(p);
                    }
                    else if (p.kind != Kind.Spore && Arena.HitStructure(p.pos, p.r, p.kind == Kind.Missile ? p.dmg * 2 : 0, Instigator.Enemy)) Kill(p);
                }
                else
                {
                    bool hit = false;
                    // plain loop: no closure allocated per projectile per frame
                    var live = Eco.Live;
                    for (int k = live.Count - 1; k >= 0 && !hit; k--)
                    {
                        var c = live[k];
                        if (!c.Alive || c.Digest >= 0 || c.Kind.Brain == Brain.Ally || c.Kind.Brain == Brain.Morsel) continue;
                        float dx = c.Pos.x - p.pos.x, dz = c.Pos.z - p.pos.z, rr = c.Radius + p.r;
                        if (dx * dx + dz * dz < rr * rr) { hit = true; Eco.Damage(c, p.dmg); }
                    }
                    if (!hit && HitBoss != null) hit = HitBoss(p.pos, p.r, p.dmg);
                    if (!hit) hit = Arena.HitStructure(p.pos, p.r, p.kind == Kind.Bolt ? p.dmg * 1.5f : p.dmg * 0.5f, Instigator.Player);
                    if (hit)
                    {
                        var col = p.kind == Kind.Bolt ? Palette.Of(Dna.Alloy) : Palette.Of(Dna.Toxin);
                        Fx.I.Burst(p.pos, Palette.Hdr(col, 2.5f), 10, 3, p.r * 1.2f, 0.5f, p.kind == Kind.Acid);
                        Kill(p);
                    }
                }
            }

            foreach (var s in _strikes)
            {
                if (!s.alive) continue;
                s.t += dt;
                float u = Mathf.Clamp01(s.t / s.delay);
                _mpb.SetFloat("_Fill", u);
                _mpb.SetColor("_Color", Palette.Hdr(Stage >= 5 ? Color.Lerp(Palette.Danger, Palette.Warning, 0.65f) : Palette.Danger, 1 + u * 0.7f));   // plain red drowns in a pink nebula
                s.mr.SetPropertyBlock(_mpb);
                // the shell itself comes into view for the last half second, so the hit never feels random
                float left = s.delay - s.t, flight = s.comes ? 1.1f : 0.6f; bool show = left < flight && u < 1; if (s.shell.T.gameObject.activeSelf != show) s.shell.T.gameObject.SetActive(show);
                if (show)
                {
                    float h = left / flight * (16 + s.radius * 6); var at = s.pos + (s.comes ? new Vector3(h * 1.05f, h * 0.7f, h * 0.55f) : new Vector3(h * 0.35f, h, h * 0.2f)); s.shell.T.position = at;
                    s.shell.T.rotation = Quaternion.LookRotation(s.pos - at + Vector3.down * 0.01f) * Quaternion.Euler(0, 0, s.comes ? 0 : s.t * 240); if (s.comes) Look.Glow(at, Palette.Warning, s.radius * 3.2f, 1.1f);
                    if (Random.value < dt * 40) Fx.I.Burst(at, Palette.Hdr(Palette.Warning, 2f), 1, 1, s.radius * 0.3f, 0.35f);
                }
                if (u < 1) continue;
                s.alive = false; s.decal.gameObject.SetActive(false);
                Fx.I.Boom(s.pos + Vector3.up * 0.4f, s.radius * 0.7f, Stage >= 5 ? Palette.Hex(0xFF8AE0) : Palette.Hex(0xFFA23A)); Fx.I.Dust(s.pos, s.radius, new Color(0.90f, 0.82f, 0.72f, 0.9f), 10, 2.2f);
                Audio?.At("boom", s.pos, 0.8f);
                if (Player != null && (Player.transform.position - s.pos).magnitude < s.radius + Player.Radius * 0.5f) { Player.TakeDamage(s.dmg, s.pos); Rig?.Shake(0.35f); }
                Eco.ForEachNear(s.pos, s.radius + 1, (c, d) => { if (c.Kind.Brain != Brain.Morsel && !c.Kind.Military) Eco.Damage(c, 60, false, feeds: false); });
                Arena.DamageStructures(s.pos, s.radius, s.dmg * 3, Instigator.Enemy);
            }
        }
    }
}
