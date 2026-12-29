using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// Harrowgate's response, from one to five stars. Loud play (collapsing buildings, eating crowds, killing soldiers)
    /// raises the alert; hiding in a park or wearing Chameleon Skin lets it cool. Each star unlocks a new answer:
    /// patrol cars, rifle squads, gunships, siege tanks, and at five stars hunter drones.
    /// </summary>
    public sealed class Military : MonoBehaviour
    {
        public Ecosystem Eco; public PlayerCreature Player; public Town Town; public AudioDirector Audio;
        public float Alert { get; private set; }
        public int Stars => Mathf.Clamp(Mathf.FloorToInt(Alert), 0, 5);
        public bool Active;
        public float Rate = 1f;      // Ascension and Quiet Step scale how fast noise turns into stars
        public int Layout = 2;       // which force a world fields: streets (2-3) or air and orbit (4-5)
        public float Quiet { get; private set; }   // seconds since the last loud act
        float _spawnT, _showerT;
        int _lastStars;
        public System.Action<int> OnStarsChanged;
        Rng _rng = new Rng(77);

        public void Begin(float startAlert = 0.4f) { Alert = startAlert; Quiet = 0; _lastStars = 0; _showerT = 6; Active = true; }
        /// <summary>While a stage boss is out, the army holds back so the fight stays a duel.</summary>
        public System.Func<bool> BossFight;
        public void End() { Active = false; Alert = 0; }

        float Gain => Mathf.Max(0.25f, 1f - (Player.Genome?.Current.Stealth ?? 0));

        public void Noise(float amount)
        {
            if (!Active || amount <= 0) return;   // zero-noise events (uncredited collapses) must not reset the cool-down
            Alert = Mathf.Min(5.5f, Alert + amount * Gain * Rate);
            Quiet = 0;
        }

        public void OnAte(Critter c)
        {
            if (c.Kind == Kinds.Townsfolk) Noise(0.035f);
            else if (Kinds.IsVehicle(c.Kind)) Noise(0.06f);
            else if (c.Kind.Military) Noise(0.2f);
            else if (Layout >= 5 && c.Kind.World == 5) Noise(c.Kind == Kinds.Planetoid || c.Kind == Kinds.StarSeed ? 0.012f : 0.006f);   // nobody lives in space to raise the alarm: the sky itself minds being eaten
        }

        public void OnBuilding(Building b) => Noise(TownRules.CollapseNoise(b.KilledByPlayer, b.Tree, b.H));

        void Update()
        {
            if (!Active || Player == null || !Player.IsAlive) return;
            float dt = Time.deltaTime;
            Quiet += dt;
            // cools whenever the player stops making noise, faster at high alert (others' destruction doesn't count)
            float decay = Player.Hidden ? 0.28f + 0.04f * Stars : Quiet > 8 ? 0.08f + 0.03f * Stars : 0;
            Alert = Mathf.Max(0, Alert - decay * dt);
            int stars = Stars;
            if (stars != _lastStars)
            {
                if (stars > _lastStars) Audio?.Play("charge", 0.6f, 0.6f + stars * 0.1f);
                _lastStars = stars;
                OnStarsChanged?.Invoke(stars);
            }

            if (Layout >= 5 && Stars > 0) Shower(dt);
            _spawnT -= dt;
            if (_spawnT > 0) return;
            _spawnT = 1.2f;
            if (BossFight != null && BossFight()) stars = Mathf.Min(stars, 2);
            int police = 0, soldiers = 0, helis = 0, tanks = 0, drones = 0;
            foreach (var c in Eco.Live)
            {
                if (!c.Alive) continue;
                if (c.Kind == Kinds.Police) police++;
                else if (c.Kind == Kinds.Soldier) soldiers++;
                else if (Kinds.IsGunship(c.Kind)) helis++;
                else if (c.Kind == Kinds.Tank) tanks++;
                else if (Kinds.IsHunter(c.Kind)) drones++;
            }
            if (Layout >= 4)
            {
                // from orbit there are no squad cars: interceptors first, then hunter drones, then (on a planet) siege armour
                if (stars >= 1 && helis < 1 + stars) { Spawn(Kinds.GunshipFor(Layout), 1); return; }
                if (stars >= 2 && drones < stars * 2) { Spawn(Kinds.HunterFor(Layout), 2); return; }
                if (Layout == 4 && stars >= 3 && tanks < stars - 2) Spawn(Kinds.Tank, 1, true);
                return;
            }
            if (stars >= 1 && police < 2 + stars) { Spawn(Kinds.Police, 1); return; }
            if (stars >= 2 && soldiers < (stars - 1) * 4) { Spawn(Kinds.Soldier, 4); return; }
            if (stars >= 3 && helis < stars - 2) { Spawn(Kinds.Heli, 1); return; }
            if (stars >= 4 && tanks < stars - 3) { Spawn(Kinds.Tank, 1, true); return; }
            if (stars >= 5 && drones < 4) Spawn(Kinds.Drone, 2);
        }

        /// <summary>
        /// Space has weather instead of an army: once the suns have noticed you, shooting stars rain down now and then. Painted rings show where, one after
        /// the other, the first where you are heading. The more alarmed the sky, the thicker and the more often. A boss fight stays a duel.
        /// </summary>
        void Shower(float dt)
        {
            if (BossFight != null && BossFight()) { _showerT = Mathf.Max(_showerT, 10); return; }
            _showerT -= dt; if (_showerT > 0 || !Player.Controllable) return;
            _showerT = _rng.Range(15f, 20f) - Stars * 1.3f;
            var pp = Player.transform.position; int n = 4 + Stars * 2;
            for (int i = 0; i < n; i++)
            {
                float a = _rng.Range(0, Mathf.PI * 2), r = i == 0 ? 0 : (5 + Player.Radius * 3f) * Mathf.Sqrt(_rng.Range(0.05f, 1f));
                Projectiles.I.Strike(pp + Player.Velocity * (1f + i * 0.12f) + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, 1.6f + i * 0.22f, 1.8f + Player.Radius * 0.5f, 14, "angry_meteor");
            }
        }

        void Spawn(CritterKind k, int n, bool fromBase = false)
        {
            var pp = Player.transform.position;
            Vector3 at;
            if (fromBase) at = Town.BaseCenter;
            else
            {
                float a = _rng.Range(0, Mathf.PI * 2);
                at = pp + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (22 + Player.Radius * 9);
                at = Town.Clamp(at, 6);
            }
            for (int i = 0; i < n; i++)
            {
                var c = Eco.Spawn(k, at + new Vector3(_rng.Range(-2f, 2f), 0, _rng.Range(-2f, 2f)), k.Size);
                c.Cooldown = _rng.Range(1.5f, 3f);
                c.Wander = _rng.Range(0, 100f);
            }
        }
    }
}
