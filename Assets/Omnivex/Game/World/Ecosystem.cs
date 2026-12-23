using System;
using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// Spawns, thinks for, and recycles every critter. Sizes are spawned relative to the player, so there is always
    /// something to eat and something to fear - and yesterday's predator becomes today's meal as you grow.
    /// </summary>
    public sealed class Ecosystem : MonoBehaviour
    {
        public WorldBase Arena;
        public PlayerCreature Player;
        public readonly List<Critter> Live = new List<Critter>();
        readonly Dictionary<string, Stack<Critter>> _pool = new Dictionary<string, Stack<Critter>>();
        readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();
        Rng _rng;
        float _spawnTimer, _gulperTimer = 40f;
        public bool SpawningEnabled = true;
        public float PreyTarget = 58, PredatorScale = 1f;
        /// <summary>Seconds at the start of a pond run during which predators and lancers ignore you (time to learn the controls).</summary>
        public float PredatorGrace;
        /// <summary>Stage 1 only: false = the micro world (cells, germs, amoebas), true = the fish world (fish, shrimp, jellies, eels).</summary>
        public bool FishPhase;
        public int Stage = 1;
        static readonly uint[] Clothes = { 0xD4574A, 0x4A7AD4, 0xE0C04A, 0x5AB46A, 0xB45AD4, 0xE08A4A, 0xDADADA };
        static readonly uint[] Paints = { 0xC23A3A, 0x3A6AC2, 0xE0E0E0, 0x2A2A30, 0xE0B03A, 0x3AA07A };
        public event Action<Critter> OnKilled;          // by the player's weapons
        public int Allies { get; private set; }

        public void Init(int seed) { _rng = new Rng(seed ^ 0x5151); }

        // ------------------------------------------------------------------ spawning

        public Critter Spawn(CritterKind k, Vector3 pos, float radius)
        {
            if (!_pool.TryGetValue(k.Id, out var stack)) _pool[k.Id] = stack = new Stack<Critter>();
            var c = stack.Count > 0 ? stack.Pop() : CritterFactory.Build(k, transform);
            c.Go.SetActive(true);
            c.Radius = radius; c.MaxHp = c.Hp = Mathf.Max(1, k.HpPerArea * radius * radius);
            c.Pos = Arena.Resolve(pos, radius); c.Pos.y = Arena.HeightAt(c.Pos.x, c.Pos.z) + radius * 0.9f;
            c.Vel = Vector3.zero; c.Heading = _rng.Range(0, 360f); c.Wander = _rng.Range(0, 100f);
            c.T = _rng.Range(0, 10f); c.Cooldown = _rng.Range(0.5f, 2f); c.State = 0; c.StateTimer = 0; c.Flash = 0;
            c.Alive = true; c.Digest = -1; c.Dna = k.Dna; c.Value = k.Value; c.Stun = 0; c.Life = k.Brain == Brain.Ally ? 45f : k.Brain == Brain.Morsel ? 30f : -1; c.Elite = false; c.Summoned = false;
            c.Age = 0;
            c.Root.position = c.Pos; c.Root.localScale = Vector3.zero;
            if (c.Segments != null) for (int i = 0; i < c.Segments.Length; i++) { c.Segments[i].position = c.Pos; c.Segments[i].localScale = Vector3.one * (0.75f - i * 0.08f); }
            SetFx(c, 0, 0);
            if (k == Kinds.Townsfolk || k == Kinds.Car)
            {
                var rd = c.Renderers[0];
                rd.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", Palette.Hex(k == Kinds.Car ? Paints[_rng.Range(0, Paints.Length)] : Clothes[_rng.Range(0, Clothes.Length)]));
                rd.SetPropertyBlock(_mpb);
            }
            Live.Add(c);
            if (k.Brain == Brain.Ally) Allies++;
            return c;
        }

        public Critter SpawnMorsel(Vector3 pos, float value, Dna dna)
        {
            float r = Mathf.Sqrt(value / 3.5f);
            var c = Spawn(Kinds.Morsel, pos, Mathf.Max(0.08f, r));
            c.Dna = dna; c.Value = value;
            c.Vel = new Vector3(_rng.Range(-1f, 1f), 0, _rng.Range(-1f, 1f)) * 3f;
            var col = Palette.Of(dna);
            foreach (var rd in c.Renderers)
            {
                rd.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", col);
                _mpb.SetColor("_EmissionColor", Palette.Hdr(col, 1.6f));
                rd.SetPropertyBlock(_mpb);
            }
            return c;
        }

        void Recycle(Critter c)
        {
            c.Alive = false;
            if (c.Kind.Brain == Brain.Ally) Allies--;
            c.Go.SetActive(false);
            _pool[c.Kind.Id].Push(c);
        }

        /// <summary>Removes everything that can attack (used when a run ends mid-fight).</summary>
        public void RemoveHostiles()
        {
            for (int i = Live.Count - 1; i >= 0; i--)
                if (Live[i].Hostile) { Recycle(Live[i]); Live.RemoveAt(i); }
        }

        /// <summary>The Matriarch fights alone: every hunter in the pond bolts out of existence as she rises.</summary>
        public void ScatterPredators()
        {
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                var c = Live[i];
                if (!c.Hostile || c.Digest >= 0) continue;
                Fx.I.Burst(c.Pos, Palette.Hdr(Palette.Of(c.Dna), 1.8f), 5, 3, c.Radius * 0.4f, 0.5f);
                Recycle(c); Live.RemoveAt(i);
            }
        }

        /// <summary>The pond grows up: every germ-scale thing pops in a shimmer and fish fill the water around you.</summary>
        public void OutgrowMicroWorld()
        {
            FishPhase = true;
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                var c = Live[i];
                if (!Kinds.IsMicro(c.Kind)) continue;
                if (i % 3 == 0) Fx.I.Burst(c.Pos, Palette.Hdr(Palette.Of(c.Dna), 1.8f), 4, 2, c.Radius * 0.4f, 0.5f);
                Recycle(c); Live.RemoveAt(i);
            }
            Populate(30);
        }

        public void Clear()
        {
            for (int i = Live.Count - 1; i >= 0; i--) Recycle(Live[i]);
            Live.Clear();
        }

        float ViewRadius => 9f + Player.Radius * 9f;

        void Director(float dt)
        {
            if (PredatorGrace > 0) PredatorGrace -= dt;
            if (!SpawningEnabled || Player == null) return;
            if (Stage >= 2) { TownDirector(dt); return; }
            _spawnTimer -= dt;
            if (_spawnTimer > 0) return;
            _spawnTimer = 0.12f;
            float pr = Player.Radius;
            int prey = 0, preds = 0, lancers = 0, gulpers = 0, big = 0;
            foreach (var c in Live)
            {
                if (c.Hostile && c.Kind != Kinds.Brood && c.Radius > pr * 1.02f) big++;
                if (c.Kind.Brain == Brain.Predator && c.Kind != Kinds.Brood) preds++;
                else if (c.Kind == Kinds.Lancer) lancers++;
                else if (c.Kind == Kinds.Gulper) gulpers++;
                else if (c.Kind.Brain != Brain.Morsel && c.Kind.Brain != Brain.Ally) prey++;
            }
            int tier = Player.Genome.Tier;
            var pos = SpawnPoint();
            var zone = Arena.ZoneAt(pos);
            int predTarget = FightBalance.PredatorTarget(tier, zone.Danger, PredatorScale);
            bool roomForBig = big < FightBalance.BigPredatorCap(tier, PredatorScale);
            if (prey < PreyTarget)
            {
                SpawnPrey(pos, pr);
            }
            else if (preds < predTarget)
            {
                // only a few hunters are bigger than you at once; the rest are your size or smaller, so they are food
                bool large = roomForBig && _rng.Chance(0.5f);
                float r = pr * (large ? _rng.Range(1.15f, 1.65f) : _rng.Range(0.7f, 0.98f));
                var c = Spawn(FishPhase ? Kinds.Snapjaw : Kinds.Amoeba, pos, r);
                if (large && tier >= 2 && _rng.Chance(0.12f)) { c.Elite = true; c.Radius *= 1.3f; c.Hp = c.MaxHp = c.MaxHp * 2.2f; c.Root.localScale = Vector3.one * c.Radius * 2; }
            }
            else if (FishPhase && roomForBig && lancers < (tier >= 5 ? 2 : 1))
            {
                Spawn(Kinds.Lancer, pos, pr * _rng.Range(1.1f, 1.6f));
            }
            else if (FishPhase && gulpers < 1 && (_gulperTimer -= 1.2f) <= 0)
            {
                _gulperTimer = 50;
                var far = Arena.RandomPoint(60, Arena.Bound - 6);
                Spawn(Kinds.Gulper, new Vector3(far.x, 0, far.y), pr * 0.95f);
            }
        }

        /// <summary>Harrowgate's civilians and traffic. The military is spawned by the Military director.</summary>
        void TownDirector(float dt)
        {
            _spawnTimer -= dt;
            if (_spawnTimer > 0) return;
            _spawnTimer = 0.1f;
            int civ = 0;
            foreach (var c in Live) if (c.Kind == Kinds.Townsfolk || c.Kind == Kinds.Car || (Stage >= 4 && !c.Kind.Military && c.Kind.Brain != Brain.Morsel && c.Kind.Brain != Brain.Ally)) civ++;
            if (civ >= PreyTarget) return;
            var pos = SpawnPoint();
            SpawnTownsfolk(pos);
        }

        static readonly uint[] Worlds = { 0xE07A3A, 0x3A8AE0, 0x7AD06A, 0xE0C87A, 0xC87AE0, 0x7AE0D8, 0xE05A7A, 0xF0F0FF };

        void SpawnTownsfolk(Vector3 pos)
        {
            // space: small worlds and comets drift between the big bodies
            if (Stage >= 5) { SpawnSpaceling(pos, Player.Radius); return; }
            // the planet: herds and packs roam between the cities, sized to you like the pond prey were
            if (Stage == 4 && _rng.Chance(0.55f)) { SpawnAnimal(pos, Player.Radius); return; }
            // town and metropolis: people, traffic and the odd stray dog
            if (_rng.Chance(Stage == 2 ? 0.1f : 0.06f)) { Spawn(Kinds.Dog, pos, Kinds.Dog.Size * _rng.Range(0.85f, 1.15f)); return; }
            var zone = Arena.ZoneAt(pos);
            bool car = zone.Primary == Dna.Alloy || zone.Primary == Dna.Volt ? _rng.Chance(0.6f) : _rng.Chance(0.28f);
            if (car) { Spawn(Kinds.Car, pos, Kinds.Car.Size); return; }
            int n = _rng.Range(2, 5);
            for (int i = 0; i < n; i++) Spawn(Kinds.Townsfolk, pos + new Vector3(_rng.Range(-1.5f, 1.5f), 0, _rng.Range(-1.5f, 1.5f)), Kinds.Townsfolk.Size * _rng.Range(0.9f, 1.15f));
        }

        /// <summary>Player-relative food that keeps the pond's economy: value comes from size, not a fixed number.</summary>
        Critter SpawnRelative(CritterKind k, Vector3 pos, float pr)
        {
            float r = pr * (_rng.Chance(0.15f) ? _rng.Range(0.75f, 0.9f) : _rng.Range(0.22f, 0.7f));
            var c = Spawn(k, pos, r);
            c.Value = 0; c.MaxHp = c.Hp = Mathf.Max(1, 10f * r * r);
            return c;
        }

        void SpawnAnimal(Vector3 pos, float pr)
        {
            var zone = Arena.ZoneAt(pos);
            var k = zone.Primary == Dna.Flora || zone.Secondary == Dna.Flora ? (_rng.Chance(0.6f) ? Kinds.Deer : Kinds.Cow) : _rng.Chance(0.25f) ? Kinds.Dog : Kinds.Cow;
            int herd = k == Kinds.Dog ? 1 : _rng.Range(1, 4);
            for (int i = 0; i < herd; i++) SpawnRelative(k, pos + new Vector3(_rng.Range(-2f, 2f), 0, _rng.Range(-2f, 2f)) * pr, pr);
        }

        void SpawnSpaceling(Vector3 pos, float pr)
        {
            var c = SpawnRelative(_rng.Chance(0.15f) ? Kinds.Comet : Kinds.Planetoid, pos, pr);
            if (c.Kind == Kinds.Planetoid)
            {
                var rd = c.Renderers[0];
                rd.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", Palette.Hex(Worlds[_rng.Range(0, Worlds.Length)]));
                rd.SetPropertyBlock(_mpb);
                c.Renderers[1].enabled = _rng.Chance(0.35f);   // some have rings
            }
        }

        void SpawnPrey(Vector3 pos, float pr)
        {
            var zone = Arena.ZoneAt(pos);
            var dna = _rng.Chance(0.62f) ? zone.Primary : _rng.Chance(0.6f) ? zone.Secondary : (Dna)_rng.Range(0, 5);
            if (dna == Dna.Void) dna = Dna.Flesh;
            var k = Kinds.PreyFor(dna, _rng, FishPhase);
            float r = pr * (_rng.Chance(0.15f) ? _rng.Range(0.75f, 0.9f) : _rng.Range(0.22f, 0.7f));
            if (k == Kinds.Shellbit || k == Kinds.Shrimp) r *= 0.9f;
            Spawn(k, pos, r);
        }

        /// <summary>Fills the view with food at the start of a run so the first seconds are never empty.</summary>
        public void Populate(int count)
        {
            var pp = Player.transform.position;
            for (int i = 0; i < count; i++)
            {
                float a = _rng.Range(0, Mathf.PI * 2), d = _rng.Range(2.5f, ViewRadius * 1.5f);
                var p = pp + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * d;
                if (new Vector2(p.x, p.z).magnitude > Arena.Bound - 2) continue;
                if (Stage >= 2) SpawnTownsfolk(p); else SpawnPrey(p, Player.Radius);
            }
        }

        Vector3 SpawnPoint()
        {
            var pp = Player.transform.position;
            for (int tries = 0; tries < 8; tries++)
            {
                float a = _rng.Range(0, Mathf.PI * 2);
                float d = ViewRadius * _rng.Range(1.05f, 1.7f);
                var p = pp + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * d;
                if (new Vector2(p.x, p.z).magnitude < Arena.Bound - 2) return p;
            }
            var q = Arena.RandomPoint(8, Arena.Bound - 4);
            return new Vector3(q.x, 0, q.y);
        }

        // ------------------------------------------------------------------ damage

        /// <param name="feeds">false for enemy fire (Bastion/artillery strikes): the victim leaves no ichor, so the
        /// player can't grow by standing still while the town is shelled.</param>
        public void Damage(Critter c, float amount, bool byPlayer = true, bool feeds = true)
        {
            if (!c.Alive || c.Digest >= 0 || c.Kind.Brain == Brain.Morsel) return;
            c.Hp -= amount; c.Flash = 1;
            if (c.Hp > 0) return;
            Kill(c, byPlayer, feeds);
        }

        public void Kill(Critter c, bool byPlayer, bool feeds = true)
        {
            if (!c.Alive) return;
            var col = Palette.Of(c.Dna);
            Fx.I.Burst(c.Pos, Palette.Hdr(col, 2.5f), 14, 4 + c.Radius * 3, c.Radius * 0.6f, 0.7f);
            Fx.I.Burst(c.Pos, col, 8, 2 + c.Radius, c.Radius * 0.7f, 1.1f, true);
            float total = (c.Value > 0 ? c.Value : Genome.ValueOf(c.Radius)) * 0.85f;
            int n = Mathf.Clamp(Mathf.RoundToInt(c.Radius / Mathf.Max(0.1f, Player.Radius) * 3), 1, 7);
            if (c.Kind.Brain != Brain.Ally && !c.Summoned && (byPlayer || feeds))
                for (int i = 0; i < n; i++) SpawnMorsel(c.Pos + UnityEngine.Random.insideUnitSphere * c.Radius * 0.5f, total / n, c.Dna);
            if (byPlayer) OnKilled?.Invoke(c);
            Recycle(c);
            Live.Remove(c);
        }

        /// <summary>Begin the swallow animation; biomass is granted by the player immediately.</summary>
        public void BeginDigest(Critter c)
        {
            c.Digest = 0; c.DigestFrom = c.Pos;
        }

        void SetFx(Critter c, float flash, float dissolve)
        {
            foreach (var r in c.Renderers)
            {
                r.GetPropertyBlock(_mpb);
                _mpb.SetFloat("_Flash", flash); _mpb.SetFloat("_Dissolve", dissolve);
                r.SetPropertyBlock(_mpb);
            }
        }

        public void ForEachNear(Vector3 p, float radius, Action<Critter, float> f)
        {
            float sq = radius * radius;
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                if (i >= Live.Count) continue;
                var c = Live[i];
                if (!c.Alive || c.Digest >= 0) continue;
                float d = (c.Pos - p).sqrMagnitude;
                if (d < sq) f(c, Mathf.Sqrt(d));
            }
        }

        public Critter NearestThreat(Vector3 p, float range)
        {
            Critter best = null; float bd = range * range;
            foreach (var c in Live)
            {
                if (!c.Alive || c.Digest >= 0) continue;
                bool threat = c.Kind.Military || ((c.Hostile || c.Kind == Kinds.Gulper) && c.Radius >= Player.Radius * 0.85f);
                if (!threat) continue;
                float d = (c.Pos - p).sqrMagnitude;
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }

        public Critter FindRare()
        {
            foreach (var c in Live) if (c.Alive && c.Kind.Rare) return c;
            return null;
        }

        // ------------------------------------------------------------------ simulation

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0 || Player == null) return;
            Director(dt);
            var pp = Player.transform.position;
            float pr = Player.Radius;
            float despawn = ViewRadius * 2.3f;

            for (int i = Live.Count - 1; i >= 0; i--)
            {
                if (i >= Live.Count) continue;
                var c = Live[i];
                c.T += dt;
                if (c.Age < 0.5f && c.Digest < 0) { c.Age += dt; c.Root.localScale = Vector3.one * c.Radius * 2 * Mathf.SmoothStep(0, 1, Mathf.Min(1, c.Age / 0.5f)); }
                if (c.Digest >= 0)
                {
                    c.Digest += dt / 0.22f;
                    float u = Mathf.Clamp01(c.Digest);
                    c.Pos = Vector3.Lerp(c.DigestFrom, Player.MouthPoint, u * u);
                    c.Root.position = c.Pos;
                    c.Root.localScale = Vector3.one * c.Radius * 2 * (1 - u * 0.85f);
                    SetFx(c, 0, u * 0.9f);
                    if (u >= 1) { Recycle(c); Live.RemoveAt(i); }
                    continue;
                }
                if (c.Life > 0 && (c.Life -= dt) <= 0) { if (c.Kind.Brain == Brain.Ally) Kill(c, false); else { Recycle(c); Live.RemoveAt(i); } continue; }

                var toP = pp - c.Pos; toP.y = 0;
                float dist = toP.magnitude;
                if (c.Kind.Brain != Brain.Ally && dist > despawn && !c.Kind.Rare) { Recycle(c); Live.RemoveAt(i); continue; }
                if (c.Kind.Size <= 0 && c.Radius < pr * 0.14f && dist > ViewRadius * 1.1f && c.Kind.Brain != Brain.Morsel) { Recycle(c); Live.RemoveAt(i); continue; }

                if (c.Stun > 0) { c.Stun -= dt; c.Vel *= Mathf.Exp(-dt * 3); if (_rng.Chance(dt * 6)) Fx.I.Burst(c.Pos, Palette.Hdr(Palette.Of(Dna.Volt), 2f), 2, 2, c.Radius * 0.3f, 0.3f); }
                else Think(c, toP, dist, pr, dt);
                Move(c, dt);
                Animate(c, dt);
                if (c.Flash > 0) { c.Flash = Mathf.Max(0, c.Flash - dt * 6); SetFx(c, c.Flash, 0); }
                if (!c.Alive) continue;
                Player.Interact(c, dist);
            }
        }

        void Think(Critter c, Vector3 toP, float dist, float pr, float dt)
        {
            var k = c.Kind;
            Vector3 desired = Vector3.zero;
            float speed = k.Speed * (0.6f + c.Radius * 0.55f);
            float wanderA = (Mathf.PerlinNoise(c.Wander, c.T * 0.3f) - 0.5f) * 720f * Mathf.Deg2Rad;
            var wanderDir = new Vector3(Mathf.Cos(wanderA), 0, Mathf.Sin(wanderA));
            bool playerBigger = pr > c.Radius * 1.05f;
            bool canBeEaten = c.Radius < pr * k.EatRatio;
            var away = dist > 0.01f ? -toP / dist : wanderDir;

            switch (k.Brain)
            {
                case Brain.Drift:
                    desired = wanderDir * speed * 0.6f;
                    break;
                case Brain.Morsel:
                    desired = Vector3.zero;
                    break;
                case Brain.Anchored:
                    desired = Vector3.zero;
                    break;
                case Brain.Skittish:
                    float fear = 4 + c.Radius * 4 + pr * 3;
                    if (canBeEaten && dist < fear && !Player.Hidden) desired = (away + wanderDir * 0.35f).normalized * speed * 1.35f;
                    else desired = wanderDir * speed * 0.55f;
                    break;
                case Brain.Predator:
                {
                    c.Cooldown -= dt;
                    float aggro = 7 + c.Radius * 4 + (k == Kinds.Brood ? 30 : 0);
                    if (canBeEaten && dist < aggro) desired = (away + wanderDir * 0.3f).normalized * speed * 1.2f;   // you're the predator now
                    else if (!playerBigger && PredatorGrace <= 0 && dist < aggro && !Player.Hidden && Player.IsAlive && Player.Controllable)
                    {
                        if (c.State == 0 && dist < c.Radius + pr + 2.2f && c.Cooldown <= 0) { c.State = 1; c.StateTimer = 0.32f; }   // wind-up: jaws open
                        if (c.State == 1) { desired = Vector3.zero; c.StateTimer -= dt; if (c.StateTimer <= 0) { c.State = 2; c.StateTimer = 0.35f; c.Vel = toP.normalized * speed * 3.2f; } }
                        else if (c.State == 2) { c.StateTimer -= dt; if (c.StateTimer <= 0) { c.State = 0; c.Cooldown = 1.4f; } desired = c.Vel; }
                        else desired = toP.normalized * speed;
                    }
                    else
                    {
                        // hunt smaller critters to keep the pool alive
                        desired = wanderDir * speed * 0.6f;
                        c.State = 0;
                    }
                    break;
                }
                case Brain.Lancer:
                {
                    c.Cooldown -= dt;
                    if (c.State == 0)
                    {
                        if (canBeEaten && dist < 10) desired = away * speed * 1.4f;
                        else desired = wanderDir * speed * 0.5f;
                        if (!playerBigger && PredatorGrace <= 0 && dist < 12 + c.Radius * 3 && c.Cooldown <= 0 && Player.IsAlive && !Player.Hidden && Player.Controllable) { c.State = 1; c.StateTimer = 0.85f; c.Aim = toP.normalized; }
                    }
                    else if (c.State == 1)
                    {
                        // telegraph: coil and glow, track slowly
                        c.Aim = Vector3.RotateTowards(c.Aim, toP.normalized, dt * 1.2f, 0);
                        desired = Vector3.zero;
                        c.StateTimer -= dt;
                        if (c.StateTimer <= 0) { c.State = 2; c.StateTimer = 0.9f; }
                    }
                    else
                    {
                        desired = c.Aim * speed * 6.5f;
                        c.Vel = desired;
                        c.StateTimer -= dt;
                        if (c.StateTimer <= 0) { c.State = 0; c.Cooldown = 3.5f; }
                    }
                    break;
                }
                case Brain.Shooter:
                {
                    c.Cooldown -= dt;
                    float range = 9 + pr * 2.5f;
                    var side = Vector3.Cross(Vector3.up, away) * (c.Wander > 50 ? 1 : -1);
                    if (canBeEaten && dist < 4 + pr * 2.2f) desired = (away + side * 0.4f).normalized * speed * 1.4f;
                    else if (dist > range + 4) desired = -away * speed;
                    else if (dist < range - 3) desired = (away + side * 0.6f).normalized * speed * 0.8f;
                    else desired = side * speed * 0.5f;
                    if (!Player.IsAlive || !Player.Controllable || dist > range + 14) { c.State = 0; break; }
                    if (c.State == 0 && c.Cooldown <= 0) { c.State = 1; c.StateTimer = 0.45f; }
                    if (c.State == 1)
                    {
                        c.Flash = Mathf.Max(c.Flash, 0.5f);
                        c.StateTimer -= dt;
                        if (c.StateTimer <= 0)
                        {
                            var dir = (Player.transform.position - c.Pos); dir.y = 0;
                            dir = Quaternion.Euler(0, _rng.Range(-5f, 5f), 0) * dir.normalized;
                            Projectiles.I.Bullet(c.Pos + dir * c.Radius, dir, 20, k.Damage);
                            c.State = 0; c.Cooldown = _rng.Range(1.6f, 2.6f);
                        }
                    }
                    break;
                }
                case Brain.Flyer:
                {
                    c.Cooldown -= dt;
                    float orbit = 13 + pr * 2.5f;
                    var tangent = Vector3.Cross(Vector3.up, away);
                    desired = (tangent * 0.8f + away * Mathf.Clamp((orbit - dist) * 0.25f, -1, 1)).normalized * speed;
                    if (!Player.IsAlive || !Player.Controllable) break;
                    if (c.State == 0 && c.Cooldown <= 0 && dist < orbit + 10) { c.State = 1; c.StateTimer = 0.7f; }
                    if (c.State == 1)
                    {
                        c.Flash = Mathf.Max(c.Flash, 0.3f + 0.3f * Mathf.Sin(c.T * 30));
                        c.StateTimer -= dt;
                        if (c.StateTimer <= 0)
                        {
                            Projectiles.I.Missile(c.Pos + Vector3.down * 0.6f, k.Damage);
                            Projectiles.I.Missile(c.Pos + Vector3.down * 0.6f + tangent, k.Damage);
                            c.State = 0; c.Cooldown = _rng.Range(4f, 5.5f);
                        }
                    }
                    break;
                }
                case Brain.Artillery:
                {
                    c.Cooldown -= dt;
                    float range = 20 + pr * 2;
                    if (canBeEaten && dist < 6 + pr * 2) desired = away * speed;
                    else if (dist > range) desired = -away * speed;
                    else desired = Vector3.zero;
                    if (!Player.IsAlive || !Player.Controllable || dist > range + 20) break;
                    if (c.Cooldown <= 0)
                    {
                        var target = Player.transform.position + Player.Velocity * 1.0f;
                        Projectiles.I.Strike(target, 1.5f, 2.6f + pr * 0.6f, k.Damage);
                        Fx.I.Burst(c.Pos + Vector3.up * c.Radius * 0.5f - away * c.Radius * 1.4f, Palette.Hdr(Palette.Warning, 3f), 10, 6, c.Radius * 0.3f, 0.4f);
                        c.Cooldown = _rng.Range(4.5f, 6f);
                    }
                    break;
                }
                case Brain.Ally:
                {
                    Critter target = null; float bd = 18 * 18;
                    foreach (var o in Live)
                    {
                        if (o == c || !o.Alive || o.Digest >= 0 || o.Kind.Brain == Brain.Ally || o.Kind.Brain == Brain.Morsel) continue;
                        float d = (o.Pos - c.Pos).sqrMagnitude;
                        if (d < bd && (o.Hostile || o.Radius < c.Radius * 1.3f)) { bd = d; target = o; }
                    }
                    if (target != null)
                    {
                        var to = target.Pos - c.Pos; to.y = 0;
                        desired = to.normalized * speed;
                        if (to.magnitude < c.Radius + target.Radius)
                        {
                            c.Cooldown -= dt;
                            if (c.Cooldown <= 0)
                            {
                                c.Cooldown = 0.5f;
                                if (target.Radius < c.Radius * 1.3f && !target.Hostile) { Player.FeedFromAlly(target); BeginDigestTowards(target, c); }
                                else Damage(target, k.Damage);
                            }
                        }
                    }
                    else desired = ((dist > 4 ? toP.normalized : wanderDir) * speed * 0.7f);
                    break;
                }
            }

            // ambient predation keeps the ecosystem alive even off-camera
            if (k.Brain == Brain.Predator && k != Kinds.Brood && c.State == 0 && ((int)(c.T * 4) % 7 == 0))
            {
                foreach (var o in Live)
                {
                    if (o == c || !o.Alive || o.Digest >= 0 || o.Hostile || o.Kind.Brain == Brain.Ally || o.Kind.Rare) continue;
                    if (o.Radius < c.Radius * 0.6f && (o.Pos - c.Pos).sqrMagnitude < (c.Radius + o.Radius) * (c.Radius + o.Radius)) { BeginDigestTowards(o, c); break; }
                }
            }

            if (k.Brain == Brain.Lancer && c.State == 2) return;
            if (k.Brain == Brain.Predator && c.State == 2) return;
            c.Vel = Vector3.Lerp(c.Vel, desired, 1 - Mathf.Exp(-dt * k.Turn * 0.6f));
        }

        void BeginDigestTowards(Critter victim, Critter eater)
        {
            // a critter eaten by another critter just vanishes into it with a puff
            Fx.I.Burst(victim.Pos, Palette.Hdr(Palette.Of(victim.Dna), 1.5f), 5, 2, victim.Radius * 0.5f, 0.4f);
            Recycle(victim);
            Live.Remove(victim);
        }

        void Move(Critter c, float dt)
        {
            if (c.Kind.Brain == Brain.Morsel) c.Vel *= Mathf.Exp(-dt * 2f);
            c.Pos += c.Vel * dt;
            c.Pos = Arena.Resolve(c.Pos, c.Radius);
            float ground = Arena.HeightAt(c.Pos.x, c.Pos.z) + c.Radius * 0.9f + c.Kind.Altitude;
            float bob = Mathf.Sin(c.T * 2.1f + c.Wander) * c.Radius * 0.12f;
            c.Pos.y = Mathf.Lerp(c.Pos.y, ground + bob, 1 - Mathf.Exp(-dt * 6));
            var flat = new Vector3(c.Vel.x, 0, c.Vel.z);
            if (c.Kind.Brain == Brain.Lancer && c.State == 1) flat = c.Aim;
            if (flat.sqrMagnitude > 0.01f)
            {
                float target = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                c.Heading = Mathf.MoveTowardsAngle(c.Heading, target, dt * 360f);
            }
            c.Root.SetPositionAndRotation(c.Pos, Quaternion.Euler(0, c.Heading, 0));
        }

        void Animate(Critter c, float dt)
        {
            float spd = c.Vel.magnitude;
            if (c.Tail != null) c.Tail.localEulerAngles = new Vector3(0, 180 + Mathf.Sin(c.T * (6 + spd * 3)) * (14 + spd * 6), 0);
            if (c.JawL != null)
            {
                float open = c.State == 1 ? 38 : c.State == 2 ? 4 : 14 + Mathf.Sin(c.T * 3) * 6;
                c.JawL.localEulerAngles = new Vector3(0, open, 0);
                c.JawR.localEulerAngles = new Vector3(0, -open, 0);
            }
            if (c.Kind == Kinds.Driftspore || c.Kind == Kinds.KelpPod) c.Root.rotation = Quaternion.Euler(0, c.T * (c.Kind == Kinds.KelpPod ? 12 : 40), 0);
            if (c.Kind == Kinds.Jelly && c.Age >= 0.5f && c.Digest < 0) { float pulse = 1 + Mathf.Sin(c.T * 3f) * 0.08f; c.Root.localScale = new Vector3(pulse, 1, pulse) * c.Radius * 2; }
            if (c.Kind == Kinds.Voltling) c.Root.rotation = Quaternion.Euler(0, c.T * 220, 0);
            if (c.Kind.Brain == Brain.Morsel) c.Root.localScale = Vector3.one * c.Radius * 2 * (1 + Mathf.Sin(c.T * 6) * 0.12f);
            if (c.Kind == Kinds.Lancer)
            {
                float coil = c.State == 1 ? 0.6f : 1f;
                var prev = c.Pos;
                var back = -(Quaternion.Euler(0, c.Heading, 0) * Vector3.forward);
                for (int i = 0; i < c.Segments.Length; i++)
                {
                    var s = c.Segments[i];
                    var want = prev + (s.position - prev).normalized * c.Radius * 0.75f * coil;
                    if ((s.position - prev).sqrMagnitude < 0.0001f) want = prev + back * c.Radius * 0.75f;
                    want += Vector3.Cross(back, Vector3.up) * Mathf.Sin(c.T * 7 - i * 0.9f) * c.Radius * 0.1f;
                    s.position = want;
                    prev = want;
                }
                if (c.State == 1) { c.Flash = Mathf.Max(c.Flash, 0.35f + 0.35f * Mathf.Sin(c.T * 30)); }
            }
            if ((c.Kind == Kinds.Snapjaw || c.Kind == Kinds.Amoeba) && c.State == 1) c.Flash = Mathf.Max(c.Flash, 0.25f);
            if (c.Kind == Kinds.Heli || c.Kind == Kinds.Drone) c.Tail.localRotation = Quaternion.Euler(0, c.T * 1400, 0);
            if (c.Kind == Kinds.Police) { bool on = ((int)(c.T * 6)) % 2 == 0; c.JawL.localScale = on ? new Vector3(0.22f, 0.1f, 0.14f) : Vector3.zero; c.JawR.localScale = on ? Vector3.zero : new Vector3(0.22f, 0.1f, 0.14f); }
            if (c.Kind == Kinds.Tank && Player != null)
            {
                var to = Player.transform.position - c.Pos; to.y = 0;
                if (to.sqrMagnitude > 0.01f) c.JawL.rotation = Quaternion.RotateTowards(c.JawL.rotation, Quaternion.LookRotation(to), dt * 60);
            }
        }
    }
}
