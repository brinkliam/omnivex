using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// Strings of plankton, laid out in arcs, rings and waves like the coins of a running game. One crumb is worth next to nothing, but they pop one after
    /// the other up a scale, they lead the way to the next meal, and a finished string earns a small cheer. There is always one within sight, so there is
    /// never a moment without something to do.
    /// </summary>
    public sealed class Crumbs : MonoBehaviour
    {
        sealed class Crumb { public LifePart P; public Vector3 At, From; public float Born, Fly; public byte State; }   // 0 gone, 1 there, 2 on its way into the mouth
        sealed class Line { public readonly List<Crumb> C = new List<Crumb>(12); public Vector3 Mid; public int Count, Got; public float Size, Value, Age; public Dna Dna; }

        const int Lines = 7, Longest = 11;
        public PlayerCreature Player; public WorldBase World;
        /// <summary>Only the pond has them for now: the other worlds are full of small things to eat.</summary>
        public bool On;
        readonly List<Line> _lines = new List<Line>(); Rng _rng = new Rng(5); float _t, _spin; int _fresh;

        float Reach => 7.5f + Player.Radius * 8;

        public void BeginRun(int seed) { _rng = new Rng(seed * 13 + 5); foreach (var l in _lines) Drop(l); _fresh = Lines; _spin = _rng.Range(0f, 6.28f); }

        void Drop(Line l) { foreach (var c in l.C) { c.State = 0; c.P.T.gameObject.SetActive(false); } l.Count = l.Got = 0; }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || Player == null) return; _t += dt;
            bool plays = On && Player.IsAlive && Player.Controllable;
            if (!On) { foreach (var l in _lines) if (l.Count > 0) Drop(l); return; }
            var me = Player.transform.position; float r = Player.Radius, reach = Reach; var mouth = Player.MouthPoint;
            while (_lines.Count < Lines) { var l = new Line(); for (int i = 0; i < Longest; i++) { var p = new LifePart(transform, "crumb", Color.white, Color.white, Mats.Gooey(), false); p.T.gameObject.SetActive(false); l.C.Add(new Crumb { P = p }); } _lines.Add(l); }
            for (int n = 0; n < _lines.Count; n++)
            {
                var l = _lines[n];
                if (l.Count == 0 || Flat(l.Mid - me) > reach * 1.75f) { Lay(l, me, r, reach); continue; }
                l.Age += dt; bool any = false;
                for (int i = 0; i < l.C.Count; i++)
                {
                    var c = l.C[i]; if (c.State == 0) continue; any = true;
                    if (c.State == 2)
                    {
                        c.Fly += dt / 0.13f; float e = Mathf.Min(1, c.Fly); c.P.T.position = Vector3.Lerp(c.From, mouth, e * e); c.P.T.localScale = Vector3.one * l.Size * (1.15f - 0.55f * e);
                        if (e >= 1) { c.State = 0; c.P.T.gameObject.SetActive(false); }
                        continue;
                    }
                    float grow = Mathf.Clamp01((l.Age - i * 0.05f) * 4); float bob = Mathf.Sin(_t * 3.1f - i * 0.7f);
                    c.P.T.position = c.At + Vector3.up * bob * l.Size * 0.22f; c.P.T.localScale = Vector3.one * l.Size * (Tw.Back(grow) + bob * 0.07f);
                    if (!plays || grow < 1) continue;
                    var d = c.At - mouth; d.y = 0; if (d.sqrMagnitude > (r * 1.05f + 0.25f) * (r * 1.05f + 0.25f)) continue;
                    c.State = 2; c.Fly = 0; c.From = c.P.T.position; l.Got++;
                    Player.Nibble(c.From, l.Value, l.Dna, l.Got - 1, l.Got == l.Count);
                }
                if (!any) l.Count = 0;
            }
        }

        static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);

        /// <summary>Lay a new string somewhere around the player: the first ones in plain sight, later ones just outside the picture, mostly ahead.</summary>
        void Lay(Line l, Vector3 me, float r, float reach)
        {
            Drop(l); bool early = _fresh > 0; _fresh--; l.Age = 0; l.Size = 0.27f * Mathf.Pow(r, 0.72f) + 0.03f; l.Value = Genome.ValueOf(r * 0.13f);
            for (int tries = 0; tries < 10; tries++)
            {
                var v = Player.Velocity; float ahead = v.sqrMagnitude > 0.5f && _rng.Chance(0.6f) ? Mathf.Atan2(v.z, v.x) + _rng.Range(-0.9f, 0.9f) : (_spin += 2.4f), dist = reach * (early ? _rng.Range(0.28f, 0.95f) : _rng.Range(0.95f, 1.35f));
                var mid = me + new Vector3(Mathf.Cos(ahead), 0, Mathf.Sin(ahead)) * dist; if (Flat(mid) > World.Bound - 3) continue;
                bool crowded = false; foreach (var o in _lines) if (o != l && o.Count > 0 && Flat(o.Mid - mid) < reach * 0.42f) crowded = true; if (crowded && tries < 8) continue;
                l.Mid = mid; l.Dna = World.ZoneAt(mid).Primary; if (l.Dna == Dna.Void) l.Dna = Dna.Flesh;
                int kind = _rng.Range(0, 4), n = kind == 1 ? 8 : _rng.Range(6, Longest); float step = r * 1.15f + 0.28f, turn = _rng.Range(0f, 6.28f), bend = _rng.Range(-1f, 1f);
                var col = Color.Lerp(Palette.Of(l.Dna), Color.white, 0.18f); var dir = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)); var side = new Vector3(-dir.z, 0, dir.x);
                for (int i = 0; i < n; i++)
                {
                    float u = i - (n - 1) * 0.5f; Vector3 p;
                    if (kind == 1) { float a = i / (float)n * Mathf.PI * 2; p = mid + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * step * 1.35f; }           // a ring
                    else if (kind == 2) p = mid + dir * u * step + side * Mathf.Sin(u * 0.95f) * step * 0.95f;                                                    // a wave
                    else p = mid + dir * u * step + side * (bend * u * u * 0.085f) * step;                                                                      // an arc
                    if (Flat(p) > World.Bound - 1 || World.BlockedByRock(new Vector2(p.x, p.z), l.Size) || World.IsHot(p)) continue;
                    p.y = World.HeightAt(p.x, p.z) + r * 0.55f + l.Size * 0.5f;
                    var c = l.C[l.Count++]; c.At = p; c.State = 1; c.P.A = col; c.P.Push(); c.P.T.position = p; c.P.T.localScale = Vector3.zero; c.P.T.gameObject.SetActive(true);
                }
                if (l.Count >= 4) return; Drop(l);
            }
        }
    }
}
