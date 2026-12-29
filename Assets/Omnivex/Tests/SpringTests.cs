using NUnit.Framework;
using OMX.Core;

namespace OMX.Tests
{
    public class SpringTests
    {
        // every stiffness and damping the game uses: jaw, creature, tank, critters, dropped things, queen, buildings, ducking buildings
        static readonly float[][] Used = { new[] { 700f, 36f }, new[] { 240f, 13f }, new[] { 150f, 9f }, new[] { 260f, 15f }, new[] { 190f, 7f }, new[] { 170f, 9f }, new[] { 260f, 11f }, new[] { 150f, 17f } };

        [Test]
        public void NoSpringBlowsUpHoweverSlowTheFrames()
        {
            foreach (var s in Used)
                foreach (float dt in new[] { 1 / 120f, 1 / 60f, 1 / 30f, 0.04f, 0.05f, 0.1f, 0.25f, 1f })
                {
                    float x = 0, v = 9;
                    for (int i = 0; i < 1500; i++) { Spring.Step(ref x, ref v, i % 200 < 100 ? 0.5f : 0, s[0], s[1], dt); Assert.Less(System.Math.Abs(x), 20f, "stiff " + s[0] + " at dt " + dt); }
                    for (float t = 0; t < 12; t += dt) Spring.Step(ref x, ref v, 0, s[0], s[1], dt);
                    Assert.Less(System.Math.Abs(x), 0.01f, "does not come to rest: stiff " + s[0] + " at dt " + dt);
                }
        }

        [Test]
        public void ItStillBounces()
        {
            float x = 0, v = 7, most = 0, least = 0;
            for (int i = 0; i < 60; i++) { Spring.Step(ref x, ref v, 0, 240, 13, 1 / 60f); most = System.Math.Max(most, x); least = System.Math.Min(least, x); }
            Assert.Greater(most, 0.15f); Assert.Less(least, -0.02f);
        }

        [Test]
        public void AStopTakesTheSpeedAway()
        {
            float x = 0, v = 100; Spring.Step(ref x, ref v, 0, 240, 13, 1 / 60f, -0.3f, 0.3f);
            Assert.AreEqual(0.3f, x); Assert.LessOrEqual(v, 0f);
        }
    }
}
