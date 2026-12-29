using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// Thermal vents in the Vent Field. A readable telegraph fills, then the vent erupts, scalding anything on it -
    /// including predators you lure across. Small creatures fear them; giants shrug them off.
    /// </summary>
    public sealed class Hazards : MonoBehaviour
    {
        public WorldBase Arena; public Ecosystem Eco; public PlayerCreature Player; public AudioDirector Audio;
        sealed class Vent { public Vector3 p; public float timer, tele; public Transform decal; public MeshRenderer mr; }
        readonly List<Vent> _vents = new List<Vent>();
        const float VentRadius = 2.6f;
        static readonly Color Ember = Palette.Hex(0xFF7A22);
        MaterialPropertyBlock _mpb;

        public void Build()
        {
            _mpb = new MaterialPropertyBlock();
            foreach (var old in _vents) if (old.decal != null) Destroy(old.decal.gameObject);
            _vents.Clear();
            var rng = new Rng(Arena.Seed ^ 0x77);
            foreach (var s in Arena.VentSpots)
            {
                var v = new Vent { p = new Vector3(s.x, Arena.HeightAt(s.x, s.y), s.y), timer = rng.Range(2f, 9f) };
                var go = new GameObject("VentTelegraph"); go.transform.SetParent(transform);
                go.transform.position = v.p + Vector3.up * 0.12f;
                go.transform.localScale = new Vector3(VentRadius * 2, 1, VentRadius * 2);
                go.AddComponent<MeshFilter>().sharedMesh = MeshKit.QuadXZ();
                v.mr = go.AddComponent<MeshRenderer>(); v.mr.sharedMaterial = Mats.Paint(Palette.Warning, 2);
                v.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                v.decal = go.transform;
                _vents.Add(v);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            foreach (var v in _vents)
            {
                v.timer -= dt;
                if (v.timer > 0 && v.timer < 1.4f) v.tele = 1 - v.timer / 1.4f; else if (v.timer > 0) v.tele = 0;
                _mpb.SetFloat("_Fill", v.tele);
                var tint = Palette.Warning; tint.a = 0.35f + v.tele * 0.65f; _mpb.SetColor("_Color", tint);
                v.mr.SetPropertyBlock(_mpb);
                if ((v.p - Player.transform.position).sqrMagnitude < 1600)
                {
                    Look.Glow(v.p + Vector3.up * 1.2f, Palette.Warning, 7, 0.5f + v.tele * 2.5f + Mathf.Sin(Time.time * 3 + v.p.x) * 0.2f);
                    if (v.tele > 0 && Random.value < dt * 50 * v.tele) Fx.I.Burst(v.p + Vector3.up * 1.3f, Palette.Hdr(Ember, 1.5f), 1, 2 + v.tele * 4, 0.16f, 0.9f);
                    else if (Random.value < dt * 3) Fx.I.Bubbles(v.p + Vector3.up * 1.3f, 1, 0.3f, 0.3f);
                }
                if (v.timer <= 0) Erupt(v);
            }
        }

        void Erupt(Vent v)
        {
            v.timer = Random.Range(6.5f, 10f);
            v.tele = 0;
            Fx.I.Boom(v.p + Vector3.up * 0.6f, VentRadius * 0.55f, Palette.Hex(0xFF9A3A)); Fx.I.Bubbles(v.p + Vector3.up, 26, 0.55f, VentRadius * 0.5f);
            Fx.I.Burst(v.p + Vector3.up * 0.5f, Palette.Hdr(Palette.Hex(0xFF6A3A), 1.2f), 12, 8, 0.8f, 1.2f, true);
            Fx.I.Ring(v.p, Palette.Hdr(Palette.Warning, 2.5f), 0.5f, VentRadius * 1.3f, 0.5f); Look.Flash(v.p + Vector3.up * 1.5f, Palette.Warning, 12, 3.5f, 0.5f);
            float dToPlayer = (Player.transform.position - v.p).magnitude;
            if (dToPlayer < 28) Audio?.At("vent", v.p, 0.8f);
            if (dToPlayer < VentRadius + Player.Radius * 0.5f) Player.TakeDamage(26f / Mathf.Max(1, Player.Radius * 0.9f), v.p);
            Eco.ForEachNear(v.p, VentRadius + 1, (c, d) =>
            {
                if (c.Kind.Brain == Brain.Morsel || c.Kind.Brain == Brain.Ally) return;
                if (d < VentRadius + c.Radius * 0.5f) Eco.Damage(c, 45, false);
            });
        }
    }
}
