using OMX.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OMX.Game
{
    /// <summary>
    /// Keeps the game fluid on every device: the 3D picture gets as many pixels as the device can draw 60 times a second (see FramePacer),
    /// menus and text always stay sharp. What a device can do is remembered for next time.
    /// </summary>
    public sealed class SmoothFrames : MonoBehaviour
    {
        const string KeyScale = "omx_scale", KeyTier = "omx_tier";
        public static SmoothFrames I { get; private set; }
        FramePacer _p; int _w, _h; bool _off;

        /// <summary>The best look this device has managed so far (2 if it never struggled).</summary>
        public static int KnownTier => PlayerPrefs.GetInt(KeyTier, 2);

        void Awake()
        {
            I = this; _off = Application.isEditor;   // in the Editor this would change the pipeline asset on disk
            Begin(PlayerPrefs.GetFloat(KeyScale, 1));
        }

        void Begin(float start)
        {
            // more than about 1.7 million pixels is wasted on a tablet's small, dense screen
            _w = Screen.width; _h = Screen.height; float most = Mathf.Sqrt((Bootstrap.CurrentQuality == 0 ? 1.0e6f : Bootstrap.CurrentQuality == 1 ? 1.7e6f : 3.7e6f) / Mathf.Max(1, _w * (float)_h));
            _p = new FramePacer(most, start); Apply();
        }

        /// <summary>Call after the quality level has changed: each level has its own pipeline asset.</summary>
        public void Apply()
        {
            if (_off || _p == null) return;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp && Mathf.Abs(urp.renderScale - _p.Scale) > 0.004f) urp.renderScale = _p.Scale;
        }

        /// <summary>The player has picked a look: start over with it.</summary>
        public void Restart() { if (!_off) Begin(1); }

        void Update()
        {
            if (_off) return;
            if (Screen.width * Screen.height != _w * _h) { Begin(_p.Scale); return; }
            if (!_p.Frame(Time.unscaledDeltaTime)) return;
            Apply(); PlayerPrefs.SetFloat(KeyScale, _p.Scale); Debug.Log("[OMX] Picture size " + _p.Scale.ToString("0.00"));
        }

        /// <summary>Between runs only: a device that struggles even with few pixels gets the simpler look, unless the player has chosen one.</summary>
        public bool TakeSimplerLook()
        {
            if (_off || !_p.TooSlow || Bootstrap.CurrentQuality == 0) return false;
            int tier = Bootstrap.CurrentQuality - 1; PlayerPrefs.SetInt(KeyTier, tier); Bootstrap.ApplyQuality(tier); Begin(0.8f); return true;
        }
    }
}
