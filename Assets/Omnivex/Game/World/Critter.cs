using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>A living thing (or a car, or a small planet). Plain class driven by the Ecosystem's single update loop (no per-critter MonoBehaviour).</summary>
    public sealed class Critter
    {
        public CritterKind Kind;
        public GameObject Go;
        public Transform Root;
        /// <summary>The sculpted body, and the parts that move on their own (turret, rotor, sirens, an elite's crown, an eel's segments).</summary>
        public LifePart Body, Turret, Rotor, SirenR, SirenB, Crown;
        public LifePart[] Segments;
        public readonly List<LifePart> Parts = new List<LifePart>(2);
        public float Radius, Hp, MaxHp;
        public Vector3 Pos, Vel;
        public float Heading, Wander, T, Cooldown, StateTimer, Flash, Life;
        public int State;                 // brain-specific
        public Vector3 Aim;
        public bool Alive;
        public float Digest = -1;         // >= 0 while being swallowed
        public Vector3 DigestFrom;
        public Dna Dna;                   // morsels inherit their victim's DNA
        public float Value;               // biomass override (morsels)
        public bool Elite;
        /// <summary>Summoned by a boss (the Bastion's drones): killing it leaves no ichor, so the fight can't farm biomass.</summary>
        public bool Summoned;
        public float Age;                 // seconds since spawn (grow-in)
        public float Stun;                // EMP / quake: no thinking while > 0
        // animation state
        public float Phase, Bank, LastHeading, Squash, SquashV, Warn, JawOpen;
        public bool Scared;               // running from you right now
        public bool Screamed;             // this one has already yelped
        public int Detail;                // 0 near, 1 light models, 2 the lightest ones (a few dozen pixels tall), 3 without a shadow too
        public MeshRenderer Mark;         // the red ring under it while it hunts you
        public float Threat;              // how much of that ring shows

        public bool Hostile => Kind.Brain == Brain.Predator || Kind.Brain == Brain.Lancer || Kind.Military;

        /// <summary>Champions wear a crown, so a dangerous (and rich) meal is easy to spot.</summary>
        public void SetElite(bool on)
        {
            Elite = on;
            if (on && Crown == null)
            {
                Crown = new LifePart(Body.T, "hat_crown", Color.white, Palette.Hex(0xFF3B6A));
                Parts.Add(Crown);
                HatSeat.Place(Crown.T, Body.Model, 0.42f, 0.02f);
            }
            if (Crown != null) Crown.T.gameObject.SetActive(on);
        }
    }

    /// <summary>Places a hat model on top of any body model.</summary>
    public static class HatSeat
    {
        /// <param name="size">hat width in body units (a body is about 1 wide)</param>
        public static void Place(Transform hat, string bodyModel, float size, float forward, float tilt = 0)
        {
            ModelPack.Surface(bodyModel, new Vector3(0, 0.05f, forward), Vector3.up, out var p, out var n);
            hat.localPosition = new Vector3(0, p.y - 0.03f, p.z);
            hat.localRotation = Quaternion.Euler(tilt, 0, 0) * Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, new Vector3(0, n.y, n.z).normalized), 0.6f);
            hat.localScale = Vector3.one * size;
        }
    }

    /// <summary>Builds critter bodies from the sculpted model pack. Silhouette first: every kind reads when filled flat black.</summary>
    public static class CritterFactory
    {
        public static Critter Build(CritterKind k, Transform container)
        {
            var c = new Critter { Kind = k, Dna = k.Dna };
            var go = new GameObject(k.Id); go.transform.SetParent(container, false);
            c.Go = go; c.Root = go.transform;
            var mat = k == Kinds.Amoeba || k == Kinds.Jelly || k.Brain == Brain.Morsel ? Mats.Gooey() : Mats.Life();
            c.Body = new LifePart(c.Root, k.Models[0], Color.white, Color.white, mat);
            c.Parts.Add(c.Body);
            if (k == Kinds.Tank) c.Parts.Add(c.Turret = new LifePart(c.Body.T, "tank_turret", Color.white, Color.white).At(new Vector3(0, 0.06f, -0.04f)));
            if (k == Kinds.Heli) c.Parts.Add(c.Rotor = new LifePart(c.Body.T, "heli_rotor", Color.white, Color.white).At(new Vector3(0, 0.33f, 0.08f)));
            if (k == Kinds.Police)
            {
                c.Parts.Add(c.SirenR = new LifePart(c.Body.T, "siren_r", Color.white, Color.white, null, false).At(new Vector3(0.13f, 0.38f, -0.08f)));
                c.Parts.Add(c.SirenB = new LifePart(c.Body.T, "siren_b", Color.white, Color.white, null, false).At(new Vector3(-0.13f, 0.38f, -0.08f)));
            }
            if (k == Kinds.Lancer)
            {
                c.Segments = new LifePart[6];
                for (int i = 0; i < 6; i++) c.Parts.Add(c.Segments[i] = new LifePart(c.Root, "lancer_seg", Color.white, Color.white));
            }
            return c;
        }

        /// <summary>A fresh look for each spawn: which body, which paint.</summary>
        public static void Dress(Critter c, int stage, Rng r)
        {
            var k = c.Kind; var set = stage == 3 && k.CityModels != null ? k.CityModels : k.Models;
            c.Body.SetModel(set[r.Range(0, set.Length)]);
            c.Body.A = Palette.Hex(k.Paint[r.Range(0, k.Paint.Length)]); c.Body.B = Palette.Hex(k.Paint2[r.Range(0, k.Paint2.Length)]);
            if (k == Kinds.Spawnling) { c.Body.A = Spawn1; c.Body.B = Spawn2; }
            c.Body.Anim2 = new Vector4(0, k.Jaw.x, k.Jaw.y, 0);
            if (c.Elite || c.Crown != null) c.SetElite(false);
        }

        /// <summary>Your brood wears your colours.</summary>
        public static Color Spawn1 = Palette.Hex(0x25D9C2), Spawn2 = Palette.Hex(0xFF7A3C);
    }
}
