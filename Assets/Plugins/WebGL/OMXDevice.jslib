// Omnivex: device class for the WebGL player. iPadOS Safari reports itself as a Mac, so a Mac platform with a
// multi-touch screen is treated as a tablet. The page template sets window.omxDeviceClass first; this mirrors it.
mergeInto(LibraryManager.library, {
  OMX_IsTouchDevice: function () {
    if (typeof window !== "undefined" && window.omxDeviceClass) return window.omxDeviceClass === "mobile" ? 1 : 0;
    var ua = navigator.userAgent || "";
    var touchMac = /Macintosh|MacIntel/.test(ua + " " + (navigator.platform || "")) && navigator.maxTouchPoints > 1;
    return (/iPhone|iPad|iPod|Android/i.test(ua) || touchMac) ? 1 : 0;
  },
  // the canvas size in CSS pixels: lets the game size its UI and thumbstick by real screen size, not resolution
  OMX_CanvasCssWidth: function () { var c = Module['canvas']; return c ? c.clientWidth : 0; },
  OMX_CanvasCssHeight: function () { var c = Module['canvas']; return c ? c.clientHeight : 0; },
  // the page's full-screen button: only on the home screen, it would cover something everywhere else
  OMX_FullscreenButton: function (on) { var b = document.getElementById("fs"); if (b) b.style.visibility = on ? "visible" : "hidden"; },
  // short buzzes for bites and hits (Android browsers; everywhere else this does nothing)
  OMX_Vibrate: function (ms) { try { if (navigator.vibrate) navigator.vibrate(ms); } catch (e) {} }
});
