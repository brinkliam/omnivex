using System;
using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// THE HOLLOW MATRIARCH — Stage 1 boss. A colossal bell-jelly that nests in the central trench.
    /// Readable, skill-checked patterns: spore volleys with gaps to slip through, tentacle slams with filling telegraphs,
    /// brood summons. After every slam she's exhausted and her core opens - only then can you bite her.
    /// Phase two (below half health) adds a rotating spore spiral and quickens everything.
    /// </summary>
    public sealed class Matriarch : MonoBehaviour, IBoss
    {
        public PlayerCreature Player; public Ecosystem Eco; public CameraRig Rig; public AudioDirector Audio; public WorldBase Arena;
        public float Hp { get; private set; }
        public float MaxHp { get; private set; } = 1100;
        public float HealthMul = 1f, DamageTakenMul = 1f;   // Ascension / Boss Bane
        public Vector3 Position => transform.position;
        public float Radius { get; private set; } = 5f;
        public bool Active { get; private set; }
        public bool Exposed => _state == S.Exhausted;
        public int Phase => Hp < MaxHp * 0.5f ? 2 : 1;
        public event Action OnDefeated;
        public event Action OnIntroDone;
        public string Title => "THE JELLY QUEEN";

        enum S { Intro, Idle, VolleyTele, Volley, SlamTele, Slam, Exhausted, BroodTele, Spiral, Dying }
        S _state;
        float _t, _stateT, _biteCd, _flash, _sinkY, _warn, _yaw = 180, _tilt, _squash, _squashV, _open, _gone;
        int _cycle;
        Vector3 _pos;
        LifePart _bell, _core, _crown;
        /// <summary>One tentacle: a chain of beads that trails, and can rear up and hammer a marked spot.</summary>
        sealed class Arm { public readonly LifePart[] Seg = new LifePart[9]; public Vector3 Target; public float Use; public bool Slamming; }
        readonly List<Arm> _tentacles = new List<Arm>();
        readonly List<(Transform t, MeshRenderer r, Vector3 p)> _slams = new List<(Transform, MeshRenderer, Vector3)>();
        MaterialPropertyBlock _mpb;
        static readonly Color Pink = Palette.Hex(0xFF6AD5);

        public void Build()
        {
            _mpb = new MaterialPropertyBlock();
            _bell = new LifePart(transform, "mat_bell", Color.white, Color.white).At(new Vector3(0, 0.1f, 0));
            _crown = new LifePart(transform, "mat_crown", Color.white, Color.white).At(new Vector3(0, 0.1f, 0));
            _core = new LifePart(transform, "mat_core", Color.white, Color.white).At(new Vector3(0, 0.1f, 0), Vector3.zero, 0.3f);
            for (int i = 0; i < 12; i++)
            {
                var arm = new Arm();
                for (int s = 0; s < arm.Seg.Length; s++) arm.Seg[s] = new LifePart(transform, "mat_seg", Color.white, Color.white, null, s < 6);
                _tentacles.Add(arm);
            }
            gameObject.SetActive(false);
        }

        public void Summon(float playerRadius)
        {
            Radius = Mathf.Max(4.5f, playerRadius * 3.2f);
            MaxHp = FightBalance.MatriarchHp * HealthMul; Hp = MaxHp;   // a little softer: first boss most players meet
            _gone = 0; _warn = 0; _open = 0; _squash = _squashV = 0; _yaw = 180; _tilt = -16;
            foreach (var arm in _tentacles) { arm.Slamming = false; arm.Use = 0; }
            _pos = new Vector3(0, Arena.HeightAt(0, 0) - Radius, 0);
            transform.position = _pos; transform.localScale = Vector3.one * Radius * 2;
            gameObject.SetActive(true);
            Active = true;
            _state = S.Intro; _stateT = 0; _cycle = 0; _sinkY = 0;
            Audio?.Play("roar_1", 1f, 0.9f); Haptics.Thud();
            Rig.Shake(0.6f);
        }

        public void Despawn()
        {
            Active = false;
            foreach (var s in _slams) if (s.t != null) Destroy(s.t.gameObject);
            _slams.Clear();
            gameObject.SetActive(false);
        }

        void Go(S s) { _state = s; _stateT = 0; }

        void Update()
        {
            if (!Active) return;
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            _t += dt; _stateT += dt; _biteCd -= dt; _flash = Mathf.MoveTowards(_flash, 0, dt * 4); _warn = Mathf.MoveTowards(_warn, 0, dt * 4);
            var pp = Player.transform.position;
            float speedMul = Phase == 2 ? 1.3f : 1f;
            float hover = Arena.HeightAt(0, 0) + Radius * 0.55f;

            switch (_state)
            {
                case S.Intro:
                {
                    float u = Mathf.Clamp01(_stateT / 3.2f);
                    _pos.y = Mathf.Lerp(Arena.HeightAt(0, 0) - Radius, hover, Mathf.SmoothStep(0, 1, u));
                    Rig.Portrait(new Bounds(new Vector3(0, hover + Radius * 0.53f, 0), new Vector3(3.8f, 2.15f, 2.4f) * Radius), 34);   // the whole queen with her crown, from the sand up
                    if (_stateT > 0.6f && _stateT < 2.8f) { Rig.Shake(dt * 0.7f); if (UnityEngine.Random.value < dt * 9) { Fx.I.Bubbles(_pos + Vector3.up * Radius * 0.5f, 6, Radius * 0.12f, Radius * 0.7f); Fx.I.Dust(new Vector3(0, Arena.HeightAt(0, 0), 0), Radius * 0.7f, new Color(0.92f, 0.82f, 0.62f, 0.9f), 6, 1.4f); } }
                    if (_stateT > 2.5f && _stateT - dt <= 2.5f) { Audio?.Play("roar_1", 1f, 1.05f); _squashV += 6; Rig.Shake(0.4f); Fx.I.Ring(_pos, Palette.Hdr(Pink, 2.6f), Radius, Radius * 6, 0.9f, 0.05f); }
                    if (_stateT > 3.6f) { Rig.Cinematic(_pos, Radius * 5, 0); Go(S.Idle); OnIntroDone?.Invoke(); }
                    break;
                }
                case S.Idle:
                    Drift(pp, dt, 1.6f * speedMul);
                    if (_stateT > 1.6f / speedMul)
                    {
                        _cycle++;
                        int pick = _cycle % (Phase == 2 ? 4 : 3);
                        Go(pick == 0 ? S.BroodTele : pick == 1 ? S.VolleyTele : pick == 3 ? S.Spiral : S.SlamTele);
                        if (_state == S.SlamTele) PlaceSlams(pp);
                        if (_state == S.VolleyTele || _state == S.BroodTele) Audio?.Play("charge", 0.8f, _state == S.BroodTele ? 0.7f : 1f);
                    }
                    break;
                case S.VolleyTele:
                    Drift(pp, dt, 0.4f);
                    _warn = 0.25f + Mathf.Abs(Mathf.Sin(_stateT * 8)) * 0.3f;   // never faster than three times a second: she fills half the screen
                    if (_stateT > 1.0f / speedMul) Go(S.Volley);
                    break;
                case S.Volley:
                {
                    int rings = Phase == 2 ? 3 : 2;
                    int ring = (int)(_stateT / 0.55f);
                    if (ring < rings && _stateT - ring * 0.55f < dt * 1.01f) FireRing(ring);
                    if (_stateT > rings * 0.55f + 0.6f) Go(S.Idle);
                    break;
                }
                case S.SlamTele:
                {
                    float fill = Mathf.Clamp01(_stateT / (1.35f / speedMul));
                    foreach (var s in _slams) { _mpb.SetFloat("_Fill", fill); _mpb.SetColor("_Color", Palette.Hdr(Palette.Danger, 1 + fill * 0.6f)); s.r.SetPropertyBlock(_mpb); }
                    _sinkY = Mathf.Lerp(_sinkY, Radius * 0.12f, dt * 3); _warn = Mathf.Max(_warn, fill * 0.3f);
                    if (fill >= 1) Go(S.Slam);
                    break;
                }
                case S.Slam:
                {
                    float slamR = Radius * 0.55f;
                    foreach (var s in _slams)
                    {
                        Fx.I.Ring(s.p, Palette.Hdr(Palette.Danger, 3f), slamR * 0.3f, slamR * 1.4f, 0.5f);
                        Fx.I.Burst(s.p + Vector3.up, Palette.Hdr(Pink, 2.5f), 12, 8, 0.6f, 0.7f); Fx.I.Dust(s.p, slamR * 0.9f, new Color(0.94f, 0.84f, 0.64f, 0.95f), 14, 2.4f); Fx.I.Bubbles(s.p, 10, slamR * 0.2f, slamR * 0.6f);
                        Look.Flash(s.p + Vector3.up * 2, Palette.Danger, slamR * 3, 2.5f, 0.4f);
                        if ((new Vector3(pp.x, 0, pp.z) - new Vector3(s.p.x, 0, s.p.z)).magnitude < slamR + Player.Radius * 0.6f) Player.TakeDamage(32, s.p);
                        Eco.ForEachNear(s.p, slamR + 1, (c, d) => { if (c.Kind.Brain != Brain.Morsel) Eco.Damage(c, 80, false); });
                        Destroy(s.t.gameObject);
                    }
                    _slams.Clear();
                    Rig.Shake(0.55f); _squashV += 7; Haptics.Thud();
                    Audio?.Play("slam", 1f, 0.9f);
                    Go(S.Exhausted);
                    break;
                }
                case S.Exhausted:
                    _sinkY = Mathf.Lerp(_sinkY, -Radius * 0.35f, dt * 4);
                    if (_stateT > 5.0f / Mathf.Sqrt(speedMul)) { Go(S.Idle); }
                    break;
                case S.BroodTele:
                    _warn = Mathf.Abs(Mathf.Sin(_stateT * 8)) * 0.35f;
                    if (_stateT > 0.9f)
                    {
                        int n = Phase == 2 ? 3 : 2;
                        for (int i = 0; i < n; i++)
                        {
                            float a = i / (float)n * Mathf.PI * 2 + _t;
                            var at = _pos + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Radius * 0.9f;
                            var c = Eco.Spawn(Kinds.Brood, at, Player.Radius * 0.85f);
                            c.Vel = (at - _pos).normalized * 8;
                            Fx.I.Burst(at, Palette.Hdr(Palette.Of(Dna.Void), 2.5f), 12, 4, 0.5f, 0.6f, true);
                        }
                        Go(S.Idle);
                    }
                    break;
                case S.Spiral:
                {
                    Drift(pp, dt, 0.3f);
                    if (_stateT < 3.2f && ((int)(_stateT * 12) != (int)((_stateT - dt) * 12)))
                    {
                        for (int arm = 0; arm < 3; arm++)
                        {
                            float a = _stateT * 2.1f + arm * Mathf.PI * 2 / 3;
                            var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                            Projectiles.I.Spore(_pos + dir * Radius * 0.6f, dir, 9f, 12, 0.35f + Player.Radius * 0.12f);
                        }
                    }
                    if (_stateT > 3.8f) Go(S.Idle);
                    break;
                }
                case S.Dying:
                {
                    float u = _stateT / 2.6f;
                    Time.timeScale = Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(u * 1.2f));
                    if ((int)(_stateT * 6) != (int)((_stateT - dt) * 6))
                    {
                        var at = _pos + UnityEngine.Random.insideUnitSphere * Radius * 0.7f; Fx.I.Chomp(at, Vector3.up, Pink, Palette.Hex(0xFFD0F0), Radius * 0.42f, 1); Fx.I.Burst(at, Palette.Hdr(Pink, 3f), 10, 10, 0.8f, 0.8f);
                        Fx.I.Bubbles(at, 6, Radius * 0.12f, Radius * 0.4f); Audio?.Play("splash", 0.7f, UnityEngine.Random.Range(0.7f, 1.1f)); Haptics.Bump();
                    }
                    _gone = Mathf.Clamp01(u * 1.05f); _flash = Mathf.Max(_flash, 0.07f * Mathf.Abs(Mathf.Sin(_stateT * 8)));
                    Look.Glow(_pos + Vector3.up * Radius, Palette.Accent, Radius * 6, 1 + u * 3);
                    Rig.Cinematic(_pos, Radius * 4.2f, 1, 50);
                    Rig.Shake(dt * 0.6f);
                    if (u >= 1)
                    {
                        Time.timeScale = 1;
                        Fx.I.Ring(_pos, Palette.Hdr(Palette.Accent, 4f), Radius, Radius * 9, 1.4f, 0.06f);
                        Fx.I.Burst(_pos, Palette.Hdr(Palette.Accent, 4f), 60, 16, 1.2f, 1.6f); for (int i = 0; i < 4; i++) Fx.I.Chomp(_pos + UnityEngine.Random.insideUnitSphere * Radius * 0.4f, Vector3.up, Pink, Palette.Hex(0xFFD0F0), Radius * 0.7f, 1);
                        Fx.I.Confetti(_pos, Radius * 0.6f, 60); Fx.I.Stars(_pos, Feel.Gold, 22, Radius * 0.6f, Radius * 2.4f); Audio?.Play("win", 1f, 1f); Haptics.Thud();
                        for (int i = 0; i < 14; i++) Eco.SpawnMorsel(_pos + UnityEngine.Random.insideUnitSphere * Radius, Stages.BossPiece(1, 14), Dna.Void, Player.Radius * UnityEngine.Random.Range(0.2f, 0.34f));
                        Rig.Cinematic(_pos, Radius * 4, 0);
                        Despawn();
                        OnDefeated?.Invoke();
                    }
                    break;
                }
            }

            // body animation: she breathes, turns her furious face to the player, tips forward worn out when exhausted
            float pulse = Mathf.Sin(_t * 1.6f); bool acting = _state != S.Intro && _state != S.Dying, tired = _state == S.Exhausted;
            transform.position = new Vector3(_pos.x, acting ? hover + _sinkY + pulse * Radius * 0.04f : _pos.y, _pos.z);
            if (_state != S.Intro) _pos.y = transform.position.y;
            var face = pp - _pos; float wantYaw = _state == S.Intro ? 180 : tired || _state == S.Dying ? _yaw : _state == S.Spiral ? _yaw + dt * 160 : Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg;
            _yaw = Mathf.LerpAngle(_yaw, wantYaw, 1 - Mathf.Exp(-dt * (_state == S.Spiral ? 60 : 3.5f)));
            _tilt = Mathf.Lerp(_tilt, tired ? 6 : _state == S.Intro ? -26 : -18, 1 - Mathf.Exp(-dt * 4));
            transform.rotation = Quaternion.Euler(0, _yaw, 0);
            Spring.Step(ref _squash, ref _squashV, 0, 170, 9, dt, -0.3f, 0.3f);
            float slump = tired ? 0.13f : 0, wide = 1 + pulse * 0.035f + _squash * 0.5f + slump * 0.6f, tall = 1 - pulse * 0.045f - _squash - slump;
            var tip = Quaternion.Euler(_tilt, 0, tired ? Mathf.Sin(_t * 2.2f) * 4 : Mathf.Sin(_t * 0.9f) * 3); var seat = new Vector3(0, 0.1f, 0);
            float flash = _flash > 0.01f ? _flash : -_warn, hurt = Mathf.Clamp01(1 - Hp / MaxHp) * 0.35f; var fx = new Vector4(flash, _gone, hurt, Phase == 2 ? 0.5f + 0.4f * Mathf.Sin(_t * 6) : 0);
            _bell.T.localPosition = seat; _bell.T.localRotation = tip; _bell.T.localScale = new Vector3(wide, tall, wide);
            _bell.Anim.x = _t * 3.2f; _bell.Anim2.w = 0.05f; _bell.Fx = fx; _bell.Push();
            _crown.T.localPosition = seat + tip * new Vector3(0, 0.03f * Mathf.Abs(pulse) + Mathf.Max(0, -_squash) * 0.3f, 0); _crown.T.localRotation = tip * Quaternion.Euler(0, _t * 12, 0); _crown.T.localScale = new Vector3(wide, tall, wide);
            _crown.Fx = new Vector4(Mathf.Max(0, flash) * 0.5f, _gone, 0, 0.4f); _crown.Push();
            // her heart climbs out of the bell only while she is spent: that is the moment to bite
            _open = Mathf.MoveTowards(_open, tired ? 1 : 0, dt * (tired ? 2.6f : 4)); float rise = 1 - (1 - _open) * (1 - _open), beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(_t * 4.2f)), 6) * 0.09f * _open;
            _core.T.gameObject.SetActive(_open > 0.01f || _state == S.Dying);
            _core.T.localPosition = seat + tip * new Vector3(0, Mathf.Lerp(0.12f, 0.56f, rise), 0); _core.T.localRotation = tip * Quaternion.Euler(0, Mathf.Sin(_t * 1.7f) * 14, 0); _core.T.localScale = Vector3.one * (Mathf.Lerp(0.3f, 0.62f, rise) + beat);
            _core.Fx = new Vector4(_flash * 0.8f, _gone, 0, 0.5f + beat * 9); _core.Push();
            if (_open > 0.01f) Look.Glow(_core.T.position, Palette.Accent, Radius * 4, 1.5f * _open + beat * 6); else Look.Glow(transform.position + Vector3.up * Radius * 0.3f, Pink, Radius * 3, 0.7f + _warn * 2.5f);
            AnimateTentacles(dt);

            if (_state != S.Intro && _state != S.Dying) ContactWithPlayer(pp);
        }

        void Drift(Vector3 target, float dt, float speed)
        {
            var to = target - _pos; to.y = 0;
            var want = _pos + to.normalized * Mathf.Min(to.magnitude - Radius * 1.4f, speed * dt);
            if (to.magnitude > Radius * 1.6f) _pos = new Vector3(want.x, _pos.y, want.z);
            var flat = new Vector2(_pos.x, _pos.z);
            if (flat.magnitude > 30) { flat = flat.normalized * 30; _pos.x = flat.x; _pos.z = flat.y; }
        }

        void PlaceSlams(Vector3 pp)
        {
            var lead = Player.Velocity; lead.y = 0;
            var spots = new[] { pp, pp + lead * 0.9f, pp + Quaternion.Euler(0, 120, 0) * Vector3.forward * Radius * 0.8f + lead * 0.3f };
            int n = Phase == 2 ? 3 : 2;
            for (int i = 0; i < n; i++)
            {
                var p = Arena.Clamp(spots[i], 2); p.y = Arena.HeightAt(p.x, p.z) + 0.15f;
                var go = new GameObject("SlamTelegraph");
                go.transform.position = p; go.transform.localScale = new Vector3(Radius * 1.1f, 1, Radius * 1.1f);
                go.AddComponent<MeshFilter>().sharedMesh = MeshKit.QuadXZ();
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Mats.Paint(Palette.Danger, 2);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _slams.Add((go.transform, mr, p));
                // the nearest free tentacle rears up over the mark, so you can see the blow coming
                Arm best = null; float near = 999;
                for (int k = 0; k < _tentacles.Count; k++)
                {
                    if (_tentacles[k].Slamming) continue;
                    float a = ArmAngle(k); var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var d = p - _pos; d.y = 0; float ang = Vector3.Angle(dir, d); if (ang < near) { near = ang; best = _tentacles[k]; }
                }
                if (best != null) { best.Slamming = true; best.Target = p; }
            }
            Audio?.Play("charge", 0.9f, 0.6f);
        }

        void FireRing(int ring)
        {
            int count = 18 + Phase * 4;
            float gapAt = UnityEngine.Random.Range(0, Mathf.PI * 2);
            float offset = ring * 0.17f;
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2 + offset;
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, gapAt * Mathf.Rad2Deg)) < 26) continue;   // the gap to slip through
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Projectiles.I.Spore(_pos + dir * Radius * 0.6f + Vector3.down * Radius * 0.2f, dir, 7.5f + ring, 14, 0.38f + Player.Radius * 0.12f);
            }
            Audio?.Play("spit", 1f, 0.55f);
            _flash = 0.15f;
        }

        /// <summary>Where the player's mouth meets her.</summary>
        Vector3 Teeth() => Vector3.Lerp(Player.MouthPoint, _pos, 0.25f) + Vector3.up * Player.Radius * 0.6f;

        void ContactWithPlayer(Vector3 pp)
        {
            var to = pp - _pos; to.y = 0;
            float d = to.magnitude;
            float reach = Radius * 0.62f + Player.Radius * 0.8f;
            if (d > reach) return;
            if (Exposed)
            {
                if (_biteCd <= 0)
                {
                    _biteCd = 0.4f;
                    float dmg = FightBalance.BossBite(FightBalance.OpenBite, Player.Genome.Current.Bite, Player.Radius);
                    Damage(dmg, true);
                    Player.Body.Swallow(0.5f);
                    Fx.I.Absorb(_pos + Vector3.up * Radius * 0.2f, Player.MouthPoint, Palette.Hdr(Palette.Accent, 2.5f), 8, 0.6f);
                    Feel.I?.BossBite(Teeth(), dmg * DamageTakenMul, Feel.Hit.Open, Palette.Hex(0xFF6FC0));
                }
            }
            else if (Player.Dashing && _biteCd <= 0)
            {
                // dash-bite: rams into her armour for about half damage without getting hurt, then bounces off
                _biteCd = 0.35f;
                float dmg = FightBalance.BossBite(FightBalance.DashBite, Player.Genome.Current.Bite, Player.Radius); Damage(dmg, true);
                Feel.I?.BossBite(Teeth(), dmg * DamageTakenMul, Feel.Hit.Dash, Pink); Audio?.Play("boing", 0.4f, UnityEngine.Random.Range(0.8f, 1f));
                Player.transform.position += to.normalized * (reach - d);
            }
            else
            {
                // pushing against her armour still nibbles her, at the price of a sting
                if (_biteCd <= 0 && Vector3.Dot(Player.Velocity, to) < -d) { _biteCd = 0.6f; float dmg = FightBalance.BossBite(FightBalance.TouchBite, Player.Genome.Current.Bite, Player.Radius); Damage(dmg, true); Feel.I?.BossBite(Teeth(), dmg * DamageTakenMul, Feel.Hit.Touch, Pink); }
                Player.TakeDamage(8, _pos);
                var push = to.normalized * (reach - d);
                Player.transform.position += push;
            }
        }

        /// <summary>External damage (acid, volt). Always lands in full.</summary>
        public void Damage(float amount, bool bite = false)
        {
            if (!Active || _state == S.Dying || _state == S.Intro) return;
            amount *= DamageTakenMul;
            int phaseBefore = Phase;
            Hp -= amount;
            _flash = Mathf.Max(_flash, bite ? 0.14f : 0.05f); if (bite) _squashV += 4;   // a glint, not a white wall
            if (Phase == 2 && phaseBefore == 1)
            {
                Audio?.Play("roar_1", 1f, 1.2f); Haptics.Thud();
                Rig.Shake(0.5f);
                Fx.I.Ring(_pos, Palette.Hdr(Pink, 3f), Radius, Radius * 4, 0.8f);
            }
            if (Hp <= 0)
            {
                Hp = 0;
                foreach (var s in _slams) if (s.t != null) Destroy(s.t.gameObject);
                _slams.Clear();
                Projectiles.I.ClearHostile();
                Go(S.Dying);
                Audio?.Play("roar_1", 1f, 0.7f);
            }
        }

        public bool HitTest(Vector3 p, float r, float dmg)
        {
            if (!Active) return false;
            var d = p - _pos; d.y = 0;
            if (d.magnitude > Radius * 0.6f + r) return false;
            Damage(dmg);
            return true;
        }

        public Vector3? AimPoint(Vector3 from, float range)
        {
            if (!Active || _state == S.Intro || _state == S.Dying) return null;
            return (from - _pos).magnitude < range + Radius * 0.6f ? _pos : (Vector3?)null;
        }

        float ArmAngle(int i) => i / (float)_tentacles.Count * Mathf.PI * 2 - _yaw * Mathf.Deg2Rad;

        void AnimateTentacles(float dt)
        {
            // a slam: rear up while the mark fills, whip down in its last tenth
            float fill = _state == S.SlamTele ? Mathf.Clamp01(_stateT / (1.35f / (Phase == 2 ? 1.3f : 1f))) : 1, lift = fill < 0.2f ? fill * 5 : fill < 0.87f ? 1 + (fill - 0.2f) * 0.3f : Mathf.Pow((1 - fill) / 0.13f, 1.6f) * 1.2f;
            for (int i = 0; i < _tentacles.Count; i++)
            {
                var arm = _tentacles[i]; var segs = arm.Seg; float a = ArmAngle(i);
                bool busy = arm.Slamming && (_state == S.SlamTele || _state == S.Slam || _state == S.Exhausted && _stateT < 0.45f);
                if (arm.Slamming && !busy) arm.Slamming = false;
                arm.Use = Mathf.MoveTowards(arm.Use, busy ? 1 : 0, dt * (busy ? 3.4f : 2.2f)); float use = Mathf.SmoothStep(0, 1, arm.Use);
                var anchor = transform.position + new Vector3(Mathf.Cos(a), 0.02f, Mathf.Sin(a)) * Radius * 0.84f;
                var prev = anchor; var fx = new Vector4(_flash > 0.01f ? _flash : -_warn * (busy ? 1.6f : 0.6f), _gone, 0, 0);
                for (int s = 0; s < segs.Length; s++)
                {
                    float sway = Mathf.Sin(_t * 1.8f + i * 0.7f - s * 0.5f), size = 0.13f - s * 0.009f;
                    var dir = new Vector3(Mathf.Cos(a) * (0.25f + s * 0.08f) + Mathf.Cos(a + 1.57f) * sway * 0.35f, -1f, Mathf.Sin(a) * (0.25f + s * 0.08f) + Mathf.Sin(a + 1.57f) * sway * 0.35f).normalized;
                    var p = prev + dir * Radius * 0.15f;
                    float floor = Arena.HeightAt(p.x, p.z) + size * Radius * 0.8f;
                    if (p.y < floor) p.y = floor;
                    prev = p;
                    if (use > 0.001f)
                    {
                        float u = (s + 1f) / segs.Length; var q = Vector3.Lerp(anchor, arm.Target + Vector3.up * Radius * 0.12f, u) + Vector3.up * (Mathf.Sin(u * 2.1f) * Radius * 1.5f * lift);
                        p = Vector3.Lerp(p, q, use); size = Mathf.Lerp(size, 0.12f + u * u * 0.12f, use);   // the tip swells into a club
                    }
                    segs[s].T.position = p; segs[s].T.localScale = Vector3.one * size; segs[s].Fx = fx; segs[s].Push();
                }
            }
        }
    }
}
