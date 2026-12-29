using System;
using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// Something people dropped into the pond: a rubber duck, a coin, a marble, a bottle. To a hatchling it is a landmark as big as
    /// a hill, and solid. Grow, come back, and it is lunch. Nothing else shows so plainly how far you have come.
    /// </summary>
    public sealed class Lost
    {
        public readonly string Model, Name, Icon, Thud, Title, Line;
        public readonly float Value; public readonly int Essence; public readonly Dna Dna;
        /// <summary>How big you have to be (your radius) before it goes down.</summary>
        public float Req;
        public float Size, R; public Vector3 At; public Quaternion Rot; public LifePart P;
        public bool Gone, Ripe; public float Eat, BumpT, Wob, WobV; public Vector3 Axis = Vector3.right;

        Lost(string model, string name, string icon, string thud, float fit, float value, int essence, Dna dna, string title, string line)
        { Model = model; Name = name; Icon = icon; Thud = thud; Req = fit; Value = value; Essence = essence; Dna = dna; Title = title; Line = line; }

        /// <param name="size">how big it lies there; the size you need grows with it</param>
        public static Lost Make(string model, float size)
        {
            var t = model switch
            {
                "duck" => new Lost(model, "rubber duck", "w_pond", "squeak", 0.47f, 14, 15, Dna.Flesh, "DUCK DOWN!", "Squeak. Gulp. Gone."),
                "bottle" => new Lost(model, "bottle", "ui_flask", "clank", 0.39f, 16, 15, Dna.Mineral, "BOTTLE SWALLOWED!", "The pond says thank you."),
                "coin" => new Lost(model, "gold coin", "ui_essence", "coin", 0.60f, 5, 10, Dna.Alloy, "COIN SWALLOWED!", "Finders, eaters."),
                _ => new Lost(model, "marble", "ui_target", "ding", 0.55f, 6, 5, Dna.Mineral, "MARBLE SWALLOWED!", "Smooth all the way down."),
            };
            t.Size = size; t.Req *= size; return t;
        }

        public void Restore() { Gone = Ripe = false; Eat = BumpT = Wob = WobV = 0; P.T.gameObject.SetActive(true); Pose(); }

        void Pose() { P.T.position = At; P.T.localScale = Vector3.one * Size * (1 - Wob * 0.12f); P.T.rotation = Quaternion.AngleAxis(Wob * 16, Axis) * Rot; }

        /// <summary>Wobbling after a bump, or on its way down your throat.</summary>
        public void Tick(float dt, Vector3 mouth)
        {
            BumpT -= dt;
            if (Gone)
            {
                if (Eat >= 1) return; Eat = Mathf.Min(1, Eat + dt / 0.30f); float e = Eat * Eat;
                P.T.position = Vector3.Lerp(At, mouth, e); P.T.localScale = Vector3.one * Size * Mathf.Lerp(1, 0.08f, e); P.T.rotation = Quaternion.AngleAxis(e * 240, Axis) * Rot;
                if (Eat >= 1) P.T.gameObject.SetActive(false); return;
            }
            if (Wob == 0 && WobV == 0) return;
            Spring.Step(ref Wob, ref WobV, 0, 190, 7, dt); if (Mathf.Abs(Wob) < 0.004f && Mathf.Abs(WobV) < 0.05f) Wob = WobV = 0; Pose();
        }
    }
}
