using System;

namespace OMX.Core
{
    /// <summary>
    /// The bounce in everything that wobbles: jaws, bellies, buildings, bumped marbles. Solved so that it can never blow up, however long a
    /// frame takes. (The usual two-line spring does: below 25 frames a second the creature's jaw flew off to infinity and took the creature with it.)
    /// </summary>
    public static class Spring
    {
        public static void Step(ref float x, ref float v, float goal, float stiff, float damp, float dt)
        {
            if (dt <= 0) return;
            int n = Math.Max(1, Math.Min(6, (int)Math.Ceiling(dt * 90))); float h = dt / n, k = 1f / (1 + h * damp + h * h * stiff);
            for (int i = 0; i < n; i++) { v = (v + h * stiff * (goal - x)) * k; x += v * h; }
        }

        /// <summary>The same with stops at both ends: it rests against a stop instead of storing up speed behind it.</summary>
        public static void Step(ref float x, ref float v, float goal, float stiff, float damp, float dt, float min, float max)
        {
            Step(ref x, ref v, goal, stiff, damp, dt);
            if (x < min) { x = min; if (v < 0) v = 0; } else if (x > max) { x = max; if (v > 0) v = 0; }
        }
    }
}
