using System;
using NUnit.Framework;
using OMX.Core;

namespace OMX.Tests
{
    public class FramePacerTests
    {
        /// <summary>A pretend device: how long a frame takes at a picture size, shown at the screen's rhythm.</summary>
        static float Play(FramePacer p, float cpuMs, float gpuMs, float seconds, float capMs = 16.7f)
        {
            float t = 0, last = 0;
            while (t < seconds) { float work = Math.Max(cpuMs, gpuMs * p.Scale * p.Scale); last = (float)Math.Ceiling(work / capMs - 0.001) * capMs / 1000f; t += last; p.Frame(last); }
            return last * 1000;
        }

        [Test] public void AFastPhoneKeepsEveryPixel() { var p = new FramePacer(1, 1); Assert.Less(Play(p, 5, 12, 120), 17); Assert.AreEqual(1, p.Scale, 0.001f); Assert.IsFalse(p.TooSlow); }

        [Test] public void ASlowPhoneIsFluidWithinSeconds()
        {
            foreach (float gpu in new[] { 18f, 24f, 32f, 40f }) { var p = new FramePacer(1, 1); Assert.Less(Play(p, 6, gpu, 16), 17, gpu + " ms"); Assert.Less(p.Scale, 1); Assert.IsFalse(p.TooSlow); }
        }

        [Test] public void ItSettlesInsteadOfPumping()
        {
            var p = new FramePacer(1, 1); Play(p, 6, 24, 30); int changes = 0; float was = p.Scale;
            for (int i = 0; i < 40; i++) { Play(p, 6, 24, 15); if (p.Scale != was) { changes++; was = p.Scale; } }
            Assert.LessOrEqual(changes, 5, "ten minutes of play"); Assert.Less(Play(p, 6, 24, 5), 17);
        }

        [Test] public void ACappedBrowserKeepsItsSharpPicture()
        {
            // battery saver: 30 frames a second whatever we do
            var p = new FramePacer(1, 1); Play(p, 5, 10, 60, 33.3f); Assert.AreEqual(1, p.Scale, 0.001f); Assert.IsFalse(p.TooSlow);
        }

        [Test] public void ASlowProcessorIsNotCuredWithFewerPixels() { var p = new FramePacer(1, 1); Play(p, 30, 8, 60); Assert.AreEqual(1, p.Scale, 0.001f); }

        [Test] public void AVeryWeakPhoneAsksForTheSimplerLook() { var p = new FramePacer(1, 1); Play(p, 8, 110, 60); Assert.AreEqual(FramePacer.Least, p.Scale, 0.001f); Assert.IsTrue(p.TooSlow); }

        [Test] public void ComingBackFromAnotherAppIsNotSlowness() { var p = new FramePacer(1, 1); for (int i = 0; i < 500; i++) { p.Frame(0.016f); if (i % 20 == 0) p.Frame(3f); } Assert.AreEqual(1, p.Scale); }

        [Test] public void DenseTabletScreensStartWithFewerPixels() { var p = new FramePacer(0.65f, 1); Assert.AreEqual(0.65f, p.Scale, 0.001f); Play(p, 5, 10, 300); Assert.AreEqual(0.65f, p.Scale, 0.001f); }
    }
}
