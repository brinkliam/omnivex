using System;

namespace OMX.Core
{
    /// <summary>
    /// Decides when an Evolve screen may open. Pending evolutions queue up instead of chaining:
    ///   - at most one screen per MinGap seconds of unpaused play,
    ///   - never during a boss intro or while a boss fight is running (they wait for the fight to end),
    ///   - never in the first BossSettle seconds after a boss bar appears,
    ///   - a boss's gift evolution skips the gap (it ends the stage) but still never interrupts the fight itself,
    ///   - Hold() restarts the gap (dev shortcuts, stage entry) so jumps never surface a burst of screens.
    /// Pure logic so it can be unit-tested.
    /// </summary>
    public sealed class EvolutionPacer
    {
        public double MinGap = 20;
        public double BossSettle = 6;
        public double PlayTime { get; private set; }
        double _lastOpen = double.NegativeInfinity;
        double _settledAt = double.NegativeInfinity;

        public void Reset() { PlayTime = 0; _lastOpen = double.NegativeInfinity; _settledAt = double.NegativeInfinity; }

        /// <summary>Advance only while the game is actually being played (not paused, not on a menu).</summary>
        public void Advance(double dt) { if (dt > 0) PlayTime += dt; }

        public void BossBarShown() => _settledAt = PlayTime + BossSettle;
        public void Opened() => _lastOpen = PlayTime;
        public void Hold() => _lastOpen = PlayTime;

        public double SinceLastOpen => PlayTime - _lastOpen;

        public bool CanOpen(int pending, bool bossIntro, bool bossActive, bool gift)
        {
            if (pending <= 0 || bossIntro || bossActive) return false;
            if (gift) return true;
            if (PlayTime < _settledAt) return false;
            return PlayTime - _lastOpen >= MinGap;
        }
    }

    public enum Instigator { Player, Enemy }

    /// <summary>
    /// Tracks who damaged a destructible structure. A collapse only counts for the player (Toppled, alert, Essence,
    /// biomass) when the player dealt at least half of its health and landed the final blow; buildings levelled by
    /// the Bastion, missiles or artillery are the town's own damage.
    /// </summary>
    public sealed class StructureCredit
    {
        public float MaxHp { get; }
        public float Hp { get; private set; }
        public float PlayerDamage { get; private set; }
        public bool LastHitByPlayer { get; private set; }
        public bool Collapsed => Hp <= 0;

        public StructureCredit(float maxHp) { MaxHp = Math.Max(1, maxHp); Hp = MaxHp; }

        /// <summary>Applies damage; returns true on the hit that collapses the structure.</summary>
        public bool Damage(float dmg, Instigator by)
        {
            if (Collapsed || dmg <= 0) return false;
            float dealt = Math.Min(dmg, Hp);
            Hp -= dealt;
            if (by == Instigator.Player) PlayerDamage += dealt;
            LastHitByPlayer = by == Instigator.Player;
            return Collapsed;
        }

        public bool CreditPlayer => Collapsed && LastHitByPlayer && PlayerDamage >= MaxHp * 0.5f;
    }

    /// <summary>Town scoring rules shared by the run controller and tests.</summary>
    public static class TownRules
    {
        /// <summary>Alert raised by a collapse: none at all unless the player is credited with it.</summary>
        public static float CollapseNoise(bool credited, bool tree, float height) => !credited ? 0 : tree ? 0.02f : 0.25f + height * 0.02f;

        /// <summary>Stage 2 Essence bonus: a base for reaching the town, one per toppled building, and the boss bonus.</summary>
        public static int StageTwoBonus(int toppled, bool bossDone) => 40 + toppled + (bossDone ? 60 : 0);
        /// <summary>Only the player's own trampling makes a tree drop food; what the Bastion or a strike flattens is just debris.</summary>
        public static bool TreeSpills(Instigator by) => by == Instigator.Player;
    }
}
