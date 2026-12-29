using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    public enum RunState { Lair, Playing, Evolving, Paused, Dying, BossIntro, StageClear, Results }

    public sealed class RunResult
    {
        public bool Cleared, BossKilled;
        public float Biomass, Seconds;
        public int Kills, Evolutions, Essence, Tier, Stage = 1, Buildings;
        public int Eons, Ascension, Bosses;
        public bool Daily;
        public string Build;
        public List<string> Mutations = new List<string>();
        public bool Doubled;
        public bool Abandoned;   // the player chose END RUN
        public int Seed;
        public int BestChain, Hunts, HuntEssence, Xp, LevelsUp;
        /// <summary>How long you got, in metres.</summary>
        public double Size;
        public bool BestSize, BestBiomass;
    }

    /// <summary>
    /// The run loop: hatch, feed, evolve, survive the Matriarch, consume the pool. Owns pacing decisions
    /// (evolution timing, boss trigger, revives, rewards) and tells the ad manager when interruption is unacceptable.
    /// </summary>
    public sealed class RunController : MonoBehaviour, IGameplayGate
    {
        public ServicesHub Services;
        public PlayerCreature Player; public Ecosystem Eco; public Arena Arena; public Hazards Hazards;
        public Matriarch Boss; public CameraRig Rig; public AudioDirector Audio; public UIRoot UI; public Projectiles Proj;
        public Town Town; public Military Military; public Bastion Bastion; public Crumbs Crumbs;
        public System.Action<int> OnStageChanged;
        /// <summary>1 the tide pool, 2 Harrowgate, 3 Kessler Metropolis, 4 Planet Devourer, 5 The Hungering Dark.</summary>
        public int Stage { get; private set; } = 1;
        public IBoss ActiveBoss => Stage >= 2 ? (IBoss)Bastion : Boss;
        /// <summary>Lab, traits, Ascension and the daily mutator folded together for this run.</summary>
        public RunMods Mods { get; private set; } = new RunMods();
        public int StartStage { get; private set; } = 1;
        public bool IsDaily { get; private set; }
        int _buildingsDestroyed, _bossesThisRun, _stageDashes, _maxStarsThisStage;
        bool _hurtDuringBoss;
        float _bossSpawnTime;
        bool _runEnded;   // set once by FinishRun: payout, results and world shutdown happen exactly once
        public RunState State { get; private set; } = RunState.Lair;
        public float RunTime { get; private set; }
        public int RerollsLeft { get; private set; }
        /// <summary>Second chances taken in this run, not counting the one from the Eternal trait.</summary>
        public int Revives { get; private set; }
        /// <summary>How often a run may go on after a video. Without videos (new or young players) it goes on once, for free.</summary>
        public const int MaxRevives = 2;
        bool _eternalUsed;
        public RunResult LastResult { get; private set; }
        public int Seed { get; private set; }
        public float Threat { get; private set; }

        bool _bossSpawned, _bossDone;
        int _lastTier;
        float _evoDelay = -1, _bossCountdown = -1, _dyingT, _clearT;
        // Evolve screens never chain: the pacer spaces them out (20 s of play), holds them through boss fights and
        // dev jumps; only a boss's gift skips the gap. See OMX.Core.EvolutionPacer.
        readonly EvolutionPacer _pacer = new EvolutionPacer();
        bool _giftPending;
        public double EvolveGap => _pacer.SinceLastOpen;
        readonly HashSet<string> _seenThisSave = new HashSet<string>();
        Rng _offerRng;

        /// <summary>The boss is on its way: no new hunts, all eyes on the horizon.</summary>
        public bool BossComing => _bossCountdown >= 0 && !_bossSpawned;

        public bool IsCriticalMoment => State != RunState.Lair && State != RunState.Results && !_breakOpen;
        public bool IsOnline => Application.internetReachability != NetworkReachability.NotReachable || Application.isEditor;

        public void Init()
        {
            Player.OnEvolutionReady += _ => { Fx.I.Ring(Player.transform.position, Palette.Hdr(Palette.Accent, 3f), Player.Radius, Player.Radius * 4, 0.6f); Audio.Play("ding", 0.7f, 1f); };
            Player.OnAte += OnAte;
            if (Bootstrap.Dev) Player.DevTally = (src, v) => { if (ActiveBoss.Active || Stage >= 3) { _devTally.TryGetValue(src, out float t); _devTally[src] = t + v; } };
            Player.OnDied += OnDied;
            Player.OnHurt += _ => { if (ActiveBoss.Active) _hurtDuringBoss = true; };
            Player.OnSecondWind = () => UI.Toast("SECOND WIND!", "Not today!", Palette.Accent);
            Eco.OnKilled += c => { Player.Kills++; };
            Boss.OnIntroDone += IntroDone;
            Bastion.OnIntroDone += IntroDone;
            Boss.OnDefeated += OnBossDefeated;
            Bastion.OnDefeated += OnBastionDefeated;
            Player.BossHook = (p, r, dmg) => { var b = ActiveBoss; if (b.Active && (p - b.Position).magnitude < r + b.Radius * 0.6f) b.Damage(dmg); };
            Player.BossAim = (p, range) => ActiveBoss.AimPoint(p, range);
            Proj.HitBoss = (p, r, dmg) => ActiveBoss.HitTest(p, r, dmg);
            Town.OnDestroyed += b =>
            {
                if (!b.KilledByPlayer || _runEnded) return;   // gunships, artillery and the Bastion wreck the town too; that isn't the player's noise
                Military.OnBuilding(b);
                if (b.Tree) return;
                _buildingsDestroyed++;
                Track("buildings");
                Services.Ads.NotifyGameplay();
                if (_seenThisSave.Add("b:" + b.Kind)) { Services.Save.codex.Add("b:" + b.Kind); CodexChanged(); UI.Toast(b.Kind.ToUpperInvariant() + " EATEN!", "First one! A new discovery.", Palette.Of(b.Dna)); }
            };
            Military.BossFight = () => ActiveBoss.Active;
            Military.OnStarsChanged = stars =>
            {
                _maxStarsThisStage = Mathf.Max(_maxStarsThisStage, stars);
                if (stars > 0 && State == RunState.Playing) UI.Toast("ALERT " + stars + "!", StarText(stars), Palette.Danger, "ui_siren");
            };
            foreach (var c in Services.Save.codex) _seenThisSave.Add(c);
        }

        void IntroDone() { if (State == RunState.BossIntro) { State = RunState.Playing; Player.Controllable = true; } _pacer.BossBarShown(); }

        /// <summary>Opens the next Evolve screen by itself in a quiet moment. When a boss is on its way nothing is held back: nobody should meet it with a power still in the pocket.</summary>
        bool CanOpenEvolve() => Player.IsAlive && (_pacer.CanOpen(Player.Genome.PendingEvolutions, State == RunState.BossIntro, ActiveBoss.Active, _giftPending) || (BossComing && State == RunState.Playing && Player.Genome.PendingEvolutions > 0));
        /// <summary>The EVOLVE button: whoever taps it gets the choice at once, even in the middle of a boss fight.</summary>
        public void EvolveNow()
        {
            if (State != RunState.Playing || !Player.IsAlive || Player.Genome.PendingEvolutions <= 0 || _breakOpen) return;
            if (ActiveBoss.Active && ActiveBoss.Hp <= 0) return;   // his last moment has its own clock
            _evoDelay = -1; OpenEvolution();
        }

        string StarText(int s) => Stage switch
        {
            3 => s switch { 1 => "Police cruisers are coming.", 2 => "Robot soldiers are coming.", 3 => "Gunships over the city!", 4 => "Heavy tanks are rolling in!", _ => "Hunter drones! Hide or fight." },
            4 => s switch { 1 => "Fighter jets are coming.", 2 => "Drone swarms launched!", 3 => "Giant tanks are rolling in!", 4 => "Every army on the planet is coming!", _ => "Total war! Hide or fight." },
            5 => s switch { 1 => "The suns have noticed you.", 2 => "Meteors are after you.", 3 => "More suns. Angrier suns.", 4 => "The whole sky is falling on you.", _ => "The Star King is awake." },
            _ => s switch { 1 => "Police cars are coming.", 2 => "Soldiers are coming.", 3 => "Helicopters in the air!", 4 => "Tanks are rolling in!", _ => "Hunter drones! Hide or fight." },
        };

        // ------------------------------------------------------------------ stages

        /// <summary>Put the player, ecosystem, projectiles and mood into the pool or the town.</summary>
        void SetStage(int stage)
        {
            Stage = stage;
            bool town = stage >= 2;
            Arena.gameObject.SetActive(!town); Hazards.gameObject.SetActive(!town);
            Town.gameObject.SetActive(town);
            WorldBase world = town ? (WorldBase)Town : Arena;
            Eco.Arena = world; Player.Arena = world; Proj.Arena = world; Proj.Stage = stage;
            Eco.Stage = stage;
            Rig.ZoomScale = town ? 1.45f : 1f;
            if (!town) Military.End();
            if (Crumbs != null) Crumbs.On = !town;
            OnStageChanged?.Invoke(stage);
        }


        static readonly string[] StageIntro =
        {
            "", "",
            "People, cars, houses. All of it looks delicious.",
            "Taller, shinier, crunchier. Robots taste like tin.",
            "Cities are crumbs now. The oceans look like soup.",
            "Moons, planets, stars. The biggest buffet there is.",
        };

        /// <summary>Move into a town-engine world (Harrowgate and everything after it).</summary>
        void EnterTownStage(int stage)
        {
            float began = Time.realtimeSinceStartup;
            Boss.Despawn(); Bastion.Despawn(); Proj.ClearAll(); Eco.Clear();
            Town.Clear();
            Town.BuildLayout(Seed + (stage - 2) * 7919, stage);
            SetStage(stage);
            Player.Genome.Arrive(stage);
            // scale the creature into the new world: it arrives at the size it was when it broke out of the pool
            Player.SetWorldScale(stage >= 3 ? Player.Genome.Radius / 2.4f : 1f); Player.BiomassScale = Stages.BiteWorth[stage]; Player.Stage = stage; Player.Pace.Reset();
            Player.PlaceAt(Town.PlayerStart);
            Player.Heal(1f);
            Rig.Yaw = 0; Rig.Cinematic(Player.transform.position, 20, 0); Rig.SnapToTarget();
            Eco.SpawningEnabled = true; Eco.PreyTarget = Mathf.RoundToInt((stage >= 4 ? 40 : 46) * Mods.PreyMul);
            Eco.Populate(30);
            Military.Layout = stage; Military.Rate = Mods.MilitaryRate;
            Military.Begin(0.4f);   // every world starts unaware: an alerted army is a free buffet for auto-weapons
            Bastion.Configure(stage); Bastion.HealthMul = Mods.BossHealth; Bastion.DamageTakenMul = Mods.BossDamage;
            _pacer.Hold();   // carried-over evolutions wait a beat into the new world
            _bossSpawned = false; _bossDone = false; _bossCountdown = -1; _buildingsDestroyed = 0;
            _stageDashes = Player.Dashes; _maxStarsThisStage = 0;
            Feel.I?.WorldChanged(); UI.DropNotes();   // no news from the last world
            State = RunState.Playing;
            Player.Controllable = true;
            UI.ShowHud();
            UI.Flash(Color.white, 1f);
            UI.BigTitle(Stages.Name(stage).ToUpperInvariant(), StageIntro[stage], 4.5f);
            Audio.Play("tier", 1f, 0.8f);
            if (Services.Save.bestStage < stage) Services.Save.bestStage = stage;
            Services.Persist();
            Debug.Log($"[OMX] World {stage} built in {(Time.realtimeSinceStartup - began) * 1000:0} ms");
            Services.Analytics.Track("stage_start", ("stage", stage.ToString()), ("t", RunTime.ToString("0")), ("biomass", Player.Genome.BiomassTotal.ToString("0")));
        }

        void EnterStage2() => EnterTownStage(2);

        // ------------------------------------------------------------------ progression bookkeeping

        /// <summary>One stat event: lifetime achievements and today's goals both listen.</summary>
        public void Track(string stat, long n = 1)
        {
            var s = Services.Save;
            Achievements.AddStat(s, stat, n);
            DailyGoals.Track(s, stat, (int)n);
        }

        void CodexChanged()
        {
            var s = Services.Save;
            Achievements.SetStat(s, "codex", s.codex.Count);
            int muts = 0; foreach (var c in s.codex) if (c.StartsWith("m:")) muts++;
            Achievements.SetStat(s, "mutations_seen", muts);
        }

        // ------------------------------------------------------------------ dev shortcuts (?dev=1 only, wired in Bootstrap)

        readonly Rng _devRng = new Rng(5);

        void OutgrowMicroWorld()
        {
            Eco.OutgrowMicroWorld(); Feel.I?.WorldChanged();
            OnStageChanged?.Invoke(Stage);   // same pond, new light: the reef
            Rig.Pull = 0.45f; Rig.Shake(0.25f);
            _evoDelay = 3.4f;   // let the moment land before the Evolve screen covers it
            Fx.I.Ring(Player.transform.position, Palette.Hdr(Palette.Accent, 2.5f), Player.Radius, Player.Radius * 14, 1.2f);
            UI.BigTitle("GOODBYE, GERMS!", "You are big enough for fish now.", 3.4f);
            Services.Analytics.Track("pond_fish", ("t", RunTime.ToString("0")));
        }

        void DevSettle()
        {
            Player.Mutated();
            Player.Heal(1f);
            _lastTier = Player.Genome.Tier;
            _evoDelay = -1;
            _pacer.Hold();   // dev jumps never surface Evolve screens (their picks were applied silently)
        }

        /// <summary>F9: straight to Harrowgate at the normal Stage 2 starting size (end of the pool), no Evolve screens.</summary>
        public void DevJumpToStage2()
        {
            if (State != RunState.Playing && State != RunState.BossIntro) return;
            if (Stage >= Stages.Count) return;
            int next = Stage + 1;
            Boss.Despawn(); Bastion.Despawn();
            Player.Genome.GrowSilently(next == 2 ? Genome.TierThreshold(5) : Stages.StartBiomass[next], _devRng);
            DevSettle();
            EnterTownStage(next);
            UI.Toast("DEV: STAGE " + next, $"Biomass {Player.Genome.BiomassTotal:0}, {Genome.TierNames[Player.Genome.Tier]}", Palette.Warning);
        }

        /// <summary>F8: start the Bastion fight now at the normal boss-fight size, without queuing evolutions.</summary>
        public void DevBastion()
        {
            if (State != RunState.Playing) return;
            if (Stage == 1) DevJumpToStage2();
            if (Stage < 2 || Bastion.Active) return;
            Player.Genome.GrowSilently(Stages.BossAt[Stage], _devRng);
            DevSettle();
            _bossCountdown = -1;
            SpawnBoss();
        }

        /// <summary>F10: grow one size tier right now (visibly), auto-picking the evolutions on the way.</summary>
        public void DevGrowTier()
        {
            if (State != RunState.Playing) return;
            var g = Player.Genome;
            float target = g.Tier + 1 < Genome.TierNames.Length ? Genome.TierThreshold(g.Tier + 1) : g.BiomassTotal * 1.35f;
            g.GrowSilently(target, _devRng);
            Player.Mutated();
            UI.Toast("DEV: GROW", $"Biomass {g.BiomassTotal:0}, radius {g.Radius:0.0}", Palette.Warning);
        }

        // ------------------------------------------------------------------ flow

        public void EnterLair()
        {
            Time.timeScale = 1;
            State = RunState.Lair;
            Player.Controllable = false;
            Boss.Despawn(); Bastion.Despawn();
            Rig.FrameAlso = null;
            Proj.ClearAll();
            Eco.Clear(); Eco.FishPhase = false;
            SetStage(1);
            Eco.Showing = true; Eco.SpawningEnabled = true; Eco.PreyTarget = 40; Eco.PredatorScale = 0.6f;
            Player.BeginRun(new Genome());   // the lair shows a fresh hatchling
            Player.Controllable = false;
            Eco.Populate(24); if (Crumbs != null) Crumbs.On = false;
            Rig.Cam.farClipPlane = 36;   // a low camera would draw the whole pond; past this there is only haze (OmxHaze)
            UI.DropNotes(); UI.ShowLair();
            Audio.Intensity = 0; Audio.Menu = true;
        }

        /// <summary>The number to beat: the most you ever ate in one run. 0 on the first run, and once it is beaten.</summary>
        public float Record { get; private set; }

        /// <summary>Runs finished since the app was opened. Questions (birthday, consent) come between two games, never as the first thing somebody sees.</summary>
        public int RunsSinceOpen { get; private set; }

        public void StartRun() => StartRun(1, false);

        /// <summary>
        /// Begin a run. <paramref name="startStage"/> above 1 is Stage Select: the genome regrows to that world's entry size
        /// (its mutations picked for you) and the run starts there. <paramref name="daily"/> plays today's fixed seed and
        /// mutator at Ascension 0; clearing its first stage completes the Daily Seed.
        /// </summary>
        public void StartRun(int startStage, bool daily)
        {
            var save = Services.Save;
            var now = System.DateTime.UtcNow;
            IsDaily = daily;
            StartStage = daily ? 1 : Mathf.Clamp(startStage, 1, Mathf.Min(Stages.Count, save.bestStage));
            Seed = daily ? DailyChallenge.SeedFor(now) : save.seed != 0 ? save.seed : Random.Range(1, 999999);
            Mods = RunMods.For(save, daily ? 0 : save.ascension, daily ? DailyChallenge.MutatorFor(now).Id : null);
            if (Arena.Seed != Seed) RebuildArena(Seed); else Arena.Restock();
            Eco.FishPhase = false;   // before the light is set: every run starts among germs
            SetStage(1);
            Eco.Clear(); Proj.ClearAll(); Boss.Despawn(); Bastion.Despawn();
            _buildingsDestroyed = 0; _bossesThisRun = 0; _stageDashes = 0; _maxStarsThisStage = 0;
            var g = new Genome();
            g.SetBonus(Mods.Bonus);
            for (int i = 0; i < Mods.StartEvolutions; i++) g.GrantEvolution();
            if (Mods.StartBiomass > 0) g.Feed(Mods.StartBiomass, Dna.Flesh);
            _offerRng = new Rng(Seed * 31 + save.runs);
            Player.Mods = Mods;
            Player.BeginRun(g); Player.BiomassScale = Stages.BiteWorth[1]; Player.Stage = 1; Player.Pace.Reset();
            Boss.HealthMul = Mods.BossHealth; Boss.DamageTakenMul = Mods.BossDamage; UI.DropNotes();
            Rig.Target = Player.transform; Rig.SnapToTarget(); Rig.Release();   // one long move from the home screen's close-up into the game, with the creature in the middle all the way
            Eco.Showing = false; Eco.SpawningEnabled = true; Eco.PreyTarget = Mathf.RoundToInt(58 * Mods.PreyMul); Eco.PredatorScale = Mods.PredatorScale; Eco.PredatorGrace = 25f;
            Eco.Populate(38); Crumbs?.BeginRun(Seed); Rig.Cam.farClipPlane = 600;
            RerollsLeft = Mods.FreeRerolls; _tookTwo = false; Picks = 1; SecondPick = false;
            _runEnded = false; _afterBreak = null; _breakOpen = false; _outro = -1;
            Revives = 0; _eternalUsed = false; _bossSpawned = false; _bossDone = false; _lastTier = 0; RunTime = 0;
            float from = StartStage > 1 ? Stages.StartBiomass[StartStage] : g.BiomassTotal; Record = save.runs > 0 && save.bestBiomass > from * 1.02f ? save.bestBiomass : 0;
            _evoDelay = g.PendingEvolutions > 0 ? 1.2f : -1; _bossCountdown = -1;
            _pacer.Reset(); _giftPending = false;
            Feel.I?.BeginRun(Seed); Audio.Menu = false;
            Player.Controllable = true;
            State = RunState.Playing;
            UI.ShowHud(); UI.ResetStickHint();
            Services.Analytics.Track("run_start", ("seed", Seed.ToString()), ("run", save.runs.ToString()), ("stage", StartStage.ToString()),
                ("asc", (daily ? 0 : save.ascension).ToString()), ("daily", daily ? "1" : "0"));
            Services.Ads.NotifyGameplay();
            if (StartStage > 1)
            {
                // Stage Select: regrow to the world's entry size with auto-picked mutations, then go straight there
                g.Arrive(StartStage); g.GrowSilently(Stages.StartBiomass[StartStage], _offerRng);
                Player.Mutated();
                _lastTier = g.Tier;
                _evoDelay = -1;
                EnterTownStage(StartStage);
                _pacer.Hold();
                UI.Toast("READY TO EAT!", $"{g.Evolutions} powers grown back", Palette.Accent);
                return;
            }
            if (daily)
            {
                var mu = DailyChallenge.MutatorFor(now);
                UI.BigTitle("DAILY RUN: " + mu.Name.ToUpperInvariant(), mu.Blurb + ". Beat the boss to finish it.", 4f);
            }
            else UI.BigTitle("THE POND", save.ascension > 0 ? "Ascension " + save.ascension + ". The pond remembers you." : "Eat what is smaller. Run from what is not.", 3f);
            Audio.Play("hatch", 0.8f, 1f);
        }

        void RebuildArena(int seed)
        {
            foreach (Transform c in Arena.transform) Destroy(c.gameObject);
            Arena.Obstacles.Clear(); Arena.VentSpots.Clear();
            Arena.Build(seed);
            foreach (Transform c in Hazards.transform) Destroy(c.gameObject);
            Hazards.Build();
            Eco.Init(seed);
        }

        void Update()
        {
            Services.Ads.Tick();   // real-time ad timeout, runs even while the game is paused
            TickBreak();
            float dt = Time.deltaTime;
            if (State == RunState.Playing || State == RunState.BossIntro)
            {
                RunTime += dt;
                UpdateThreat();
                if (Bootstrap.Dev) DevTallyTick(dt);
                int tier = Player.Genome.Tier;
                if (tier > _lastTier) { _lastTier = tier; TierUp(tier); }
                if (Record > 0 && Player.Genome.BiomassTotal > Record) { Record = 0; Feel.I?.NewRecord(); }
                if (Stage == 1 && !Eco.FishPhase && Player.Genome.ThresholdsCrossed >= Kinds.PondFishAt) OutgrowMicroWorld();
                // keep the boss and the player in frame together once its intro is over
                var boss = ActiveBoss;
                Rig.FrameAlso = boss.Active && State == RunState.Playing ? boss.Position : (Vector3?)null;
                Rig.FrameAlsoRadius = boss.Radius;
                if (State == RunState.Playing)
                {
                    _pacer.Advance(dt);
                    // a short beat after the threshold glow, then open only if the pacer still allows it
                    if (_evoDelay >= 0) { _evoDelay -= dt; if (_evoDelay < 0 && CanOpenEvolve()) OpenEvolution(); }
                    else if (CanOpenEvolve()) _evoDelay = 0.6f;
                }
                if (!_bossSpawned && Player.Genome.BiomassTotal >= Stages.BossAt[Stage] * Mods.BossAtMul && _bossCountdown < 0)
                {
                    _bossCountdown = 4f;
                    switch (Stage)
                    {
                        case 2: UI.BigTitle("THE ARMY BASE OPENS ITS GATES", "Something with a lot of legs is marching out.", 3.5f); break;
                        case 3: UI.BigTitle("THE HANGAR DOORS OPEN", "A robot as big as a tower is coming for you.", 3.5f); break;
                        case 4: UI.BigTitle("THE PLANET FIGHTS BACK", "Something made of lava is climbing out.", 3.5f); break;
                        case 5: UI.BigTitle("THE STARS GO QUIET", "Something old has opened its eye.", 3.5f); break;
                        default: UI.BigTitle("THE POND GOES QUIET", "Something huge is waking up in the middle.", 3.5f); break;
                    }
                    Audio.Play("sting", 1f, 1f); Audio.Play("roar_" + Stage, 0.5f, 0.8f); Haptics.Thud();
                    Rig.Shake(0.4f);
                }
                if (_bossCountdown >= 0 && !_bossSpawned)
                {
                    if (_bossCountdown > 1 || Player.Genome.PendingEvolutions <= 0) _bossCountdown -= dt;   // it waits until every power is picked
                    if (_bossCountdown < 0) SpawnBoss();
                }
                Audio.Intensity = Mathf.MoveTowards(Audio.Intensity, ActiveBoss.Active ? 2 : Mathf.Max(Threat, Stage >= 2 ? Mathf.Min(1, Military.Stars * 0.3f) : 0), dt * 0.6f);
            }
            if (State == RunState.Dying)
            {
                _dyingT += Time.unscaledDeltaTime;
                Time.timeScale = Mathf.MoveTowards(Time.timeScale, 0.15f, Time.unscaledDeltaTime * 2);
            }
            if (State == RunState.StageClear && _clearT < 7.5f)
            {
                _clearT += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(_clearT / 6f);
                Rig.Cinematic(Player.transform.position, Mathf.Lerp(20, 170, u * u), 1, Mathf.Lerp(55, 86, u));
                if (_clearT >= 7.5f) { if (Stage < Stages.Count) Break(Placements.StageComplete, () => { if (State == RunState.StageClear && Stage < Stages.Count) UI.ShowWorldClear(_prize.eggs, _prize.essence); }); else FinishRun(true); }
            }
        }

        void UpdateThreat()
        {
            float t = 0;
            var pp = Player.transform.position;
            foreach (var c in Eco.Live)
            {
                if (!c.Alive || !c.Hostile || c.Radius < Player.Radius) continue;
                float d = (c.Pos - pp).magnitude;
                if (d < 10 + c.Radius * 3) t = Mathf.Max(t, 1 - d / (10 + c.Radius * 3) + 0.4f);
            }
            Threat = Mathf.Clamp01(t);
        }

        void TierUp(int tier)
        {
            string name = Genome.TierNames[tier].ToUpperInvariant();
            bool newBody = CreatureBody.FormFor(tier) != CreatureBody.FormFor(tier - 1);
            UI.BigTitle(name, TierFlavor(tier), 2.4f);
            Feel.I?.TierUp(newBody);
            UI.Flash(Palette.Accent, 0.3f);
            Services.Analytics.Track("tier_up", ("tier", tier.ToString()), ("t", RunTime.ToString("0")));
        }

        static string TierFlavor(int t) => t switch
        {
            1 => "The bugs that chased you are food now.",
            2 => "The whole pond is watching out for you.",
            3 => "Hunters think twice now.",
            4 => "Nothing in this pond is bigger than you. Almost nothing.",
            5 => "King of the pond. The shore is close.",
            6 => "Houses are snacks. Cars are mints.",
            7 => "The skyline is starting to look edible.",
            8 => "The town is yours. The army knows it.",
            9 => "Houses crumble when you lean on them.",
            10 => "Every screen in the city is showing your face.",
            11 => "Skyscrapers are just tall snacks now.",
            12 => "Continents look like crusts of bread.",
            13 => "Oceans slosh when you turn around.",
            14 => "The planet is running out of planet.",
            15 => "Planets drift toward you like crumbs.",
            16 => "Your shadow is blotting out the sun.",
            _ => "There is nothing left that is bigger than you.",
        };

        // dev only: where the biomass comes from during a boss fight, logged every 5 s (browser console with ?dev=1)
        readonly System.Collections.Generic.Dictionary<string, float> _devTally = new System.Collections.Generic.Dictionary<string, float>();
        float _devTallyT;
        void DevTallyTick(float dt)
        {
            if (!ActiveBoss.Active && Stage < 3) { _devTally.Clear(); _devTallyT = 0; return; }
            _devTallyT += dt;
            if (_devTallyT < 5f) return;
            var sb = new System.Text.StringBuilder("[OMX] dev: stage " + Stage + (ActiveBoss.Active ? " boss" : "") + " biomass over ").Append(_devTallyT.ToString("0.0")).Append("s:");
            float sum = 0;
            foreach (var kv in _devTally) { sb.Append(' ').Append(kv.Key).Append('=').Append(kv.Value.ToString("0")); sum += kv.Value; }
            sb.Append("  total=").Append(sum.ToString("0")).Append("  pending=").Append(Player.Genome.PendingEvolutions);
            Debug.Log(sb.ToString());
            _devTally.Clear(); _devTallyT = 0;
        }

        void OnAte(Critter c, float value)
        {
            Services.Ads.NotifyGameplay();
            if (Stage >= 2) Military.OnAte(c);
            if (c.Kind.Brain != Brain.Morsel && c.Kind.Brain != Brain.Ally)
            {
                Track("eat");
                if (Kinds.IsVehicle(c.Kind)) Track("cars");
                if (c.Kind.Military) Track("military");
                int eggs = Services.Save.eggs, star = Album.Eat(Services.Save, c.Kind.Id);
                if (Services.Save.eggs > eggs) UI.Toast("YOU GOT AN EGG!", Album.EggEvery + " album stars. Open it after this run.", Feel.Gold, "ui_egg");
                if (star > 1) { UI.Toast(c.Kind.Name.ToUpperInvariant() + (star == 2 ? ": 2 STARS" : ": 3 STARS"), $"{Album.StarAt[star - 1]} eaten  ·  +{Album.StarPay[star - 1]} Essence", Feel.Gold); Audio.Play("star", 0.7f, 1f); }
            }
            string key = "c:" + c.Kind.Id;
            if (c.Kind.Brain != Brain.Morsel && c.Kind.Brain != Brain.Ally && _seenThisSave.Add(key))
            {
                Services.Save.codex.Add(key);
                CodexChanged();
                UI.Toast("NEW: " + c.Kind.Name.ToUpperInvariant(), $"First star in your album  ·  +{Album.StarPay[0]} Essence", Palette.Of(c.Dna));
            }
        }

        // ------------------------------------------------------------------ evolution

        List<MutationDef> _offer;
        bool _tookTwo;
        /// <summary>How many cards may still be picked on this screen.</summary>
        public int Picks { get; private set; } = 1;
        /// <summary>The first of two cards has been picked.</summary>
        public bool SecondPick { get; private set; }
        /// <summary>Two cards for a video, once per run. Not in the first run and not before the player knows what a card does.</summary>
        public bool CanTakeTwo => !_tookTwo && Picks == 1 && !SecondPick && _offer.Count >= 3 && Services.Save.runs > 0 && Player.Genome.Evolutions >= 2;

        public void TakeTwo() => Services.Ads.ShowRewarded(Placements.TakeTwo, _ =>
        {
            if (State != RunState.Evolving || _tookTwo) return; _tookTwo = true; Picks = 2; Player.Genome.GrantEvolution(); UI.ShowEvolution(_offer, Player.Genome);
        });

        void OpenEvolution()
        {
            if (State != RunState.Playing || Player.Genome.PendingEvolutions <= 0) return;   // one Evolve screen at a time
            _offer = Evolution.Offer(Player.Genome, _offerRng, Mods.OfferCount, Mods.RareLuck);
            foreach (var gift in new[] { ("matriarch_infection", "crown"), ("bastion_core", "reactor") })
                if (Player.Genome.Flags.Contains(gift.Item1) && Player.Genome.CanTake(MutationCatalog.Get(gift.Item2)) && !_offer.Exists(m => m.Id == gift.Item2))
                {
                    if (_offer.Count >= Mods.OfferCount) _offer[0] = MutationCatalog.Get(gift.Item2); else _offer.Insert(0, MutationCatalog.Get(gift.Item2));
                }
            if (_offer.Count == 0)
            {
                // every mutation is maxed: spend all pending evolutions silently and carry on (never strand the stage clear)
                while (Player.Genome.PendingEvolutions > 0) Player.Genome.SkipEvolution();
                if (_bossDone && State == RunState.Playing) BeginStageClear();
                return;
            }
            _pacer.Opened(); Picks = 1; SecondPick = false;
            _giftPending = false;
            State = RunState.Evolving;
            Time.timeScale = 0;
            Player.Controllable = false;
            Audio.Play("evolve", 0.9f, 1f); Haptics.Bump();
            UI.ShowEvolution(_offer, Player.Genome);
            Services.Analytics.Track("evolution_offer", ("n", (Player.Genome.Evolutions + 1).ToString()), ("dominant", Player.Genome.Dominant.ToString()));
        }

        public bool CanAdReroll => Services.Ads.CanShow(Placements.MutationReroll, out _);

        public void Reroll(bool viaAd)
        {
            if (viaAd)
            {
                Services.Ads.ShowRewarded(Placements.MutationReroll, grant => { DoReroll(); });
                return;
            }
            if (RerollsLeft <= 0) return;
            RerollsLeft--;
            DoReroll();
        }

        void DoReroll()
        {
            _offer = Evolution.Offer(Player.Genome, _offerRng, Mods.OfferCount, Mods.RareLuck);
            Audio.Play("shake", 0.8f, 1f);
            UI.ShowEvolution(_offer, Player.Genome);
            Services.Analytics.Track("evolution_reroll");
        }

        public void Choose(MutationDef m)
        {
            if (!Player.Genome.Apply(m.Id)) return;
            if (!Services.Save.codex.Contains("m:" + m.Id)) { Services.Save.codex.Add("m:" + m.Id); CodexChanged(); }
            Track("evolve");
            Player.Mutated();
            if (Picks > 1 && _offer.Count > 1)
            {
                Picks--; SecondPick = true; _offer.Remove(m); Audio.Play(m.Rarity == Rarity.Common ? "pick" : "rare", 0.9f, 1f); Haptics.Thud();
                Services.Analytics.Track("evolution_chosen", ("id", m.Id), ("level", Player.Genome.Level(m.Id).ToString())); UI.ShowEvolution(_offer, Player.Genome); return;
            }
            UI.HideEvolution();
            Time.timeScale = 1;
            State = RunState.Playing;
            Player.Controllable = true;
            Audio.Play(m.Rarity == Rarity.Common ? "pick" : "rare", 0.9f, 1f); Haptics.Thud();
            Fx.I.Burst(Player.transform.position, Palette.Hdr(Palette.Rarity(m.Rarity), 3f), 30, 7, Player.Radius * 0.45f, 1f); Fx.I.Stars(Player.transform.position, Palette.Rarity(m.Rarity), m.Rarity == Rarity.Common ? 8 : 18, Player.Radius * 1.2f, Player.Radius * 7);
            Fx.I.Confetti(Player.transform.position + Vector3.up * Player.Radius, Player.Radius, m.Rarity == Rarity.Common ? 16 : 40);
            Fx.I.Ring(Player.transform.position, Palette.Hdr(Palette.Of(m.Dna), 3f), Player.Radius * 0.5f, Player.Radius * 7, 0.8f);
            Rig.Punch(0.12f);
            UI.Flash(Palette.Of(m.Dna), m.Rarity == Rarity.Legendary ? 0.6f : 0.3f);
            UI.Toast(m.Name.ToUpperInvariant() + (Player.Genome.Level(m.Id) > 1 ? " " + Roman(Player.Genome.Level(m.Id)) : ""), Player.Genome.BuildTitle, Palette.Of(m.Dna));
            Services.Analytics.Track("evolution_chosen", ("id", m.Id), ("level", Player.Genome.Level(m.Id).ToString()));
            // further pending evolutions wait for the pacer (they carry into the next stage if the stage ends)
            if (_bossDone) BeginStageClear();
        }

        static string Roman(int n) => n switch { 2 => "II", 3 => "III", _ => "I" };

        // ------------------------------------------------------------------ boss

        static readonly string[] BossHint =
        {
            "", "Dash into her to bite. When her core opens, bite for double.",
            "Dash through the beam and the shockwave. Bite the reactor when it overheats.",
            "Faster than the Tank Crab. Dash through the beam, then bite the open core.",
            "The planet's last guardian. Bite when the fire in its chest shows.",
            "The oldest thing in the sky. When the great eye opens, bite it.",
        };

        void SpawnBoss()
        {
            _bossSpawned = true;
            _hurtDuringBoss = false;
            _bossSpawnTime = RunTime;
            if (Stage == 1 && RunTime < 180) Track("fast_boss1");
            if (Stage >= 2)
            {
                Bastion.Summon(Player.Radius);
                State = RunState.BossIntro;
                Player.Controllable = false;
                UI.BossIntro(Bastion.Title, BossHint[Stage]);
                Services.Analytics.Track("boss_start", ("stage", Stage.ToString()), ("t", RunTime.ToString("0")));
                return;
            }
            Eco.ForEachNear(Vector3.zero, 26, (c, d) => { if (c.Kind.Brain != Brain.Ally) { c.Vel = c.Pos.normalized * 14; } });
            Eco.PreyTarget = Mathf.RoundToInt(34 * Mods.PreyMul); Eco.PredatorScale = 0;   // a duel: no other hunters until she falls
            Eco.ScatterPredators();
            Boss.Summon(Player.Radius);
            State = RunState.BossIntro;
            Player.Controllable = false;
            UI.BossIntro(Boss.Title, BossHint[1]);
            Services.Analytics.Track("boss_start", ("t", RunTime.ToString("0")), ("biomass", Player.Genome.BiomassTotal.ToString("0")));
        }

        void BossKilledBookkeeping()
        {
            _bossDone = true; Player.Pace.Free = true;
            _bossesThisRun++;
            Services.Save.bossKills++;
            Track("boss");
            if (!_hurtDuringBoss) Track("flawless_boss");
        }

        void OnBossDefeated()
        {
            BossKilledBookkeeping();
            if (!Services.Save.skins.Contains("ember")) { Services.Save.skins.Add("ember"); UI.Toast("SKIN UNLOCKED", "Ember Maw", Palette.Hex(0xFF8A2A)); }
            Eco.PredatorScale = 0.5f * Mods.PredatorScale;
            Player.Genome.Flags.Add("matriarch_infection");
            Player.Genome.GrantEvolution();
            UI.BigTitle("JELLY QUEEN EATEN!", "Wobbly, but delicious. She left you a gift.", 3.5f);
            UI.Flash(Color.white, 0.8f);
            Services.Analytics.Track("boss_defeated", ("t", RunTime.ToString("0")));
            Services.Persist();
            _giftPending = true;   // the boss's gift may skip the gap (never during a fight)
            _evoDelay = 3.2f;
        }

        void OnBastionDefeated()
        {
            BossKilledBookkeeping();
            Military.End();
            Player.Genome.GrantEvolution();
            switch (Stage)
            {
                case 2:
                    Player.Genome.Flags.Add("bastion_core");
                    UI.BigTitle("TANK CRAB EATEN!", "Its reactor is still warm. Gulp!", 3.5f); break;
                case 3: UI.BigTitle("MEGA MECH EATEN!", "Its shield fizzes on your tongue.", 3.5f); break;
                case 4: UI.BigTitle("MAGMA TITAN EATEN!", "Hot, hot, hot! The planet has no one left.", 3.5f); break;
                default: UI.BigTitle("STAR KING EATEN!", "His crown is a crunchy little snack.", 3.5f); break;
            }
            UI.Flash(Palette.Warning, 0.8f);
            Services.Analytics.Track("boss_defeated", ("stage", Stage.ToString()), ("t", RunTime.ToString("0")));
            Services.Persist();
            _giftPending = true;   // the boss's gift may skip the gap (never during a fight)
            _evoDelay = 3.2f;
        }

        static readonly (string title, string line)[] ClearText =
        {
            ("", ""),
            ("THE POND IS EMPTY!", "You climb ashore. A whole town is waiting."),
            ("THE TOWN IS EATEN!", "Behind the hills, a mega city glows."),
            ("THE CITY IS EATEN!", "Now the whole planet looks tasty."),
            ("THE PLANET IS EATEN!", "Nothing left but the stars. Go get them."),
            ("THE UNIVERSE IS EATEN!", "Burp. There is nothing left that is bigger than you."),
        };

        (int eggs, int essence) _prize;

        /// <summary>From the "world eaten" card: on to the next one.</summary>
        public void NextWorld()
        {
            if (State != RunState.StageClear || Stage >= Stages.Count) return;
            EnterTownStage(Stage + 1);
        }

        void BeginStageClear()
        {
            State = RunState.StageClear;
            _clearT = 0; _prize = WorldPrize.Give(Services.Save, Stage, Achievements.Stat(Services.Save, "clear_s" + Stage) == 0);
            Player.Controllable = false;
            Eco.SpawningEnabled = false; Projectiles.I.ClearHostile();
            UI.ShowHud(false);
            UI.BigTitle(ClearText[Stage].title, ClearText[Stage].line, 6f);
            Audio.Intensity = 0; Audio.Play("win", 0.9f, 1f); Haptics.Thud();
            var save = Services.Save;
            Track("stage_clear");
            Achievements.SetStat(save, "clear_s" + Stage, 1);
            if (Player.Dashes == _stageDashes) Track("nodash_clear");
            if (Stage == 2 && _maxStarsThisStage < 3) Track("stealth_clear");
            if (Stage + 1 > save.bestStage && Stage < Stages.Count) save.bestStage = Stage + 1;
            if (IsDaily && Stage == 1)
            {
                int pay = DailyChallenge.Complete(save, System.DateTime.UtcNow);
                if (pay > 0) { Track("daily_seed"); UI.Toast("DAILY RUN DONE!", $"+{pay} Essence  ·  {save.dailyChallengeStreak} in a row", Palette.Accent); }
            }
            if (Stage == Stages.Count && !IsDaily)
            {
                _eonsThisRun = Rebirth.OnStage5Clear(save);
                Achievements.SetStat(save, "ascension", save.ascensionUnlocked);
                UI.Toast("ASCENSION!", $"+{_eonsThisRun} Eons. Ascension {save.ascensionUnlocked} is open.", Palette.Accent);
            }
            Services.Persist();
        }

        int _eonsThisRun;

        // ------------------------------------------------------------------ death & results

        void OnDied()
        {
            if (_runEnded || State == RunState.Results) return;   // never offer a revive once results are up
            if (Mods.FreeRevive && !_eternalUsed)
            {
                // Primordial Trait "Eternal": one revive per run without an ad
                _eternalUsed = true;
                Player.Revive(0.5f); Eco.PredatorGrace = 6f;
                Projectiles.I.ClearHostile();
                UI.Toast("BACK AGAIN!", "Eternal: one free second chance", Palette.Accent);
                Services.Analytics.Track("revive", ("t", RunTime.ToString("0")), ("free", "1"));
                return;
            }
            State = RunState.Dying; Audio.Play("lose", 0.9f, 1f); Haptics.Thud();
            _dyingT = 0;
            Player.Controllable = false;
            Services.Analytics.Track("death", ("tier", Player.Genome.Tier.ToString()), ("t", RunTime.ToString("0")), ("boss", ActiveBoss.Active ? "1" : "0"), ("stage", Stage.ToString()));
            UI.ShowRevive(Chance);
        }

        public enum SecondChance { None, Free, Video }
        /// <summary>
        /// How this run may go on: for a video, or for free where there are no videos at all (new players before their first ad, and
        /// children). Being able to go on never depends on an ad somebody can't get.
        /// </summary>
        public SecondChance Chance => Services.Audience.RewardAds == 0 ? (Revives == 0 ? SecondChance.Free : SecondChance.None)
            : Revives < MaxRevives && Services.Ads.CanShow(Placements.SecondChance, out _) ? SecondChance.Video : SecondChance.None;

        public void AcceptRevive()
        {
            if (_runEnded || State != RunState.Dying) return;
            if (Chance == SecondChance.Free) { GoOn("new"); return; }
            // closing the video early, or a video that fails, leads back to the same card: the choice is still open
            Services.Ads.ShowRewarded(Placements.SecondChance, grant => GoOn("0"), (result, why) => { if (result != AdResult.Completed && !_runEnded) UI.ShowRevive(result == AdResult.Skipped ? SecondChance.Video : Chance, result != AdResult.Skipped); });
        }

        void GoOn(string free)
        {
            if (_runEnded) return;
            Revives++;
            Time.timeScale = 1;
            State = RunState.Playing; Audio.Play("revive", 1f, 1f);
            Player.Revive(0.5f); Eco.PredatorGrace = 6f;
            Player.Controllable = true;
            Projectiles.I.ClearHostile();
            UI.ShowHud();
            Services.Analytics.Track("revive", ("t", RunTime.ToString("0")), ("free", free));
        }

        public void DeclineRevive() => FinishRun(false);

        // ------------------------------------------------------------------ breaks

        System.Action _afterBreak; string _breakId; float _breakT, _breakQuiet, _outro = -1; bool _breakOpen;

        /// <summary>
        /// A natural break: something has just ended on screen, and the card about it is not up yet. This is the only place for a full-screen
        /// ad, never after a tap on a button. It waits until nobody has touched the screen for 0.7 s, so a tap meant for the game can't land on
        /// the ad; if the tapping goes on for 3 s there is no ad this time. Without an ad the game goes straight on.
        /// </summary>
        void Break(string placement, System.Action then)
        {
            _breakOpen = true;
            if (!Services.Ads.CanShow(placement, out _)) { _breakOpen = false; then(); return; }
            _breakId = placement; _afterBreak = then; _breakT = _breakQuiet = 0;
        }

        void TickBreak()
        {
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            if (_outro > 0 && (_outro -= dt) <= 0) Break(LastResult.Cleared ? Placements.StageComplete : Placements.AfterRun, () => UI.ShowResults(LastResult));
            if (_afterBreak == null) return;
            _breakT += dt; _breakQuiet = InputRouter.Touching ? 0 : _breakQuiet + dt; bool quiet = _breakQuiet >= 0.7f;
            if (!quiet && _breakT < 3) return;
            var then = _afterBreak; _afterBreak = null;
            void Go() { _breakOpen = false; then(); }
            if (!quiet || !Services.Ads.TryShowInterstitial(_breakId, _ => Go())) Go();
        }

        /// <summary>The run's last moment: the creature waves goodbye in a shower of stars. The results come after it.</summary>
        void Outro(RunResult r)
        {
            UI.ShowHud(false); Rig.Cinematic(Player.transform.position, Player.Radius * 13, 1, 38);
            if (r.Cleared) { _outro = 0.05f; return; }   // the world's own farewell has just played
            _outro = 1.7f; var at = Player.transform.position + Vector3.up * Player.Radius; float size = Player.Radius;
            UI.BigTitle(r.BestSize || r.BestBiomass ? "YOUR BIGGEST YET!" : r.Abandoned ? "RUN ENDED" : "WHAT A MEAL!", "You grew to " + Fmt.Size(r.Stage, size), 1.6f);
            Fx.I.Stars(at, Feel.Gold, 18, size, size * 7); Fx.I.Confetti(at, size, 36); Fx.I.Ring(Player.transform.position, Palette.Hdr(Feel.Gold, 2.4f), size, size * 9, 0.8f); Audio.Play("puff", 0.8f, 0.9f); Haptics.Bump();
        }

        void FinishRun(bool cleared, bool abandoned = false)
        {
            if (_runEnded) return;
            _runEnded = true; RunsSinceOpen++;
            // shut the fight down first: no boss, no shells in the air, no military, and the creature can't be hurt
            Player.RunEnded = true;
            Boss.Despawn(); Bastion.Despawn();
            Rig.FrameAlso = null;
            Proj.ClearAll();
            Military.End();
            Eco.RemoveHostiles();
            Time.timeScale = 1;
            var g = Player.Genome;
            var save = Services.Save;
            int bosses = _bossesThisRun;
            int asc = IsDaily ? 0 : save.ascension;
            int essence = Payout2.Essence(g.BiomassTotal, Player.Kills, g.Evolutions, Stage, bosses, cleared, StartStage, asc);
            if (Stage >= 2) essence += TownRules.StageTwoBonus(_buildingsDestroyed, _bossDone);
            int chain = Feel.I != null ? Feel.I.Meter.Best : 0; essence += FeastMeter.Essence(chain);
            essence = Mathf.RoundToInt(essence * Mods.EssenceMul);
            double size = Fmt.Metres(Stage, Player.Radius); int stagesCleared = Stage - StartStage + (cleared ? 1 : 0);
            int xp = PlayerLevel.ForRun(Player.Kills, g.Evolutions, bosses, stagesCleared, chain, RunTime);
            var r = new RunResult
            {
                Cleared = cleared, BossKilled = _bossDone, Biomass = g.BiomassTotal, Seconds = RunTime, Kills = Player.Kills,
                Evolutions = g.Evolutions, Essence = essence, Tier = g.Tier, Build = g.BuildTitle, Seed = Seed, Stage = Stage, Buildings = _buildingsDestroyed, Abandoned = abandoned,
                Eons = _eonsThisRun, Ascension = asc, Daily = IsDaily, Bosses = bosses,
                BestChain = chain, Hunts = Feel.I != null ? Feel.I.HuntsDone : 0, HuntEssence = Feel.I != null ? Feel.I.HuntEssence : 0, Xp = xp, Size = size,
                BestSize = save.runs > 0 && size > save.bestSize * 1.0001, BestBiomass = save.runs > 0 && g.BiomassTotal > save.bestBiomass,
            };
            r.LevelsUp = PlayerLevel.Add(save, xp); save.bestSize = System.Math.Max(save.bestSize, size); save.bestChain = Mathf.Max(save.bestChain, chain);
            _eonsThisRun = 0;
            Track("runs");
            DailyGoals.Track(save, "biomass_run", Fmt.Points(g.BiomassTotal)); DailyGoals.Track(save, "chain_run", chain);
            foreach (var kv in g.Levels) r.Mutations.Add(MutationCatalog.Get(kv.Key).Name + (kv.Value > 1 ? " " + Roman(kv.Value) : ""));
            LastResult = r;
            save.essence += essence;
            save.runs++; save.playSeconds += RunTime;
            save.totalKills += Player.Kills;
            save.bestBiomass = Mathf.Max(save.bestBiomass, g.BiomassTotal);
            save.bestEvolutions = Mathf.Max(save.bestEvolutions, g.Evolutions);
            Services.Persist();
            Services.Analytics.Track("run_end", ("cleared", cleared ? "1" : "0"), ("essence", essence.ToString()), ("t", RunTime.ToString("0")), ("tier", g.Tier.ToString()));
            Services.Analytics.Flush();
            State = RunState.Results;
            Player.Controllable = false;
            Eco.SpawningEnabled = false;
            Outro(r);
        }

        public void DoubleEssence()
        {
            var r = LastResult;
            if (r == null || r.Doubled) return;
            Services.Ads.ShowRewarded(Placements.DoubleEssence, grant =>
            {
                if (r.Doubled) return;
                r.Doubled = true;
                Services.Save.essence += r.Essence;
                Services.Persist();
                Audio.Play("coins", 1f, 1f);
                UI.ShowResults(r);
            });
        }

        public void LeaveResults()
        {
            Eco.Clear();
            EnterLair();
        }

        public void Pause()
        {
            if (State != RunState.Playing) return;
            State = RunState.Paused;
            Time.timeScale = 0;
            UI.ShowPause();
        }

        public void Resume()
        {
            if (State != RunState.Paused) return;
            State = RunState.Playing;
            Time.timeScale = 1;
            UI.ShowHud();
        }

        public void Abandon()
        {
            Time.timeScale = 1;
            FinishRun(false, abandoned: true);
        }

        public void ActivateFrenzy()
        {
            Services.Ads.ShowRewarded(Placements.FeedingFrenzy, grant =>
            {
                Player.FrenzyTime = 90 * Mods.FrenzyMul;
                UI.Toast("FRENZY!", "+50% growth for 90 seconds", Palette.Of(Dna.Flesh));
            });
        }

        /// <summary>On a phone something slid over the game (the notifications, another app beside it): nobody is steering, so it waits.</summary>
        void OnApplicationFocus(bool focused)
        {
            Services?.Ads.AppPaused(!focused);
            if (!focused && Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer && State == RunState.Playing) Pause();
        }

        void OnApplicationPause(bool paused)
        {
            Services?.Ads.AppPaused(paused);
            if (!paused) return;
            Services?.Persist();
            Services?.Analytics.Flush();
            if (State == RunState.Playing) Pause();
        }

        void OnApplicationQuit() { Services?.Persist(); Services?.Analytics.Flush(); }
    }
}
