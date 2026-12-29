using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>How the living things behave here: cars keep to their lane and turn at crossings, people use the pavement, whales stay at sea.</summary>
    public sealed partial class Town
    {
        const float Lane = 2.2f;
        static readonly Vector2[] Dirs = { new Vector2(0, 1), new Vector2(1, 0), new Vector2(0, -1), new Vector2(-1, 0) };
        /// <summary>The street line nearest to a coordinate (streets run half way between the blocks).</summary>
        static float StreetAt(float x) => (Mathf.Floor(x / Pitch) + 0.5f) * Pitch;
        static bool Wheels(CritterKind k) => Kinds.IsVehicle(k);
        bool Drivable(Vector2 p) => p.magnitude < Bound - 5;

        public override Vector3 SpotFor(CritterKind k, Vector3 p)
        {
            if (Layout == 4)
            {
                bool sea = k == Kinds.Whale; if (k.Gait == Gait.Air || k.Gait == Gait.Float || IsWater(p.x, p.z) == sea) return p;
                for (int t = 1; t <= 24; t++) { float a = t * 2.4f, r = t * 1.6f; var q = p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); if (IsWater(q.x, q.z) == sea && new Vector2(q.x, q.z).magnitude < Bound - 4) return q; }
                return p;
            }
            if (Layout > 3 || !Wheels(k)) return p;
            // onto the nearest street, on one of its two lanes
            float sx = StreetAt(p.x), sz = StreetAt(p.z); bool upright = Mathf.Abs(p.x - sx) < Mathf.Abs(p.z - sz); float side = _rng.Chance(0.5f) ? Lane : -Lane; var on = upright ? new Vector3(sx + side, p.y, p.z) : new Vector3(p.x, p.y, sz + side);
            return Drivable(new Vector2(on.x, on.z)) ? on : p;
        }

        public override Vector3 Steer(Critter c, Vector3 wish, Vector3 away)
        {
            if (Layout == 4)
            {
                bool sea = c.Kind == Kinds.Whale; if (c.Kind.Gait == Gait.Air || c.Kind.Gait == Gait.Float || _sea == null) return wish;
                float look = 2.5f + c.Radius * 2, f = Sea(c.Pos.x + wish.x * look, c.Pos.z + wish.z * look); if (sea ? f > 0.60f : f < 0.45f) return wish;
                var g = new Vector3(Sea(c.Pos.x + 4, c.Pos.z) - Sea(c.Pos.x - 4, c.Pos.z), 0, Sea(c.Pos.x, c.Pos.z + 4) - Sea(c.Pos.x, c.Pos.z - 4)); if (g.sqrMagnitude < 1e-6f) return wish;
                return (wish * 0.3f + g.normalized * (sea ? 1 : -1)).normalized;
            }
            if (Layout > 3) return wish;
            return Wheels(c.Kind) ? Drive(c, away) : Walkies(c, wish);
        }

        /// <summary>c.State remembers the way the car is going (1-4), c.Aim.x the last crossing it dealt with.</summary>
        Vector3 Drive(Critter c, Vector3 away)
        {
            var p = new Vector2(c.Pos.x, c.Pos.z); float sx = StreetAt(p.x), sz = StreetAt(p.y);
            if (c.State < 1 || c.State > 4) { bool up = Mathf.Abs(p.x - sx) < Mathf.Abs(p.y - sz); c.State = up ? (p.x > sx ? 1 : 3) : (p.y < sz ? 2 : 4); c.Aim = Vector3.zero; }
            int d = c.State - 1; var dir = Dirs[d]; bool vertical = d % 2 == 0;
            // running from you beats the highway code: swing round if you are up ahead
            if (c.Scared && c.StateTimer <= 0 && dir.x * away.x + dir.y * away.z < -0.25f) { d = (d + 2) % 4; c.State = d + 1; dir = Dirs[d]; c.StateTimer = 1.6f; c.Aim = Vector3.zero; }
            if (c.StateTimer > 0) c.StateTimer -= Time.deltaTime;
            float along = vertical ? p.y : p.x, cross = StreetAt(along); int id = Mathf.RoundToInt(cross) * 7 + (vertical ? 1 : 2) + 1000;
            if (Mathf.Abs(along - cross) < 3.2f && (int)c.Aim.x != id)
            {
                c.Aim.x = id; int turn = _rng.Chance(c.Scared ? 0.75f : 0.5f) ? 0 : _rng.Chance(0.5f) ? 1 : 3; var hub = new Vector2(vertical ? sx : cross, vertical ? cross : sz);
                for (int t = 0; t < 4; t++) { int q = (d + turn + t) % 4; if (q == (d + 2) % 4 && t < 3) continue; if (!Drivable(hub + Dirs[q] * (Pitch * 0.75f))) continue; d = q; break; }
                if (d + 1 != c.State) { c.State = d + 1; dir = Dirs[d]; vertical = d % 2 == 0; c.Aim.x = Mathf.RoundToInt(vertical ? hub.y : hub.x) * 7 + (vertical ? 1 : 2) + 1000; }
            }
            if (!Drivable(p + dir * 5)) { d = (d + 2) % 4; c.State = d + 1; dir = Dirs[d]; vertical = d % 2 == 0; c.Aim = Vector3.zero; }
            // keep right
            float lane = vertical ? sx + (dir.y > 0 ? Lane : -Lane) - p.x : sz + (dir.x > 0 ? -Lane : Lane) - p.y; var fix = vertical ? new Vector2(1, 0) : new Vector2(0, 1); var go = dir + fix * Mathf.Clamp(lane * 0.55f, -1.1f, 1.1f);
            return new Vector3(go.x, 0, go.y).normalized;
        }

        /// <summary>Nobody strolls down the middle of the road: people out on the street head for the pavement.</summary>
        Vector3 Walkies(Critter c, Vector3 wish)
        {
            if (c.Scared) return wish;
            float bx = Mathf.Round(c.Pos.x / Pitch) * Pitch, bz = Mathf.Round(c.Pos.z / Pitch) * Pitch, dx = c.Pos.x - bx, dz = c.Pos.z - bz; const float edge = Walk * 0.5f - 0.5f;
            if (Mathf.Abs(dx) > edge) wish.x -= Mathf.Sign(dx) * 1.6f; if (Mathf.Abs(dz) > edge) wish.z -= Mathf.Sign(dz) * 1.6f;
            return wish.normalized;
        }
    }
}
