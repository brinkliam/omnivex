using OMX.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OMX.Game
{
    /// <summary>Builds the entire game at runtime from one object in an otherwise empty scene.</summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        public static int CurrentQuality { get; private set; } = 2;
        static Bootstrap _inst;
        RunController _run; CameraRig _rig; PlayerCreature _player; Ecosystem _eco; Arena _arena; Matriarch _boss; UIRoot _ui;
        Look _look; AudioDirector _audio;
        bool _dev;
        /// <summary>Dev mode (?dev=1, Editor, development builds): enables the dev keys and the boss-fight biomass log.</summary>
        public static bool Dev { get; private set; }
        float _hurtPulse;

        void Awake()
        {
            _inst = this; Fmt.SpeakEnglish();
            Application.targetFrameRate = 60;
            if (!Application.isEditor) Time.maximumDeltaTime = 0.1f;   // after a hiccup the game goes on where it was: nobody gets bitten in a picture that was never shown
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            _dev = Application.isEditor || Debug.isDebugBuild || (Application.absoluteURL ?? "").Contains("dev=1");
            Dev = _dev;
        }

        float _stepAt; readonly System.Text.StringBuilder _steps = new System.Text.StringBuilder();
        void Step(string what) { float now = Time.realtimeSinceStartup; _steps.Append(what).Append(' ').Append(((now - _stepAt) * 1000).ToString("0")).Append(", "); _stepAt = now; }

        void Start()
        {
            _stepAt = Time.realtimeSinceStartup; float began = _stepAt;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var input = new GameObject("Input").AddComponent<InputRouter>();

            _run = new GameObject("Run").AddComponent<RunController>();
            var services = new ServicesHub(_run);
            _run.Services = services;

            _rig = new GameObject("CameraRig").AddComponent<CameraRig>();
            _rig.Init();
            var cd = _rig.Cam.GetUniversalAdditionalCameraData();
            cd.renderPostProcessing = true;
            cd.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            _rig.Cam.allowHDR = true;

            Step("saves"); _look = new GameObject("Look").AddComponent<Look>();
            _look.Init(_rig); Step("light");

            var fx = new GameObject("Fx").AddComponent<Fx>();
            var audio = new GameObject("Audio").AddComponent<AudioDirector>();
            audio.Init(); Step("sounds");
            audio.MusicVolume = services.Save.settings.music; audio.SfxVolume = services.Save.settings.sfx;
            _rig.ShakeEnabled = services.Save.settings.shake; Haptics.Enabled = services.Save.settings.haptics; _audio = audio;

            int seed = services.Save.seed != 0 ? services.Save.seed : Random.Range(1, 999999);
            _arena = new GameObject("Arena").AddComponent<Arena>();
            _arena.Build(seed); Step("pond");

            _eco = new GameObject("Ecosystem").AddComponent<Ecosystem>();
            _eco.Arena = _arena; _eco.Audio = audio; _eco.Init(seed);

            _player = new GameObject("Omnivex").AddComponent<PlayerCreature>();
            _player.Arena = _arena; _arena.Player = _player; _player.Eco = _eco; _player.Rig = _rig; _player.Audio = audio;
            _player.Init(Skins.Get(services.Save.skin));
            _eco.Player = _player;
            fx.Init(_player.transform); Step("creatures and effects");

            var hazards = new GameObject("Hazards").AddComponent<Hazards>();
            hazards.Arena = _arena; hazards.Eco = _eco; hazards.Player = _player; hazards.Audio = audio;
            hazards.Build();

            var proj = new GameObject("Projectiles").AddComponent<Projectiles>();
            proj.Eco = _eco; proj.Player = _player; proj.Arena = _arena; proj.Audio = audio; proj.Rig = _rig;
            proj.Init();

            _boss = new GameObject("Matriarch").AddComponent<Matriarch>();
            _boss.Player = _player; _boss.Eco = _eco; _boss.Rig = _rig; _boss.Audio = audio; _boss.Arena = _arena;
            _boss.Build();

            // Stage 2: the town, its military and its boss (built lazily when the run reaches them)
            var town = new GameObject("Harrowgate").AddComponent<Town>();
            town.Player = _player; town.Eco = _eco; town.Rig = _rig; town.Audio = audio;
            town.gameObject.SetActive(false);
            var military = new GameObject("Military").AddComponent<Military>();
            military.Eco = _eco; military.Player = _player; military.Town = town; military.Audio = audio;
            var bastion = new GameObject("Bastion").AddComponent<Bastion>();
            bastion.Player = _player; bastion.Eco = _eco; bastion.Rig = _rig; bastion.Audio = audio; bastion.Town = town;
            bastion.Build(); Step("bosses");

            _ui = new GameObject("UI").AddComponent<UIRoot>();
            _ui.Run = _run; _ui.Services = services; _ui.Player = _player; _ui.Boss = _boss; _ui.Rig = _rig; _ui.Audio = audio; _ui.Eco = _eco;
            _ui.Init(); Step("menus");

            _run.Player = _player; _run.Eco = _eco; _run.Arena = _arena; _run.Hazards = hazards; _run.Boss = _boss;
            _run.Rig = _rig; _run.Audio = audio; _run.UI = _ui; _run.Proj = proj;
            _run.Town = town; _run.Military = military; _run.Bastion = bastion;
            _run.OnStageChanged = ApplyMood;
            var crumbs = new GameObject("Crumbs").AddComponent<Crumbs>(); crumbs.Player = _player; crumbs.World = _arena; _run.Crumbs = crumbs;
            var feel = new GameObject("Feel").AddComponent<Feel>();
            feel.Run = _run; feel.Player = _player; feel.Rig = _rig; feel.Eco = _eco; feel.Town = town; feel.Audio = audio; feel.UI = _ui; feel.Services = services;
            feel.Init();
            _run.Init();

            int q = services.Save.settings.quality;
            ApplyQuality(q >= 0 ? q : Mathf.Min(IsMobileLike ? 1 : 2, SmoothFrames.KnownTier));
            new GameObject("SmoothFrames").AddComponent<SmoothFrames>();

            // the lair: the hatchling idles in the shallows while the pool lives around it
            _rig.Target = _player.transform; _rig.SnapToTarget();
            _run.EnterLair(); fx.Rehearse(_player.transform.position);
            Step("home screen"); Debug.Log($"[OMX] Start: {_steps}({Skin.Painted} button textures {Skin.PaintSeconds * 1000:0} ms) in all {(Time.realtimeSinceStartup - began) * 1000:0} ms, {began * 1000:0} before");
            Debug.Log("[OMX] Omnivex ready. Seed " + seed + (_dev ? " (dev keys: F6 get eaten, F7 heal, F8 boss fight, F9 next stage, F10 grow one tier)" : ""));
            if (_dev) _ui.SetDevHint("DEV  F6 die  |  F7 heal  |  F8 boss  |  F9 next stage  |  F10 grow");
        }

        /// <summary>Every world has its own light, haze and grading; the change eases in rather than snapping.</summary>
        void ApplyMood(int stage)
        {
            Fx.I?.SetAmbientStage(stage); _audio?.SetWorld(stage, _eco != null && _eco.FishPhase);
            _look.Set(Mood.For(stage, _eco != null && _eco.FishPhase), Time.timeSinceLevelLoad < 2 ? 0 : 0.6f);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern int OMX_IsTouchDevice();
#endif
        /// <summary>Phones and tablets, including iPads whose Safari claims to be a Mac (see OMXDevice.jslib).</summary>
        static bool? _mobileLike;
        public static void ForceMobile(bool on) => _mobileLike = on;
        public static bool IsMobileLike
        {
            get
            {
                if (_mobileLike.HasValue) return _mobileLike.Value;
                bool m = Application.isMobilePlatform;
#if UNITY_WEBGL && !UNITY_EDITOR
                try { if (OMX_IsTouchDevice() == 1) m = true; } catch { }
#endif
                _mobileLike = m;
                return m;
            }
        }

        public static void ApplyQuality(int q)
        {
            CurrentQuality = Mathf.Clamp(q, 0, 2);
            var names = QualitySettings.names;
            int mobile = System.Array.FindIndex(names, n => n.ToLowerInvariant().Contains("mobile"));
            int pc = System.Array.FindIndex(names, n => n.ToLowerInvariant().Contains("pc"));
            int level = CurrentQuality == 2 ? (pc >= 0 ? pc : names.Length - 1) : (mobile >= 0 ? mobile : 0);
            QualitySettings.SetQualityLevel(level, true);
            if (Fx.I != null) Fx.I.Quality = CurrentQuality == 0 ? 0.45f : CurrentQuality == 1 ? 0.75f : 1f;
            if (_inst != null)
            {
                if (_inst._look != null) { _inst._look.SetShadows(CurrentQuality > 0); _inst._look.SetBloom(CurrentQuality > 0); }
                var cd = _inst._rig?.Cam.GetUniversalAdditionalCameraData();
                if (cd != null) cd.antialiasing = CurrentQuality == 2 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.FastApproximateAntialiasing;
            }
            // phones and tablets: one shadow cascade, whatever tier asset is active
            int cascades = -1;
            if (CurrentQuality < 2 && !Application.isEditor && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowCascadeCount = 1;   // the distance follows the camera (see Look)
                cascades = urp.shadowCascadeCount;
            }
            else if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset cur) cascades = cur.shadowCascadeCount;
            if (SmoothFrames.I != null) SmoothFrames.I.Apply();
            Debug.Log($"[OMX] Quality {CurrentQuality} ({(IsMobileLike ? "phone/tablet" : "desktop")}) -> tier '{names[level]}', shadow cascades {cascades}, AA {(CurrentQuality == 2 ? "SMAA" : "FXAA")}");
        }

        float _hpLast = -1;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_run != null && _run.State == RunState.Lair && _rig != null)
            {
                // the creature poses for the camera: a slow sway in front of its face, closer or further as the open menu asks
                if (_run.Services.Save.settings.quality < 0 && SmoothFrames.I != null) SmoothFrames.I.TakeSimplerLook();
                float r = _player.Radius; _rig.Yaw = Mathf.LerpAngle(_rig.Yaw, Mathf.Sin(Time.unscaledTime * 0.27f) * _ui.ViewSway, 1 - Mathf.Exp(-dt * 3));
                _rig.Cinematic(_player.transform.position + Vector3.up * r * 0.35f, _ui.ViewDistance * r * 2, 1, _ui.ViewPitch); _rig.Shift = _ui.ViewShift;
            }
            else if (_rig != null && _run != null && _run.State != RunState.StageClear && _run.State != RunState.BossIntro && !_boss.Active) _rig.Yaw = Mathf.MoveTowardsAngle(_rig.Yaw, 0, dt * 90);
            else if (_rig != null && _boss.Active) _rig.Yaw = Mathf.MoveTowardsAngle(_rig.Yaw, 0, dt * 90);

            if (_rig != null && _run != null && _run.State != RunState.Lair) _rig.Shift = Vector2.zero;

            // damage feedback: chromatic pulse and vignette tint
            if (_player != null && _player.Genome != null)
            {
                if (_hpLast >= 0 && _player.Health < _hpLast - 0.5f) _hurtPulse = 1;
                _hpLast = _player.Health;
                _hurtPulse = Mathf.MoveTowards(_hurtPulse, 0, dt * 2.5f);
                float low = _player.IsAlive ? Mathf.Clamp01(1 - _player.Health / _player.MaxHealth * 3f) : 1;
                _look.Hurt = _hurtPulse; _look.LowHealth = low;
            }

            if (_dev) DevKeys();
        }

        void DevKeys()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || _player.Genome == null) return;
            if (kb.f6Key.wasPressedThisFrame) { for (int i = 0; i < 40 && _player.IsAlive; i++) _player.TakeDamage(9999, _player.transform.position + Vector3.forward, true); Debug.Log("[OMX] dev: eaten"); }
            if (kb.f7Key.wasPressedThisFrame) { _player.Revive(1f); Debug.Log("[OMX] dev: full heal"); }
            if (kb.f8Key.wasPressedThisFrame) { _run.DevBastion(); Debug.Log("[OMX] dev: Bastion fight"); }
            if (kb.f9Key.wasPressedThisFrame) { _run.DevJumpToStage2(); Debug.Log("[OMX] dev: jumped to stage 2"); }
            if (kb.f10Key.wasPressedThisFrame) { _run.DevGrowTier(); Debug.Log("[OMX] dev: grew one tier"); }
        }
    }
}
