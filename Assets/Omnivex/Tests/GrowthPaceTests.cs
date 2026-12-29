using NUnit.Framework;
using OMX.Core;
using UnityEngine;

namespace OMX.Tests
{
    /// <summary>However strong a creature turns out, a world stays about as long as it was made to be.</summary>
    public class GrowthPaceTests
    {
        /// <summary>Plays one world with a steady appetite: at 1 it would take exactly the par time without any limit. Returns the seconds until the boss.</summary>
        static float Play(int stage, float appetite, float bonus = 1)
        {
            var pace = new GrowthPace(); float b = Stages.StartBiomass[stage], t = 0; const float dt = 0.25f; double all = System.Math.Log((Stages.BossAt[stage] + 8) / (Stages.StartBiomass[stage] + 8.0));
            while (b < Stages.BossAt[stage] && t < 3000) { t += dt; pace.Tick(dt); float bite = (float)((b + 8) * (System.Math.Exp(all * appetite * dt / GrowthPace.Par[stage]) - 1)); b += bite * bonus * pace.Share(stage, b, bite); }
            return t;
        }

        [Test] public void AGluttonIsFasterButNotInstant()
        {
            for (int s = 1; s <= Stages.Count; s++)
            {
                float par = GrowthPace.Par[s], slow = Play(s, 0.5f), good = Play(s, 1), fast = Play(s, 4), wild = Play(s, 25); Debug.Log($"[pace] world {s}: slow {slow:0} s, par {good:0} s, fast {fast:0} s, wild {wild:0} s");
                Assert.That(slow, Is.InRange(par * 1.9f, par * 2.1f), "below par every bite counts in full"); Assert.Less(good, par * 1.25f); Assert.Less(fast, good); Assert.Less(wild, fast); Assert.Greater(wild, par * 0.4f, "world " + s + " must not be over in a blink");
            }
        }

        [Test] public void PromisedGrowthIsAlwaysPaidInFull()
        {
            foreach (float appetite in new[] { 0.6f, 2f, 8f }) { float plain = Play(3, appetite), half = Play(3, appetite, 1.5f); Assert.That(plain / half, Is.InRange(1.38f, 1.62f), "+50% growth means half as much again, at appetite " + appetite); }
        }

        [Test] public void NobodyOutgrowsTheBoss()
        {
            for (int s = 1; s <= Stages.Count; s++)
            {
                var pace = new GrowthPace(); float b = Stages.BossAt[s]; double all = System.Math.Log((Stages.BossAt[s] + 8) / (Stages.StartBiomass[s] + 8.0));
                for (float t = 0; t < 90; t += 0.25f) { pace.Tick(0.25f); float bite = (float)((b + 8) * (System.Math.Exp(all * 6 * 0.25 / GrowthPace.Par[s]) - 1)); b += 1.6f * bite * pace.Share(s, b, bite); }
                Assert.Less(b, Stages.BossAt[s] * 1.5f, "world " + s); if (s < Stages.Count) Assert.Less(GrowthPace.Progress(s + 1, b), 0.3f, "the next world still has most of its way ahead of it");
            }
        }

        [Test] public void OneBigCatchStaysABigCatch()
        {
            for (int s = 1; s <= Stages.Count; s++)
            {
                float b = Mathf.Sqrt(Stages.BossAt[s] * Mathf.Max(8, Stages.StartBiomass[s])); var pace = new GrowthPace(); float share = pace.Share(s, b, b * 0.12f); Assert.Greater(share, 0.55f, "a big catch after a quiet minute counts for more than half, world " + s);
                pace.Reset(); float many = 0; for (int i = 0; i < 40; i++) { pace.Tick(0.1f); many += pace.Share(s, b, b * 0.12f); } Assert.Less(many / 40, 0.4f, "a big catch ten times a second is a different matter");
                pace.Reset(); float last = 1; for (int i = 0; i < 60; i++) { float now = pace.Share(s, b, b * 0.01f); Assert.LessOrEqual(now, last + 1e-3f); Assert.Greater(now, 0); last = now; }
            }
        }

        [Test] public void ABeatenBossIsAFeast()
        {
            for (int s = 1; s <= Stages.Count; s++)
            {
                var pace = new GrowthPace(); float b = Stages.BossAt[s] * 1.3f; for (int i = 0; i < 50; i++) pace.Share(s, b, b * 0.05f); Assert.Less(pace.Share(s, b, b * 0.05f), 0.1f, "during the fight");
                pace.Free = true; float all = 14 * Stages.BossPiece(s, 14) * Stages.BiteWorth[s]; Assert.AreEqual(1, pace.Share(s, b, all)); Assert.That(all / Stages.BossAt[s], Is.InRange(0.1f, 0.25f), "a real prize in world " + s);
                pace.Reset(); Assert.IsFalse(pace.Free, "the next world starts with its own pace");
            }
        }

        [Test] public void EveryWorldBringsNewPowersAtAnEvenPace()
        {
            for (int s = 1; s <= Stages.Count; s++)
            {
                int from = 0, to = 0; while (Genome.EvolutionThreshold(from + 1) <= Stages.StartBiomass[s]) from++; to = from; while (Genome.EvolutionThreshold(to + 1) <= Stages.BossAt[s]) to++;
                Assert.That(to - from, Is.InRange(7, 13), "powers in world " + s); float widest = 0, narrowest = 9;
                for (int n = from + 1; n < to; n++) { float step = GrowthPace.Progress(s, Genome.EvolutionThreshold(n + 1)) - GrowthPace.Progress(s, Genome.EvolutionThreshold(n)); widest = Mathf.Max(widest, step); narrowest = Mathf.Min(narrowest, step); }
                Assert.Less(widest, narrowest * 1.5f, "world " + s);
            }
            for (int n = 1; n < 80; n++) Assert.Greater(Genome.EvolutionThreshold(n + 1), Genome.EvolutionThreshold(n));
        }
    }
}
