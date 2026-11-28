using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// Physical screen size estimates, so the UI and the thumbstick are sized for hands, not pixels.
    /// WebGL reads the canvas size in CSS pixels (OMXDevice.jslib); Android/iOS use Screen.dpi (CSS px ~ dp).
    /// </summary>
    public static class DeviceInfo
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern int OMX_CanvasCssWidth();
#endif
        static int _frame = -1;
        static float _cssPerPx = 1;

        /// <summary>CSS pixels (≈ Android dp / iOS points) per screen pixel.</summary>
        public static float CssPerScreenPx
        {
            get
            {
                if (_frame == Time.frameCount) return _cssPerPx;
                _frame = Time.frameCount;
                float v = 1;
#if UNITY_WEBGL && !UNITY_EDITOR
                try { int w = OMX_CanvasCssWidth(); if (w > 0 && Screen.width > 0) v = w / (float)Screen.width; } catch { }
#else
                if (Application.isMobilePlatform && Screen.dpi > 0) v = 160f / Screen.dpi;
#endif
                _cssPerPx = Mathf.Clamp(v, 0.1f, 4f);
                return _cssPerPx;
            }
        }

        public static bool IsTouch => Bootstrap.IsMobileLike;
        public static float CssShortSide => Mathf.Min(Screen.width, Screen.height) * CssPerScreenPx;
        public static bool IsTablet => IsTouch && CssShortSide >= 600;
        public static bool IsPhone => IsTouch && !IsTablet;

        /// <summary>Screen pixels per millimetre. Phones run ~6 CSS px/mm, tablets ~5.2, desktop monitors ~3.8 (96 dpi).</summary>
        public static float ScreenPxPerMm
        {
            get
            {
                float cssPerMm = IsPhone ? 6.0f : IsTablet ? 5.2f : 3.78f;
                return cssPerMm / CssPerScreenPx;
            }
        }

        /// <summary>
        /// The UI panel's short side in reference units. Smaller = bigger UI. Phones get a compact canvas so text stays
        /// legible on a 390-px-wide screen; tablets scale with their real size so the HUD isn't the phone layout blown up
        /// tiny; desktops keep the original 720.
        /// </summary>
        public static int UiShortSide
        {
            get
            {
                if (IsPhone) return 540;
                if (IsTablet) return Mathf.Clamp(Mathf.RoundToInt(CssShortSide * 0.78f), 560, 720);
                return 720;
            }
        }
    }
}
