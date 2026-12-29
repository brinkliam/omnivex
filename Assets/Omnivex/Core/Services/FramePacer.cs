using System;

namespace OMX.Core
{
    /// <summary>
    /// Decides how many pixels the 3D picture gets on this device. Can't keep up: fewer, within seconds. Room to spare for a while: a little
    /// more again. And when fewer pixels don't help (the browser caps the frames, or the processor is the slow part) the sharp picture comes back.
    /// </summary>
    public sealed class FramePacer
    {
        public const float Least = 0.6f;
        const float Window = 1.5f, Slow = 1 / 48f, Smooth = 1 / 56f;

        /// <summary>1 = every pixel of the screen, 0.6 = 60% of the width and height.</summary>
        public float Scale { get; private set; }
        public float Most { get; }
        /// <summary>At the fewest pixels and still slow: this device needs the simpler look.</summary>
        public bool TooSlow { get; private set; }

        float _sum, _top, _topTime, _ceiling;
        int _n, _slow, _good, _steps;
        bool _noUse;

        public FramePacer(float most, float start)
        {
            Most = Math.Max(Least, Math.Min(1, most)); Scale = Math.Max(Least, Math.Min(Most, start)); _ceiling = Most;
        }

        /// <summary>One frame has passed. True when Scale has changed.</summary>
        public bool Frame(float dt)
        {
            if (dt <= 0 || dt > 0.25f) { _sum = 0; _n = 0; _slow = 0; return false; }   // loading, or back from the background
            _sum += dt; _n++;
            if (_sum < Window) return false;
            float avg = _sum / _n; _sum = 0; _n = 0;
            if (avg > Slow) { _good = 0; return ++_slow >= 2 && Less(avg); }
            _slow = 0; _steps = 0;
            if (avg > Smooth || Scale >= _ceiling - 0.01f || ++_good < 30) return false;
            _good = 0; Scale = Math.Min(_ceiling, Scale + 0.05f); return true;
        }

        bool Less(float avg)
        {
            _slow = 0;
            if (_noUse) return false;
            if (_steps == 0) { _top = Scale; _topTime = avg; }
            bool helps = avg < _topTime * 0.93f;
            if (_steps == 2 && !helps) { _noUse = true; bool moved = Scale != _top; Scale = _top; _ceiling = Math.Max(_ceiling, _top); return moved; }
            if (Scale <= Least + 0.001f) { TooSlow = helps || avg > 1 / 25f; return false; }
            _steps++; _ceiling = Math.Max(Least, Scale - 0.05f);   // never back up to a size that was too much
            Scale = Math.Max(Least, Scale - (avg > 1 / 36f ? 0.15f : 0.1f));
            return true;
        }
    }
}
