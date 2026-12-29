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
        public PlayerCreature Player; public AudioDirector Audio;
        public readonly List<Critter> Live = new List<Critter>();
        readonly Dictionary<string, Stack<Critter>> _pool = new Dictionary<string, Stack<Critter>>();
        Rng _rng;
        float _spawnTimer, _gulperTimer = 40f;
        public bool SpawningEnabled = true;
        /// <summary>The home screen: the creature poses for the camera, so nobody else swims between the two.</summary>
        public bool Showing;
        public float PreyTarget = 58, PredatorScale = 1f;
        /// <summary>Seconds at the start of a pond run during which predators and lancers ignore you (time to learn the controls).</summary>
        public float PredatorGrace;
        /// <summary>Stage 1 only: false = the micro world (cells, germs, amoebas), true = the fish world (fish, shrimp, jellies, eels).</summary>
        public bool FishPhase;
        public int Stage = 1;
        public event Action<Critter> OnKilled;          // by the player's weapons
        /// <summary>Something noticed you and bolted (people yelp, cars honk).</summary>
        public event Action<Critter> OnScared;
        public int Allies { get; private set; }

        public void Init(int seed) { _rng = new Rng(seed ^ 0x5151); }

        // ------------------------------------------------------------------ spawning

        public Critter Spawn(CritterKind k, Vector3 pos, float radius)
        {
            if (!_pool.TryGetValue(k.Id, out var stack)) _pool[k.Id] = stack = new Stack<Critter>();
            var c = stack.Count > 0 ? stack.Pop() : CritterFactory.Build(k, transform);
            c.Go.SetActive(true);
            c.Radius = radius; c.MaxHp = c.Hp = Mathf.Max(1, k.HpPerArea * radius * radius);
            if (k.Brain != Brain.Morsel && k.Brain != Brain.Ally) pos = Arena.SpotFor(k, pos);
            c.Pos = Arena.Resolve(pos, radius); c.Pos.y = GroundFor(c);
            c.Vel = Vector3.zero; c.Heading = _rng.Range(0, 360f); c.Wander = _rng.Range(0, 100f);
            c.T = _rng.Range(0, 10f); c.Cooldown = _rng.Range(0.5f, 2f); c.State = 0; c.StateTimer = 0; c.Flash = 0;
            c.Alive = true; c.Digest = -1; c.Dna = k.Dna; c.Value = k.Value; c.Stun = 0; c.Life = k.Brain == Brain.Ally ? 45f : k.Brain == Brain.Morsel ? 30f : -1; c.Elite = false; c.Summoned = false;
            c.Age = 0; c.Phase = _rng.Range(0, 6f); c.Bank = 0; c.LastHeading = c.Heading; c.Squash = c.SquashV = c.Warn = c.JawOpen = 0; c.Scared = c.Screamed = false; c.Threat = 0; if (c.Mark != null) c.Mark.enabled = false;
            c.Root.SetPositionAndRotation(c.Pos, Quaternion.Euler(0, c.Heading, 0)); c.Root.localScale = Vector3.zero;
            CritterFactory.Dress(c, Stage, _rng);
            c.Body.T.localPosition = Vector3.zero; c.Body.T.localRotation = Quaternion.identity; c.Body.T.localScale = Vector3.one * k.Fat;
            if (c.Segments != null) for (int i = 0; i < c.Segments.Length; i++) { c.Segments[i].T.position = c.Pos; c.Segments[i].T.localScale = Vector3.one * (0.66f - i * 0.075f); }
            SetFx(c, 0, 0);
            Live.Add(c);
            if (k.Brain == Brain.Ally) Allies++;
            return c;
        }

        /// <summary>A piece to pick up. As big as it is worth (but always a mouthful), or as big as you say.</summary>
        public Critter SpawnMorsel(Vector3 pos, float value, Dna dna, float radius = 0)
        {
            float r = radius > 0 ? radius : Mathf.Min(Mathf.Sqrt(value / 3.5f), Player.Radius * 0.5f);
            var c = Spawn(Kinds.Morsel, pos, Mathf.Max(0.08f, r));
            c.Dna = dna; c.Value = value;
            c.Vel = new Vector3(_rng.Range(-1f, 1f), 0, _rng.Range(-1f, 1f)) * 3f;
            c.Body.A = Palette.Of(dna); c.Body.Push();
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
        static CameraRig Rig => Look.I != null ? Look.I.Rig : null;

        /// <summary>How far the corners of the picture are from you, on the ground. Everything that turns up does so just outside of it, on every screen shape.</summary>
        float Reach()
        {
            var rig = Rig; float guess = ViewRadius; if (rig == null || rig.Cam == null || rig.Distance < 1) return guess;
            float wide = 0.505f * rig.Cam.aspect; return Mathf.Clamp(rig.Distance * Mathf.Sqrt(wide * wide + 0.354f), guess * 0.7f, guess * 2.6f);
        }

        /// <summary>Would this spot be seen (or nearly)?</summary>
        static bool OnScreen(Vector3 p)
        {
            var rig = Rig; if (rig == null || rig.Cam == null) return false; var q = rig.Cam.WorldToViewportPoint(p);
            return q.z > 0 && q.x > -0.07f && q.x < 1.07f && q.y > -0.10f && q.y < 1.07f;
        }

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
            var pos = SpawnPoint(prey < PreyTarget ? pr * 0.5f : pr * 1.5f);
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
                if (large && tier >= 2 && _rng.Chance(0.12f)) { c.SetElite(true); c.Radius *= 1.3f; c.Hp = c.MaxHp = c.MaxHp * 2.2f; c.Root.localScale = Vector3.one * c.Radius * 2; }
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
            foreach (var c in Live) if (Kinds.IsCivilian(c.Kind)) civ++;
            if (civ >= PreyTarget) return;
            SpawnTownsfolk(SpawnPoint(Player.Radius * 0.5f));
        }

        void SpawnTownsfolk(Vector3 pos)
        {
            // space: small worlds and comets drift between the big bodies
            if (Stage >= 5) { SpawnSpaceling(pos, Player.Radius); return; }
            // the planet: herds and packs roam between the cities, sized to you like the pond prey were
            if (Stage == 4) { if (_rng.Chance(0.6f)) SpawnAnimal(pos, Player.Radius); else SpawnSwarm(pos, Player.Radius); return; }
            // town and metropolis: people, traffic, pets, and farm animals where it is green
            var zone = Arena.ZoneAt(pos);
            bool green = zone.Primary == Dna.Flora || zone.Secondary == Dna.Flora;
            if (Stage == 2 && green && _rng.Chance(0.45f))
            {
                float u = _rng.Value;
                var farm = u < 0.3f ? Kinds.Sheep : u < 0.55f ? Kinds.Pig : u < 0.8f ? Kinds.Cow : Kinds.Deer;
                int herd = _rng.Range(1, 4);
                for (int i = 0; i < herd; i++) SpawnNear(farm, pos, 1.8f);
                return;
            }
            if (_rng.Chance(Stage == 2 ? 0.12f : 0.06f))
            {
                if (Stage == 2 && _rng.Chance(0.45f)) { int flock = _rng.Range(2, 5); for (int i = 0; i < flock; i++) SpawnNear(Kinds.Chicken, pos, 1.1f); }
                else SpawnNear(Kinds.Dog, pos, 0.1f);
                return;
            }
            bool car = zone.Primary == Dna.Alloy || zone.Primary == Dna.Volt ? _rng.Chance(0.6f) : _rng.Chance(0.28f);
            if (car) { SpawnNear(_rng.Chance(0.1f) ? Kinds.Truck : Kinds.Car, pos, 0.1f); return; }
            int n = _rng.Chance(0.2f) ? _rng.Range(6, 11) : _rng.Range(2, 5);
            bool bots = Stage == 3 && _rng.Chance(0.35f);
            for (int i = 0; i < n; i++) SpawnNear(bots ? Kinds.Robot : Kinds.Townsfolk, pos, n > 5 ? 2.8f : 1.5f);
        }

        void SpawnNear(CritterKind k, Vector3 pos, float spread) =>
            Spawn(k, pos + new Vector3(_rng.Range(-spread, spread), 0, _rng.Range(-spread, spread)), k.Size * _rng.Range(0.88f, 1.15f));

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
            float u = _rng.Value;
            CritterKind k;
            if (Arena.IsWater(pos.x, pos.z)) k = Kinds.Whale;
            else if (u < 0.12f) k = Kinds.Airliner;
            else if (u < 0.22f) k = Kinds.Balloon;
            else if (zone.Primary == Dna.Flora || zone.Secondary == Dna.Flora) k = u < 0.42f ? Kinds.Giraffe : u < 0.68f ? Kinds.Deer : u < 0.84f ? Kinds.Sheep : Kinds.Cow;
            else k = u < 0.5f ? Kinds.Elephant : u < 0.7f ? Kinds.Cow : u < 0.86f ? Kinds.Giraffe : Kinds.Pig;
            int herd = k == Kinds.Airliner || k == Kinds.Balloon || k == Kinds.Whale ? 1 : _rng.Range(1, 4);
            for (int i = 0; i < herd; i++) SpawnRelative(k, pos + new Vector3(_rng.Range(-2f, 2f), 0, _rng.Range(-2f, 2f)) * pr, pr);
        }

        /// <summary>Crowds and convoys far below you: tiny, worth little each, and a joy to hoover up.</summary>
        void SpawnSwarm(Vector3 pos, float pr)
        {
            if (Arena.IsWater(pos.x, pos.z)) { SpawnRelative(Kinds.Whale, pos, pr); return; }
            var zone = Arena.ZoneAt(pos);
            bool road = zone.Primary == Dna.Alloy || zone.Primary == Dna.Volt;
            int n = _rng.Range(4, 8);
            for (int i = 0; i < n; i++)
            {
                var k = road ? (_rng.Chance(0.25f) ? Kinds.Truck : Kinds.Car) : Kinds.Townsfolk;
                float r = pr * (road ? _rng.Range(0.15f, 0.24f) : _rng.Range(0.10f, 0.15f));
                var c = Spawn(k, pos + new Vector3(_rng.Range(-1f, 1f), 0, _rng.Range(-1f, 1f)) * pr, r);
                c.Value = 0; c.MaxHp = c.Hp = Mathf.Max(1, 10f * r * r);
            }
        }

        void SpawnSpaceling(Vector3 pos, float pr)
        {
            float u = _rng.Value;
            SpawnRelative(u < 0.15f ? Kinds.Comet : u < 0.36f ? Kinds.Asteroid : u < 0.52f ? Kinds.StarSeed : Kinds.Planetoid, pos, pr);
        }

        void SpawnPrey(Vector3 pos, float pr)
        {
            var zone = Arena.ZoneAt(pos);
            var dna = _rng.Chance(0.62f) ? zone.Primary : _rng.Chance(0.6f) ? zone.Secondary : (Dna)_rng.Range(0, 5);
            if (zone.Mixed) { float u = _rng.Value; dna = u < 0.38f ? Dna.Flora : u < 0.70f ? Dna.Flesh : u < 0.92f ? Dna.Mineral : Dna.Volt; }
            if (dna == Dna.Void) dna = Dna.Flesh;
            var k = Kinds.PreyFor(dna, _rng, FishPhase);
            float r = pr * (_rng.Chance(0.15f) ? _rng.Range(0.75f, 0.9f) : _rng.Range(0.22f, 0.7f));
            if (k == Kinds.Shellbit || k == Kinds.Shrimp) r *= 0.9f;
            if (k.ContactDamage > 0 || !_rng.Chance(0.38f)) { Spawn(k, pos, r); return; }
            // a little school that keeps together: one dash, six gulps
            int n = _rng.Range(4, 8); float mind = _rng.Range(0f, 100f), clock = _rng.Range(0f, 10f), turn = _rng.Range(0f, 6.28f), size = _rng.Range(0.24f, 0.34f);
            for (int i = 0; i < n; i++)
            {
                float a = turn + i * 2.4f, d = pr * 0.62f * Mathf.Sqrt(i + 0.3f);
                var c = Spawn(k, pos + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d), pr * size * _rng.Range(0.9f, 1.12f)); c.Wander = mind + i * 0.012f; c.T = clock;
            }
        }

        /// <summary>Fills the view with food at the start of a run so the first seconds are never empty.</summary>
        public void Populate(int count)
        {
            var pp = Player.transform.position;
            int goal = Live.Count + count; float reach = Reach();
            for (int i = 0; i < count && Live.Count < goal; i++)
            {
                float a = _rng.Range(0, Mathf.PI * 2), d = _rng.Range(Player.Radius * 2 + 1.5f, reach * 1.35f);
                var p = pp + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * d;
                if (new Vector2(p.x, p.z).magnitude > Arena.Bound - 2) continue;
                if (Showing && p.z < pp.z && Mathf.Abs(p.x - pp.x) < 4) continue;   // the camera is about to stand there
                if (Stage >= 2) SpawnTownsfolk(p); else SpawnPrey(p, Player.Radius);
            }
        }

        /// <summary>Just outside the picture, and more often than not in the direction you are heading: there is always something to eat ahead.</summary>
        Vector3 SpawnPoint(float size)
        {
            var pp = Player.transform.position; float reach = Reach(); var v = Player.Velocity; bool moving = v.x * v.x + v.z * v.z > 0.5f;
            for (int tries = 0; tries < 10; tries++)
            {
                float a = moving && _rng.Chance(0.55f) ? Mathf.Atan2(v.z, v.x) + _rng.Range(-1.1f, 1.1f) : _rng.Range(0, Mathf.PI * 2);
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); float d = reach * 0.3f;
                while (d < reach * 1.15f && OnScreen(pp + dir * d)) d += reach * 0.08f;
                var p = pp + dir * (d + size + reach * _rng.Range(0.02f, 0.42f));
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
            c.Hp -= amount; c.Flash = 1; c.SquashV += 7f;
            if (c.Hp > 0) return;
            Kill(c, byPlayer, feeds);
        }

        public void Kill(Critter c, bool byPlayer, bool feeds = true)
        {
            if (!c.Alive) return;
            var col = Palette.Of(c.Dna);
            if (c.Kind.Dna == Dna.Alloy && c.Kind.World >= 2) { Fx.I.Boom(c.Pos, c.Radius * 1.1f, Palette.Hex(0xFFA23A)); Fx.I.Chips(c.Pos, c.Body.A, c.Body.B, 12, c.Radius * 9, c.Radius * 0.3f); Audio?.At("boom", c.Pos, 0.45f + Mathf.Min(0.5f, c.Radius * 0.2f)); }
            else
            {
                Fx.I.Chomp(c.Pos, Vector3.up, c.Body.A, c.Body.B, c.Radius * 1.5f, 1); Fx.I.Burst(c.Pos, Palette.Hdr(col, 2.2f), 8, 4 + c.Radius * 3, c.Radius * 0.5f, 0.6f);
                if (c.Kind.Dna == Dna.Mineral) { Fx.I.Chips(c.Pos, c.Body.A, c.Body.B, 10, c.Radius * 8, c.Radius * 0.3f); Audio?.At("crack", c.Pos, 0.6f); } else Audio?.At("splash", c.Pos, 0.5f);
            }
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

        /// <param name="flash">1 = white hit flash, negative = red "about to strike" warning</param>
        void SetFx(Critter c, float flash, float dissolve)
        {
            var fx = new Vector4(flash, dissolve, 0, 0);
            foreach (var p in c.Parts) { p.Fx = fx; p.Push(); }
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
            float reach = Reach(), despawn = reach * 1.8f; var way = Player.Velocity; way.y = 0; bool moving = way.sqrMagnitude > 0.5f;
            // anything drawn smaller than this gets the light version of its model
            float few = Look.I != null && Look.I.Rig != null ? Look.I.Rig.UnitsFor(Fx.I.Quality < 0.6f ? 190 : 125) * 0.5f : 0;

            for (int i = Live.Count - 1; i >= 0; i--)
            {
                if (i >= Live.Count) continue;
                var c = Live[i];
                c.T += dt; int detail = c.Radius < few * 0.24f ? 3 : c.Radius < few * 0.42f ? 2 : c.Radius < few ? 1 : 0; if (detail != c.Detail) { c.Detail = detail; foreach (var part in c.Parts) { part.Detail = Mathf.Min(2, detail); part.Shadow = detail < 3; } }
                if (c.Age < 0.45f && c.Digest < 0) { c.Age += dt; c.Root.localScale = Vector3.one * c.Radius * 2 * Pop(Mathf.Min(1, c.Age / 0.45f)); }
                if (c.Digest >= 0)
                {
                    // sucked in: stretches toward the mouth, tumbles, and is gone in a fifth of a second
                    c.Digest += dt / 0.2f;
                    float u = Mathf.Clamp01(c.Digest);
                    c.Pos = Vector3.Lerp(c.DigestFrom, Player.MouthPoint, u * u);
                    var pull = Player.MouthPoint - c.DigestFrom;
                    float slim = 1 - u * u * 0.8f, draw = Mathf.Sin(u * Mathf.PI) * 0.6f;
                    if (pull.sqrMagnitude > 1e-4f) c.Root.rotation = Quaternion.LookRotation(pull) * Quaternion.Euler(0, 0, u * 200);
                    c.Root.position = c.Pos;
                    c.Root.localScale = new Vector3(slim * (1 - draw * 0.4f), slim * (1 - draw * 0.4f), slim * (1 + draw)) * c.Radius * 2;
                    if (u >= 1) { Recycle(c); Live.RemoveAt(i); }
                    continue;
                }
                if (c.Life > 0 && (c.Life -= dt) <= 0) { if (c.Kind.Brain == Brain.Ally) Kill(c, false); else { Recycle(c); Live.RemoveAt(i); } continue; }

                var toP = pp - c.Pos; toP.y = 0;
                float dist = toP.magnitude;
                if (c.Kind.Brain != Brain.Ally && dist > despawn * (moving && Vector3.Dot(toP, way) > 0 ? 0.75f : 1) && !c.Kind.Rare) { Recycle(c); Live.RemoveAt(i); continue; }
                if (c.Kind.Size <= 0 && c.Radius < pr * 0.14f && dist > reach && c.Kind.Brain != Brain.Morsel) { Recycle(c); Live.RemoveAt(i); continue; }

                if (c.Stun > 0) { c.Stun -= dt; c.Vel *= Mathf.Exp(-dt * 3); if (_rng.Chance(dt * 6)) Fx.I.Burst(c.Pos, Palette.Hdr(Palette.Of(Dna.Volt), 2f), 2, 2, c.Radius * 0.3f, 0.3f); }
                else Think(c, toP, dist, pr, dt);
                Move(c, dt);
                Animate(c, dt); if (c.Kind.Brain == Brain.Predator || c.Kind.Brain == Brain.Lancer) Threaten(c, dist, pr, dt);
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
                {
                    // loose pieces hop out, lie there for a heartbeat, then come to whoever is near; what a beaten boss leaves behind comes from anywhere
                    float age = 30 - c.Life, tug = age < 0.5f || Player.RunEnded ? 0 : Player.Pace.Free ? 1 : Mathf.Clamp01(1.25f - dist / (pr * 3 + 1));
                    if (tug > 0) { c.Vel = Vector3.Lerp(c.Vel, -away * (tug * (pr * 8 + 7)), 1 - Mathf.Exp(-dt * 6)); return; }
                    desired = Vector3.zero;
                    break;
                }
                case Brain.Anchored:
                    desired = Vector3.zero;
                    break;
                case Brain.Skittish:
                    float fear = 4 + c.Radius * 4 + pr * 3;
                    c.Scared = canBeEaten && dist < fear && !Player.Hidden;
                    if (c.Scared) desired = Arena.Steer(c, (away + wanderDir * 0.35f).normalized, away) * speed * 1.35f;
                    else desired = Arena.Steer(c, wanderDir, away) * speed * 0.55f;
                    if (c.Scared && !c.Screamed) { c.Screamed = true; c.SquashV -= 5f; OnScared?.Invoke(c); }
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
                        c.Warn = 1;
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
                        c.Warn = 1;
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
                        c.Cooldown = _rng.Range(4.5f, 6f); c.SquashV += 6f;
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
            if (Showing && InTheWay(c.Pos, c.Radius, out var aside)) desired = aside * Mathf.Max(speed * 1.6f, 2.6f);
            c.Vel = Vector3.Lerp(c.Vel, desired, 1 - Mathf.Exp(-dt * k.Turn * 0.6f));
        }

        /// <summary>Is this between the posing creature and the camera, or about to swim right through it from behind? Then this is the way out.</summary>
        bool InTheWay(Vector3 p, float radius, out Vector3 aside)
        {
            aside = Vector3.zero; if (Rig == null || Rig.Cam == null) return false;
            var pp = Player.transform.position; var cam = Rig.Cam.transform.position - pp; cam.y = 0; float far = cam.magnitude; if (far < 0.1f) return false;
            cam /= far; float along = (p.x - pp.x) * cam.x + (p.z - pp.z) * cam.z, side = (p.x - pp.x) * cam.z - (p.z - pp.z) * cam.x;
            if (along + radius < Player.Radius * 0.6f)
            {
                aside = new Vector3(p.x - pp.x, 0, p.z - pp.z); float room = Player.Radius * 2.4f + radius; if (aside.sqrMagnitude > room * room) return false;
                aside = aside.normalized; return true;
            }
            if (along > far + radius + 1 || Mathf.Abs(side) > far * 0.8f + radius) return false;
            aside = new Vector3(cam.z, 0, -cam.x) * (side >= 0 ? 1 : -1); return true;
        }

        /// <summary>The posing creature is solid: whoever drifts into it all the same slides around it.</summary>
        Vector3 AroundTheStar(Vector3 p, float radius)
        {
            var away = p - Player.transform.position; away.y = 0; float room = Player.Radius * 1.5f + radius, d = away.magnitude;
            return d >= room || d < 1e-3f ? p : p + away * ((room - d) / d);
        }

        void BeginDigestTowards(Critter victim, Critter eater)
        {
            // a critter eaten by another critter just vanishes into it with a puff
            Fx.I.Burst(victim.Pos, Palette.Hdr(Palette.Of(victim.Dna), 1.5f), 5, 2, victim.Radius * 0.5f, 0.4f);
            Recycle(victim);
            Live.Remove(victim);
        }

        /// <summary>Where a body rests: walkers stand on their feet, swimmers and flyers hang above the ground.</summary>
        float GroundFor(Critter c)
        {
            var k = c.Kind; bool stands = k.Gait == Gait.Walk || k.Gait == Gait.Drive || k.Gait == Gait.Sway;
            return Arena.HeightAt(c.Pos.x, c.Pos.z) + c.Radius * ((stands ? 0.95f * k.Fat : 0.9f) + k.Lift) + k.Altitude;
        }

        /// <summary>Pops in with a little overshoot, like a bubble.</summary>
        static float Pop(float u) { float v = u - 1; return 1 + 2.4f * v * v * v + 1.4f * v * v; }

        void Move(Critter c, float dt)
        {
            var k = c.Kind;
            if (k.Brain == Brain.Morsel) c.Vel *= Mathf.Exp(-dt * 2f);
            c.Pos += c.Vel * dt; if (Showing) c.Pos = AroundTheStar(c.Pos, c.Radius);
            c.Pos = Arena.Resolve(c.Pos, c.Radius);
            bool stands = k.Gait == Gait.Walk || k.Gait == Gait.Drive || k.Gait == Gait.Sway;
            float bob = stands ? 0 : Mathf.Sin(c.T * 2.1f + c.Wander) * c.Radius * 0.14f;
            c.Pos.y = Mathf.Lerp(c.Pos.y, GroundFor(c) + bob, 1 - Mathf.Exp(-dt * (stands ? 16 : 6)));
            var flat = new Vector3(c.Vel.x, 0, c.Vel.z);
            if (k.Brain == Brain.Lancer && c.State == 1) flat = c.Aim;
            if (flat.sqrMagnitude > 0.01f)
            {
                float target = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                c.Heading = Mathf.MoveTowardsAngle(c.Heading, target, dt * 360f);
            }
            c.Root.SetPositionAndRotation(c.Pos, Quaternion.Euler(0, c.Heading, 0));
        }

        /// <summary>Every body moves by its gait: fish sway, legs run at the pace they cover ground, cars lean, planes bank.</summary>
        void Animate(Critter c, float dt)
        {
            var k = c.Kind; var b = c.Body;
            if (c.Segments != null) Slither(c);
            if (c.Flash > 0) c.Flash = Mathf.Max(0, c.Flash - dt * 6);
            if (c.Age > 0.6f && !b.R.isVisible) { c.LastHeading = c.Heading; return; }

            float len = c.Radius * 2 * k.Fat, spd = Mathf.Sqrt(c.Vel.x * c.Vel.x + c.Vel.z * c.Vel.z), rel = Mathf.Min(6, spd / Mathf.Max(0.05f, len));
            float turn = Mathf.DeltaAngle(c.LastHeading, c.Heading) / Mathf.Max(dt, 1e-4f); c.LastHeading = c.Heading;
            float sway = 0, legs = 0, legPhase = 0, flap = 0, jaw = 0, pitch = 0, yaw = 0, hop = 0, bankTo = 0, stretch = 0;
            switch (k.Gait)
            {
                case Gait.Swim:
                    c.Phase += dt * (4.5f + rel * 4f); sway = k.Sway * (0.55f + Mathf.Min(1, rel * 0.45f)); flap = 0.05f; pitch = -7; bankTo = Mathf.Clamp(-turn * 0.09f, -26, 26);
                    break;
                case Gait.Walk:
                    // the feet cover the ground they claim to: a stride is 0.85 of the body
                    c.Phase += dt * Mathf.Min(24, 7.4f * rel + 0.5f); legPhase = c.Phase; legs = 0.21f * Mathf.Clamp01(rel * 1.6f);
                    hop = Mathf.Abs(Mathf.Sin(c.Phase)) * 0.055f * Mathf.Clamp01(rel); flap = c.Scared ? 0.13f : 0.03f; bankTo = Mathf.Clamp(-turn * 0.03f, -10, 10) + Mathf.Sin(c.Phase) * 4f * Mathf.Clamp01(rel); pitch = c.Scared ? 8 : 0;
                    break;
                case Gait.Drive:
                    c.Phase += dt * 20; hop = Mathf.Abs(Mathf.Sin(c.T * 17)) * 0.008f * rel; bankTo = Mathf.Clamp(turn * 0.05f, -8, 8); pitch = -Mathf.Clamp(rel - 1.2f, 0, 2) * 1.5f;
                    break;
                case Gait.Air:
                    c.Phase += dt * 5; bankTo = Mathf.Clamp(-turn * 0.35f, -32, 32); pitch = k == Kinds.Heli || k == Kinds.Drone ? Mathf.Min(14, rel * 5) : 0; if (k == Kinds.Warden) flap = 0.05f;
                    break;
                case Gait.Spin:
                    c.Phase += dt * 3;
                    if (k == Kinds.Asteroid) { yaw = c.T * 34; pitch = c.T * 21; }
                    else if (k == Kinds.StarSeed) yaw = Mathf.Sin(c.T * 1.3f + c.Wander) * 26;
                    else if (k.Brain == Brain.Morsel) { yaw = c.T * 90; stretch = Mathf.Sin(c.T * 6) * 0.09f; }
                    else { yaw = Mathf.Sin(c.T * 1.1f + c.Wander) * 34; pitch = -16; bankTo = Mathf.Sin(c.T * 1.7f + c.Wander) * 9; sway = 0.04f; }
                    break;
                case Gait.Sway:
                    c.Phase += dt * 2; stretch = Mathf.Sin(c.T * 2.2f + c.Wander) * 0.045f; bankTo = Mathf.Sin(c.T * 1.1f + c.Wander) * 4;
                    break;
                default:
                    c.Phase += dt * 3; sway = k.Sway * 0.6f; flap = 0.06f; pitch = -10; bankTo = Mathf.Sin(c.T * 1.2f + c.Wander) * 5;
                    if (k == Kinds.Jelly) stretch = Mathf.Sin(c.T * 3f) * 0.1f;
                    break;
            }
            // about to strike: coil back, open wide and blush red; then lunge long and thin
            bool hunter = k.Brain == Brain.Predator || k.Brain == Brain.Lancer;
            if (hunter && c.State == 1) { c.Warn = 1; stretch += 0.16f; hop += Mathf.Sin(c.T * 60) * 0.012f; }
            float lunge = hunter && c.State == 2 ? 1 : 0;
            if (k.Jaw != Vector2.zero)
            {
                float want = c.State == 1 ? 0.8f : c.State == 2 ? 0.15f : 0.1f + Mathf.Sin(c.T * 3) * 0.07f;
                c.JawOpen = Mathf.Lerp(c.JawOpen, want, 1 - Mathf.Exp(-dt * 16)); jaw = c.JawOpen;
            }
            c.Bank = Mathf.Lerp(c.Bank, bankTo, 1 - Mathf.Exp(-dt * 7));
            Spring.Step(ref c.Squash, ref c.SquashV, 0, 260, 15, dt, -0.32f, 0.32f);
            float q = Mathf.Clamp(c.Squash + stretch, -0.35f, 0.35f);
            b.T.localScale = new Vector3(1 + q * 0.7f - lunge * 0.14f, 1 - q - lunge * 0.1f, 1 + q * 0.5f + lunge * 0.3f) * k.Fat;
            b.T.localRotation = Quaternion.Euler(pitch, yaw, c.Bank);
            // standing things squash down onto their feet, not into the air
            bool stands = k.Gait == Gait.Walk || k.Gait == Gait.Drive || k.Gait == Gait.Sway;
            b.T.localPosition = new Vector3(0, hop - (stands ? q * 0.48f * k.Fat : 0), 0);

            c.Warn = Mathf.MoveTowards(c.Warn, 0, dt * 5);
            float flash = c.Flash > 0.02f ? c.Flash : c.Warn > 0.02f ? -c.Warn * (0.3f + 0.25f * Mathf.Sin(c.T * 26)) : 0;
            b.Anim = new Vector4(c.Phase, sway, legPhase, legs); b.Anim2 = new Vector4(jaw, k.Jaw.x, k.Jaw.y, flap);
            for (int i = 0; i < c.Parts.Count; i++) { var p = c.Parts[i]; if (p == b || p.Fx.x != flash) { p.Fx = new Vector4(flash, 0, 0, 0); p.Push(); } }

            if (c.Rotor != null) c.Rotor.T.localRotation = Quaternion.Euler(0, c.T * 1300, 0);
            if (c.SirenR != null)
            {
                bool red = ((int)(c.T * 6)) % 2 == 0;
                c.SirenR.T.localScale = Vector3.one * (red ? 1.25f : 0.8f); c.SirenB.T.localScale = Vector3.one * (red ? 0.8f : 1.25f);
                Look.Glow(c.Pos + Vector3.up * c.Radius * 1.4f, red ? SirenRed : SirenBlue, 5f, 1.6f);
            }
            if (c.Turret != null && Player != null)
            {
                var to = Player.transform.position - c.Pos; to.y = 0;
                if (to.sqrMagnitude > 0.01f) c.Turret.T.rotation = Quaternion.RotateTowards(c.Turret.T.rotation, Quaternion.LookRotation(to), dt * 60);
            }
        }

        /// <summary>A red ring under every hunter that is bigger than you. It fades the moment you outgrow it: the plainest way to show who eats whom.</summary>
        void Threaten(Critter c, float dist, float pr, float dt)
        {
            bool on = c.Digest < 0 && pr <= c.Radius * 1.05f && Player.IsAlive && Player.Controllable && dist < 10 + pr * 12;
            c.Threat = Mathf.MoveTowards(c.Threat, on ? 1 : 0, dt * 3.5f); if (c.Threat <= 0) { if (c.Mark != null && c.Mark.enabled) c.Mark.enabled = false; return; }
            if (c.Mark == null)
            {
                var go = new GameObject("danger"); go.transform.SetParent(c.Root, false); go.AddComponent<MeshFilter>().sharedMesh = MeshKit.QuadXZ(); _mark ??= new MaterialPropertyBlock();
                c.Mark = go.AddComponent<MeshRenderer>(); c.Mark.sharedMaterial = Mats.Paint(Palette.Danger, 5); c.Mark.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; c.Mark.receiveShadows = false;
            }
            c.Mark.enabled = true; bool strikes = c.State == 1; float beat = strikes ? 1.14f : 1 + 0.035f * Mathf.Sin(c.T * 5), size = 1.7f * beat * (0.7f + 0.3f * Tw.Back(c.Threat));
            var t = c.Mark.transform; t.SetPositionAndRotation(new Vector3(c.Pos.x, Arena.HeightAt(c.Pos.x, c.Pos.z) + 0.05f + c.Radius * 0.04f, c.Pos.z), Quaternion.Euler(0, c.T * (strikes ? 160 : 34), 0)); t.localScale = new Vector3(size, size, size);
            var tint = Palette.Hdr(Palette.Danger, strikes ? 1.5f : 1); tint.a = c.Threat * (strikes ? 1 : 0.72f); _mark.SetColor("_Color", tint); c.Mark.SetPropertyBlock(_mark);
        }
        MaterialPropertyBlock _mark;

        static readonly Color SirenRed = Palette.Hex(0xFF2A3C), SirenBlue = Palette.Hex(0x2A7AFF);

        /// <summary>The eel's body follows its head link by link, with a wave running down it.</summary>
        void Slither(Critter c)
        {
            float coil = c.State == 1 ? 0.6f : 1f, gap = c.Radius * 0.72f * coil;
            var back = -(Quaternion.Euler(0, c.Heading, 0) * Vector3.forward); var side = Vector3.Cross(back, Vector3.up);
            var prev = c.Pos + back * c.Radius * 0.35f;
            for (int i = 0; i < c.Segments.Length; i++)
            {
                var s = c.Segments[i].T; var d = s.position - prev;
                var dir = d.sqrMagnitude < 1e-4f ? back : d.normalized;
                var want = prev + dir * gap + side * (Mathf.Sin(c.T * 7 - i * 0.9f) * c.Radius * 0.1f);
                s.position = want;
                var look = prev - want; if (look.sqrMagnitude > 1e-6f) s.rotation = Quaternion.LookRotation(look);
                prev = want;
            }
        }
    }
}
