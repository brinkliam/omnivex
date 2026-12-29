using System;
using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// THE BASTION — Stage 2 boss. Harrowgate's last answer: a four-legged siege fortress that marches out of Fort
    /// Harrow. Readable patterns:
    ///   - Sweep laser: a thin aiming line, then a beam that sweeps and cuts through buildings. Dash through it.
    ///   - Barrage: artillery rings land around you; afterwards the reactor overheats and its armour opens. Bite it.
    ///   - Stomp: a shockwave ring rolls outward. Dash through the wavefront (dashing grants brief invulnerability).
    /// Phase two (below half) adds hunter drones and quickens everything.
    /// </summary>
    public sealed class Bastion : MonoBehaviour, IBoss
    {
        public PlayerCreature Player; public Ecosystem Eco; public CameraRig Rig; public AudioDirector Audio; public Town Town;
        public float Hp { get; private set; }
        public float MaxHp { get; private set; } = 2600;
        public float Radius { get; private set; } = 10;
        public bool Active { get; private set; }
        public Vector3 Position => _pos;
        public string Title { get; private set; } = "THE TANK CRAB";
        public float HealthMul = 1f, DamageTakenMul = 1f;   // Ascension / Boss Bane
        float _baseHp = 2600, _tempo = 1f, _sizeMul = 2.8f;

        /// <summary>
        /// Each world sends its own boss with its own body: 2 the Bastion (a four-legged siege walker), 3 the Aegis Mech
        /// (a two-legged battle mech), 4 the Magma Titan (a molten rock colossus), 5 the Star King (a crowned eye on a throne of light).
        /// They share the same readable patterns (beam, barrage, stomp, drones) at a higher tempo with more armour.
        /// </summary>
        public void Configure(int stage)
        {
            (string title, uint core, float hp, float tempo, float size) v = stage switch
            {
                3 => ("THE MEGA MECH", 0x5CF4FFu, 3400f, 1.12f, 3.0f),
                4 => ("THE MAGMA TITAN", 0xFFA02Au, 4300f, 1.22f, 3.2f),
                5 => ("THE STAR KING", 0x7AFFEAu, 5400f, 1.32f, 3.4f),
                _ => ("THE TANK CRAB", 0xFFB43Cu, 2600f, 1f, 2.8f),
            };
            Title = v.title; _baseHp = v.hp; _tempo = v.tempo; _sizeMul = v.size;
            _coreHot = Palette.Hex(v.core); _stage = stage >= 3 && stage <= 5 ? stage : 2;
            Use(_stage);
        }
        int _stage = 2;
        public bool Exposed => _state == S.Overheated;
        public int Phase => Hp < MaxHp * 0.5f ? 2 : 1;
        public event Action OnDefeated;
        public event Action OnIntroDone;

        enum S { Intro, Idle, LaserTele, Laser, Barrage, Overheated, StompTele, Stomp, Drones, Dying }
        S _state;
        float _t, _stateT, _flash, _warn, _biteCd, _laserAngle, _laserFrom, _stompR, _gone, _squash, _squashV, _open, _spin, _step;
        int _cycle;
        Vector3 _pos;
        float _heading;
        Transform _turret, _reactor;
        Color _coreHot = Palette.Warning;
        LineRenderer _beam, _beamGlow;

        /// <summary>One boss body: the sculpted parts the shared patterns animate (turret aims, plates open over the core, legs swing).</summary>
        sealed class Body
        {
            public GameObject Root; public LifePart Turret, Core, PlateL, PlateR, Ring; public readonly LifePart[] Legs = new LifePart[4]; public readonly List<LifePart> All = new List<LifePart>();
            public Vector3 RestL, RestR, Open; public float Hover, CoreSize, Swing = 22, Bob = 0.03f; public Vector3 TurretAt;
        }
        readonly Body[] _bodies = new Body[6];
        Body _b;

        void Use(int stage)
        {
            for (int i = 2; i <= 5; i++) _bodies[i].Root.SetActive(i == stage);
            _b = _bodies[stage]; _turret = _b.Turret.T; _reactor = _b.Core.T;
            _b.PlateL.T.localPosition = _b.RestL; _b.PlateR.T.localPosition = _b.RestR;
            _b.Core.A = _stage == 5 ? Color.white : _coreHot;
        }

        public void Build()
        {
            // 2: Fort Harrow's crab-tank    3: Kessler's neon giant    4: a volcano that woke up    5: a singing star-god
            var b = NewBody(2, "b2_hull", "b2_turret", new Vector3(0, 1.45f, 0.05f), "b_core", new Vector3(0, 1.1f, -0.85f), 0.45f, "b2_plate", new Vector3(0.16f, 1.1f, -0.95f), 0.32f);
            Limbs(b, "b2_leg", new Vector3(0.62f, 0.86f, 0.55f), new Vector3(0.62f, 0.86f, -0.55f));
            b = NewBody(3, "b3_torso", "b3_pods", new Vector3(0, 2.3f, -0.1f), "b_core", new Vector3(0, 1.8f, 0.28f), 0.42f, "b3_plate", new Vector3(0.145f, 1.8f, 0.42f), 0.3f); b.Swing = 30; b.Bob = 0.05f;
            Pair(b, "b3_leg", new Vector3(0.32f, 1.1f, 0), 0, 1); Pair(b, "b3_arm", new Vector3(0.72f, 1.95f, 0), 2, 3);
            b = NewBody(4, "b4_body", "b4_crater", new Vector3(0, 1.8f, -0.3f), "b_core", new Vector3(0, 1.1f, 0.82f), 0.5f, "b4_plate", new Vector3(0.2f, 1.1f, 1.0f), 0.42f); b.Swing = 18;
            Limbs(b, "b4_leg", new Vector3(0.8f, 1.0f, 0.62f), new Vector3(0.8f, 1.0f, -0.6f));
            b = NewBody(5, "b5_shell", "b5_crown", new Vector3(0, 2.05f, -0.1f), "b5_eye", new Vector3(0, 1.35f, 0.5f), 0.74f, "b5_lid", new Vector3(0.2f, 1.35f, 0.86f), 0.4f); b.Hover = 1.2f; b.Swing = 14;
            Limbs(b, "b5_tendril", new Vector3(0.3f, 0.75f, 0.25f), new Vector3(0.3f, 0.75f, -0.35f));
            b.Ring = Add(b, "b5_ring", new Vector3(0, 1.3f, 0));
            Use(2);

            _beam = MakeBeam(1, 0.9f); _beamGlow = MakeBeam(1, 0.3f);
            gameObject.SetActive(false);
        }

        LineRenderer MakeBeam(float shape, float soft)
        {
            var go = new GameObject("Beam"); go.transform.SetParent(transform, false); var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Mats.Particle(true, soft, shape); lr.applyActiveColorSpace = true; lr.positionCount = 2; lr.useWorldSpace = true; lr.enabled = false; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return lr;
        }

        LifePart Add(Body b, string model, Vector3 p, float size = 1, bool mirror = false)
        {
            var part = new LifePart(b.Root.transform, model, _coreHot, Color.white).At(p); part.T.localScale = new Vector3(mirror ? -size : size, size, size); b.All.Add(part);
            return part;
        }

        Body NewBody(int stage, string hull, string turret, Vector3 turretAt, string core, Vector3 coreAt, float coreSize, string plate, Vector3 plateAt, float open)
        {
            var b = _bodies[stage] = new Body { Root = new GameObject("Body" + stage), TurretAt = turretAt, CoreSize = coreSize, Open = new Vector3(open, 0, 0) }; b.Root.transform.SetParent(transform, false);
            Add(b, hull, Vector3.zero); b.Turret = Add(b, turret, turretAt); b.Core = Add(b, core, coreAt, coreSize);
            b.RestR = plateAt; b.RestL = new Vector3(-plateAt.x, plateAt.y, plateAt.z); b.PlateR = Add(b, plate, b.RestR); b.PlateL = Add(b, plate, b.RestL, 1, true);
            return b;
        }

        /// <summary>Four legs: 0 front left, 1 back left, 2 front right, 3 back right.</summary>
        void Limbs(Body b, string model, Vector3 front, Vector3 back)
        {
            for (int i = 0; i < 4; i++) { var p = i % 2 == 0 ? front : back; bool left = i < 2; if (left) p.x = -p.x; b.Legs[i] = Add(b, model, p, 1, left); }
        }

        void Pair(Body b, string model, Vector3 at, int left, int right) { b.Legs[left] = Add(b, model, new Vector3(-at.x, at.y, at.z), 1, true); b.Legs[right] = Add(b, model, at); }

        public void Summon(float playerRadius)
        {
            Radius = Mathf.Max(9f, playerRadius * _sizeMul);
            MaxHp = _baseHp * HealthMul; Hp = MaxHp;
            // march in from the direction of Fort Harrow, but start close enough to be on screen within seconds
            var pp = Player.transform.position;
            var toBase = Town.BaseCenter - pp; toBase.y = 0;
            var dir = toBase.sqrMagnitude > 1 ? toBase.normalized : Vector3.forward;
            _pos = Town.Clamp(pp + dir * (26 + Radius * 1.6f), Radius); _pos.y = 0;
            var to = Player.transform.position - _pos; _heading = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            transform.localScale = Vector3.one * Radius;
            _gone = 0; _warn = 0; _open = 0; _squash = _squashV = 0; _step = 0;
            gameObject.SetActive(true);
            var root = _b.Root.transform; root.localPosition = Vector3.zero; root.localRotation = Quaternion.identity; root.localScale = Vector3.one; _turret.localRotation = Quaternion.identity;
            transform.SetPositionAndRotation(_pos, Quaternion.Euler(0, Rig.Yaw + 180, 0)); _shape = CameraRig.Measure(root);
            Active = true;
            Go(S.Intro); _cycle = 0; _phase2Pending = false;
            Roar(0.95f);
        }

        /// <summary>Every boss has a voice of its own.</summary>
        void Roar(float pitch) { Audio?.Play("roar_" + _stage, 1f, pitch); Haptics.Thud(); }

        public void Despawn() { Active = false; BeamOff(); gameObject.SetActive(false); }
        void BeamOff() { _beam.enabled = false; _beamGlow.enabled = false; }

        void Go(S s)
        {
            _state = s; _stateT = 0;
            if (s != S.LaserTele && s != S.Laser) BeamOff();   // a beam never outlives its attack
        }

        bool _phase2Pending;   // phase 2 began while the reactor was open: summon the drones once the window closes

        void Update()
        {
            if (!Active) return;
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            _t += dt; _stateT += dt; _biteCd -= dt; _flash = Mathf.MoveTowards(_flash, 0, dt * 4); _warn = Mathf.MoveTowards(_warn, 0, dt * 4);
            float spd = (Phase == 2 ? 1.3f : 1f) * _tempo;
            var pp = Player.transform.position;
            var to = pp - _pos; to.y = 0;
            float dist = to.magnitude;
            bool walking = false;

            switch (_state)
            {
                case S.Intro:
                    // it stomps in, turns to you and roars with its heart open: all of it in the picture, and everybody knows what to bite
                    if (_stateT < 1.4f) walking = Walk(to, dist, dt, 5f, 18 + Radius);
                    else { float face = Rig.Yaw + 180; walking = Mathf.Abs(Mathf.DeltaAngle(_heading, face)) > 5; _heading = Mathf.MoveTowardsAngle(_heading, face, dt * 190); }
                    Rig.Portrait(new Bounds(_pos + _shape.center + Vector3.up * (Radius * _hover * 0.2f), _shape.size), 30);
                    if (_stateT > 0.5f && _stateT < 4) Rig.Shake(dt * 0.4f);
                    if (_stateT > 2.6f && _stateT - dt <= 2.6f) { Roar(1f); _squashV += 6; Rig.Shake(0.5f); Fx.I.Ring(_pos, Palette.Hdr(_coreHot, 2.4f), Radius, Radius * 5, 0.9f, 0.05f); }
                    if (_stateT > 4.6f) { Rig.Cinematic(_pos, Radius * 4, 0); Go(S.Idle); OnIntroDone?.Invoke(); }
                    break;
                case S.Idle:
                    walking = Walk(to, dist, dt, 3.2f * spd, 14 + Radius);
                    if (_stateT > 1.5f / spd)
                    {
                        _cycle++;
                        int pick = _cycle % (Phase == 2 ? 4 : 3);
                        if (pick == 1) { Go(S.LaserTele); Audio?.Play("charge", 0.9f, 1.2f); }
                        else if (pick == 2) Go(S.Barrage);
                        else if (pick == 3) Go(S.Drones);
                        else { Go(S.StompTele); Audio?.Play("charge", 1f, 0.5f); }
                    }
                    break;
                case S.LaserTele:
                {
                    _laserAngle = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    _laserFrom = _laserAngle - 40;
                    AimBeam(_laserFrom, 0.12f, Palette.Hdr(Palette.Danger, 1.5f)); _warn = Mathf.Max(_warn, 0.15f + 0.25f * Mathf.Abs(Mathf.Sin(_stateT * 8)));
                    if (_stateT > 1.2f / spd) { Go(S.Laser); Audio?.Play("laser", 0.9f, 1f); }
                    break;
                }
                case S.Laser:
                {
                    float u = _stateT / 1.7f;
                    float ang = Mathf.Lerp(_laserFrom, _laserFrom + 80, u);
                    var dir = AimBeam(ang, 0.9f + Mathf.Sin(_t * 60) * 0.15f, Palette.Hdr(Palette.Danger, 4f));
                    var origin = _pos + Vector3.up * Radius * 1.2f;
                    // beam damage along the line
                    var rel = pp - origin; rel.y = 0;
                    float along = Vector3.Dot(rel, dir);
                    if (along > 0 && (rel - dir * along).magnitude < 1.2f + Player.Radius * 0.6f) Player.TakeDamage(14, origin + dir * along);
                    if ((int)(_stateT * 10) != (int)((_stateT - dt) * 10))
                        for (int i = 1; i < 6; i++) Town.DamageStructures(new Vector3(origin.x, 0, origin.z) + dir * i * 8, 2.5f, 120, Instigator.Enemy);
                    if (_stateT % 0.1f < dt) { var at = new Vector3(origin.x, 0.4f, origin.z) + dir * Mathf.Min(60, along > 0 ? along : 30); Fx.I.Burst(at, Palette.Hdr(Palette.Warning, 3f), 3, 6, 0.8f, 0.3f); Fx.I.Dust(at, 1.6f, new Color(0.85f, 0.78f, 0.72f, 0.8f), 3, 2f); }
                    Rig.Shake(dt * 0.3f);
                    if (along > 0) Look.Glow(origin + dir * Mathf.Min(along, 40), Palette.Danger, 9 + Radius, 2.2f);
                    if (u >= 1) { BeamOff(); Go(S.Idle); }
                    break;
                }
                case S.Barrage:
                {
                    _turret.localRotation = Quaternion.Euler(-35, 0, 0);
                    if (_stateT < dt * 1.01f)
                    {
                        int n = Phase == 2 ? 8 : 6;
                        for (int i = 0; i < n; i++)
                        {
                            float a = i / (float)n * Mathf.PI * 2 + _t;
                            float r = i == 0 ? 0 : 5 + Player.Radius * 2;
                            Projectiles.I.Strike(pp + Player.Velocity * 0.8f + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, 1.6f + i * 0.08f, 3 + Player.Radius * 0.6f, 18);
                        }
                        Fx.I.Burst(_turret.position + Vector3.up * Radius * 0.3f, Palette.Hdr(_coreHot, 3f), 30, 12, Radius * 0.1f, 0.5f); _squashV += 6; Look.Flash(_turret.position + Vector3.up * Radius * 0.5f, _coreHot, Radius * 4, 3, 0.35f);
                        Audio?.Play("boom", 0.8f, 1.2f); Audio?.Play("missile", 0.8f, 0.8f);
                    }
                    if (_stateT > 2.2f) { Go(S.Overheated); Audio?.Play("vent", 1f, 0.8f); }
                    break;
                }
                case S.Overheated:
                    _turret.localRotation = Quaternion.Slerp(_turret.localRotation, Quaternion.Euler(20, 0, 0), dt * 3);
                    if (UnityEngine.Random.value < dt * 20) Fx.I.Burst(_reactor.position + Vector3.up * Radius * 0.3f, new Color(0.7f, 0.7f, 0.75f, 1), 2, 3, Radius * 0.12f, 1.2f, true);
                    if (_stateT > 3.8f / Mathf.Sqrt(spd)) { if (_phase2Pending) { _phase2Pending = false; Go(S.Drones); } else Go(S.Idle); }
                    break;
                case S.StompTele:
                    transform.position = _pos + Vector3.up * Mathf.Sin(Mathf.Clamp01(_stateT / 0.9f) * Mathf.PI * 0.5f) * Radius * 0.25f;
                    _warn = 0.2f + Mathf.Abs(Mathf.Sin(_stateT * 8)) * 0.35f; _squash = -0.12f * Mathf.Clamp01(_stateT * 3);
                    if (_stateT > 0.9f / spd) { Go(S.Stomp); _stompR = Radius * 0.5f; Rig.Shake(0.6f); _squashV += 11; Look.Flash(_pos + Vector3.up * 2, _coreHot, Radius * 5, 3, 0.5f); Fx.I.Dust(_pos, Radius * 0.9f, new Color(0.90f, 0.82f, 0.72f, 0.95f), 22, 2.6f); Haptics.Thud(); Audio?.Play("slam", 1f, 0.7f); }
                    break;
                case S.Stomp:
                {
                    float prev = _stompR;
                    _stompR += dt * (22 + Radius);
                    if ((int)(_stateT * 12) != (int)((_stateT - dt) * 12)) Fx.I.Ring(_pos, Palette.Hdr(Palette.Warning, 3f), prev, _stompR, 0.25f, 0.05f);
                    if (dist + Player.Radius * 0.5f > prev && dist - Player.Radius * 0.5f < _stompR) Player.TakeDamage(20, _pos);
                    Town.DamageStructures(_pos, _stompR, 30 * dt, Instigator.Enemy);
                    if (_stompR > Radius * 4.5f) Go(S.Idle);
                    break;
                }
                case S.Drones:
                    for (int i = 0; i < 3; i++) { var h = Kinds.HunterFor(_stage); var c = Eco.Spawn(h, _pos + Vector3.up * 3 + UnityEngine.Random.insideUnitSphere * Radius, h.Size); c.Cooldown = 2 + i; c.Summoned = true; }
                    Audio?.Play("zap", 0.8f, 0.7f);
                    Go(S.Idle);
                    break;
                case S.Dying:
                {
                    float u = _stateT / 3f;
                    Time.timeScale = Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(u * 1.2f));
                    if ((int)(_stateT * 7) != (int)((_stateT - dt) * 7))
                    {
                        var at = _pos + Vector3.up * Radius + UnityEngine.Random.insideUnitSphere * Radius; Fx.I.Boom(at, Radius * 0.24f, _stage == 5 ? Palette.Hex(0xFF9AE8) : Palette.Hex(0xFFA23A));
                        Fx.I.Chips(at, _b.All[0].A, _coreHot, 8, Radius * 2.2f, Radius * 0.09f, 1.4f); Audio?.Play("boom", 0.75f, UnityEngine.Random.Range(0.85f, 1.3f)); Haptics.Bump();
                    }
                    transform.position = _pos + Vector3.down * Radius * 0.4f * u;
                    transform.rotation = Quaternion.Euler(u * 12, _heading, u * 8);
                    _gone = Mathf.Clamp01(u - 0.15f); _flash = Mathf.Max(_flash, 0.07f * Mathf.Abs(Mathf.Sin(_stateT * 8))); Look.Glow(_pos + Vector3.up * Radius, _coreHot, Radius * 5, 1 + u * 3);
                    Rig.Cinematic(_pos + Vector3.up * Radius, Radius * 4, 1, 45);
                    Rig.Shake(dt * 0.6f);
                    if (u >= 1)
                    {
                        Time.timeScale = 1;
                        Fx.I.Ring(_pos, Palette.Hdr(Palette.Warning, 4f), Radius, Radius * 8, 1.4f, 0.06f);
                        Fx.I.Burst(_pos + Vector3.up * Radius, Palette.Hdr(Palette.Warning, 4f), 60, 18, Radius * 0.2f, 1.6f); Fx.I.Boom(_pos + Vector3.up * Radius * 0.6f, Radius * 0.9f, _coreHot);
                        Fx.I.Confetti(_pos + Vector3.up * Radius, Radius * 0.6f, 70); Fx.I.Stars(_pos + Vector3.up * Radius, Feel.Gold, 26, Radius * 0.7f, Radius * 2.6f); Audio?.Play("win", 1f, 1f); Haptics.Thud();
                        for (int i = 0; i < 14; i++) Eco.SpawnMorsel(_pos + UnityEngine.Random.insideUnitSphere * Radius, Stages.BossPiece(Player.Stage, 14), Dna.Alloy, Player.Radius * UnityEngine.Random.Range(0.2f, 0.34f));
                        Rig.Cinematic(_pos, Radius * 4, 0);
                        Despawn();
                        OnDefeated?.Invoke();
                    }
                    break;
                }
            }

            if (_state != S.StompTele && _state != S.Dying) transform.position = _pos;
            if (_state != S.Dying) transform.rotation = Quaternion.Euler(0, _heading, 0);
            if (_state != S.Barrage && _state != S.Overheated && _state != S.Dying)
            {
                var local = Quaternion.Inverse(transform.rotation) * to;
                float yaw = _state == S.Intro ? 0 : Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                _turret.localRotation = Quaternion.Slerp(_turret.localRotation, Quaternion.Euler(0, Mathf.Clamp(yaw, -100, 100), 0), dt * 3);
            }
            if (_hover > 0 && _state != S.StompTele && _state != S.Dying) transform.position = _pos + Vector3.up * Radius * (_hover * 0.2f + Mathf.Sin(_t * 1.6f) * 0.06f);
            Pose(dt, spd, walking);
            if (_state != S.Intro && _state != S.Dying) Contact(pp, dist);
        }

        float _hover => _b.Hover;
        Bounds _shape;   // how big it is, seen from the front

        /// <summary>Moves every part: gait, breathing, the shutters over the core, hit flashes and battle damage.</summary>
        void Pose(float dt, float spd, bool walking)
        {
            var b = _b; bool open = Exposed || (_state == S.Intro && _stateT > 2.3f && _stateT < 4.2f), floats = b.Hover > 0; float before = _step;
            if (walking) _step += dt * 4 * spd;
            Spring.Step(ref _squash, ref _squashV, 0, 150, 9, dt, -0.25f, 0.25f);
            float breath = Mathf.Sin(_t * (open ? 6 : 2.2f)) * (open ? 0.02f : 0.012f), hop = walking && !floats ? Mathf.Abs(Mathf.Sin(_step)) * b.Bob : 0;
            b.Root.transform.localScale = new Vector3(1 + _squash * 0.5f - breath, 1 - _squash + breath, 1 + _squash * 0.5f - breath);
            b.Root.transform.localPosition = new Vector3(0, hop, 0); b.Root.transform.localRotation = Quaternion.Euler(open ? 5 + Mathf.Sin(_t * 9) * 1.2f : 0, 0, walking && !floats ? Mathf.Sin(_step) * 2.2f : 0);
            // legs: a diagonal gait while walking, settled while standing, slow drift for the one that floats
            for (int i = 0; i < 4; i++)
            {
                float phase = i == 0 || i == 3 ? 0 : Mathf.PI, swing = floats ? Mathf.Sin(_t * 1.7f + i * 1.4f) * b.Swing : walking ? Mathf.Sin(_step + phase) * b.Swing : 0;
                b.Legs[i].T.localRotation = Quaternion.Slerp(b.Legs[i].T.localRotation, Quaternion.Euler(swing, 0, 0), dt * 9);
            }
            if (walking && !floats && (int)(_step / Mathf.PI) != (int)(before / Mathf.PI)) { Rig.Shake(0.08f); Fx.I.Dust(_pos, Radius * 0.55f, new Color(0.90f, 0.82f, 0.72f, 0.9f), 9, 1.6f); Audio?.At("slam", _pos, 0.35f, 1.5f); }
            // shutters slide apart and the heart swells and burns: bite here, now
            _open = Mathf.MoveTowards(_open, open ? 1 : 0, dt * (open ? 4 : 3)); float o = Mathf.SmoothStep(0, 1, _open), beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(_t * 4.6f)), 6) * _open;
            b.PlateL.T.localPosition = b.RestL - b.Open * o; b.PlateR.T.localPosition = b.RestR + b.Open * o; b.PlateL.T.localRotation = Quaternion.Euler(0, 24 * o * Mathf.Sign(b.RestL.z), 0); b.PlateR.T.localRotation = Quaternion.Euler(0, -24 * o * Mathf.Sign(b.RestL.z), 0);
            b.Core.T.localScale = Vector3.one * b.CoreSize * (1 + 0.16f * o + 0.13f * beat);
            if (b.Ring != null) { _spin += dt * (open ? 25 : 70 * spd); b.Ring.T.localRotation = Quaternion.Euler(Mathf.Sin(_t * 0.7f) * 10, _spin, Mathf.Cos(_t * 0.6f) * 10); }
            float hurt = Mathf.Clamp01(1 - Hp / MaxHp), rage = Phase == 2 ? 0.45f + 0.35f * Mathf.Sin(_t * 6) : 0, flash = _flash > 0.01f ? _flash : -_warn; var fx = new Vector4(flash, _gone, hurt * 0.75f, rage);
            foreach (var p in b.All) { p.Fx = p == b.Core ? new Vector4(flash * 0.6f, _gone, 0, rage + o * 0.8f + beat * 1.2f) : fx; p.Anim.x = _t * 3; p.Anim2.w = floats ? 0.14f : 0; p.Anim.y = 0.05f; p.Push(); }
            Look.Glow(_reactor.position, _coreHot, Radius * 3, 0.6f + 2f * o + beat);
            if (hurt > 0.5f && UnityEngine.Random.value < dt * 5) Fx.I.Burst(_pos + Vector3.up * Radius * 1.4f + UnityEngine.Random.insideUnitSphere * Radius * 0.5f, new Color(0.3f, 0.28f, 0.32f, 1), 1, 1.5f, Radius * 0.22f, 1.4f, true);
        }

        bool Walk(Vector3 to, float dist, float dt, float speed, float keep)
        {
            float target = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            _heading = Mathf.MoveTowardsAngle(_heading, target, dt * 40);
            if (dist <= keep) return false;
            var fwd = Quaternion.Euler(0, _heading, 0) * Vector3.forward;
            _pos += fwd * speed * dt;
            _pos = Town.Clamp(_pos, Radius);
            Town.DamageStructures(_pos, Radius * 0.9f, 400 * dt, Instigator.Enemy);   // it walks through the town
            return true;
        }

        Vector3 AimBeam(float angleDeg, float width, Color hdr)
        {
            var dir = Quaternion.Euler(0, angleDeg, 0) * Vector3.forward;
            var origin = _pos + Vector3.up * Radius * 1.2f;
            _beam.enabled = true;
            _beam.SetPosition(0, origin + dir * Radius * 0.9f);
            _beam.SetPosition(1, new Vector3(origin.x, 1, origin.z) + dir * 70);
            _beam.widthMultiplier = width; _beam.startColor = _beam.endColor = Mats.Hot(Color.Lerp(hdr, Palette.Hdr(Color.white, hdr.maxColorComponent), 0.45f));
            _beamGlow.enabled = width > 0.5f; _beamGlow.SetPosition(0, _beam.GetPosition(0)); _beamGlow.SetPosition(1, _beam.GetPosition(1)); _beamGlow.widthMultiplier = width * 3.2f; _beamGlow.startColor = _beamGlow.endColor = Mats.Hot(Palette.Hdr(hdr, 0.5f));
            return dir;
        }

        /// <summary>Where the player's mouth meets the boss.</summary>
        Vector3 Teeth() => Vector3.Lerp(Player.MouthPoint, _pos + Vector3.up * Radius * 0.4f, 0.25f) + Vector3.up * Player.Radius * 0.5f;

        void Contact(Vector3 pp, float dist)
        {
            float reach = Radius * 0.9f + Player.Radius * 0.8f;
            if (dist > reach) return;
            if (Exposed)
            {
                if (_biteCd > 0) return;
                _biteCd = 0.35f;
                float dmg = FightBalance.GuardianOpenBite * Player.Genome.Current.Bite * (0.5f + Player.Radius * 0.35f); Damage(dmg, true);
                Player.Body.Swallow(0.5f);
                Fx.I.Absorb(_reactor.position, Player.MouthPoint, Palette.Hdr(_coreHot, 2.5f), 8, 0.8f);
                Feel.I?.BossBite(Teeth(), dmg * DamageTakenMul, Feel.Hit.Open, _coreHot);
            }
            else if (Player.Dashing && _biteCd <= 0)
            {
                // dash-bite through the armour: about half damage, no hurt, bounce off
                _biteCd = 0.35f;
                float dmg = FightBalance.GuardianDashBite * Player.Genome.Current.Bite * (0.5f + Player.Radius * 0.35f); Damage(dmg, true);
                var bounce = (pp - _pos); bounce.y = 0;
                Feel.I?.BossBite(Teeth(), dmg * DamageTakenMul, Feel.Hit.Dash, _b.All[0].A); Fx.I.Chips(Teeth(), _b.All[0].A, Color.white, 8, Player.Radius * 6, Player.Radius * 0.2f); Audio?.Play("clang", 0.6f, UnityEngine.Random.Range(0.92f, 1.1f));
                Player.transform.position += bounce.normalized * (reach - dist);
            }
            else
            {
                if (_biteCd <= 0 && Vector3.Dot(Player.Velocity, _pos - pp) > dist) { _biteCd = 0.6f; float dmg = FightBalance.GuardianTouchBite * Player.Genome.Current.Bite * (0.5f + Player.Radius * 0.35f); Damage(dmg, true); Feel.I?.BossBite(Teeth(), dmg * DamageTakenMul, Feel.Hit.Touch, _b.All[0].A); }
                Player.TakeDamage(8, _pos);
                var push = (pp - _pos); push.y = 0;
                Player.transform.position += push.normalized * (reach - dist);
            }
        }

        public void Damage(float amount, bool bite = false)
        {
            if (!Active || _state == S.Dying || _state == S.Intro) return;
            if (!Exposed && !bite) amount *= 0.75f;
            amount *= DamageTakenMul;
            int before = Phase;
            Hp -= amount;
            _flash = Mathf.Max(_flash, bite ? 0.14f : 0.05f); if (bite) _squashV += 3.5f;
            if (Phase == 2 && before == 1)
            {
                Roar(1.15f); Rig.Shake(0.5f); Fx.I.Ring(_pos, Palette.Hdr(Palette.Danger, 2.6f), Radius, Radius * 5, 0.8f, 0.06f);
                BeamOff();
                // never cut the player's damage window short: keep the reactor open (and give back a little time), drones after
                if (Exposed) { _phase2Pending = true; _stateT = Mathf.Min(_stateT, 1.5f); }
                else Go(S.Drones);
            }
            if (Hp <= 0) { Hp = 0; BeamOff(); Projectiles.I.ClearHostile(); Go(S.Dying); Roar(0.7f); }
        }

        public bool HitTest(Vector3 p, float r, float dmg)
        {
            if (!Active) return false;
            var d = p - _pos; d.y = 0;
            if (d.magnitude > Radius * 0.85f + r) return false;
            Damage(dmg);
            return true;
        }

        public Vector3? AimPoint(Vector3 from, float range)
        {
            if (!Active || _state == S.Intro || _state == S.Dying) return null;
            return (from - _pos).magnitude < range + Radius ? _pos + Vector3.up * Radius * 0.6f : (Vector3?)null;
        }
    }
}
