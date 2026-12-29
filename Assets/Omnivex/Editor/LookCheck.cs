using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using OMX.Core;
using OMX.Game;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.UIElements;

namespace OMX.EditorTools
{
    /// <summary>
    /// Photographs the real game from a batch-mode Editor, so looks and balance can be checked without a build or a phone.
    /// Start:  unity run . -- -executeMethod OMX.EditorTools.LookCheck.Serve      (stays open)
    /// Then write commands to Logs/look/request.txt, one per line; pictures and done.txt appear beside it. "quit" ends it.
    /// See docs/OVERHAUL.md for the command list.
    /// </summary>
    [InitializeOnLoad]
    public static class LookCheck
    {
        const string Dir = "Logs/look", K = "omx.look.";
        static IEnumerator _it; static int _lastFrame = -1; static double _refreshAt;
        static readonly List<string> _log = new List<string>();

        static LookCheck()
        {
            if (!SessionState.GetBool(K + "on", false)) return;
            EditorApplication.update += Tick;
            CompilationPipeline.assemblyCompilationFinished += OnCompiled;
            _refreshAt = EditorApplication.timeSinceStartup;
        }

        static void OnCompiled(string asm, CompilerMessage[] msgs)
        {
            foreach (var m in msgs) if (m.type == CompilerMessageType.Error) SessionState.SetString(K + "err", SessionState.GetString(K + "err", "") + m.message + "\n");
        }

        public static void Serve()
        {
            Directory.CreateDirectory(Dir);
            File.Delete(Dir + "/done.txt");
            // this machine has 10 GB for everything: no spare import workers sitting in memory
            EditorUserSettings.desiredImportWorkerCount = 1; EditorUserSettings.standbyImportWorkerCount = 0; EditorUserSettings.idleImportWorkerShutdownDelayMilliseconds = 1000;
            SessionState.SetBool(K + "on", true); State = "idle";
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            EditorApplication.update += Tick;
            CompilationPipeline.assemblyCompilationFinished += OnCompiled;
            File.WriteAllText(Dir + "/ready.txt", DateTime.Now.ToString("HH:mm:ss"));
            Debug.Log("[LOOK] serving");
        }

        static string State { get => SessionState.GetString(K + "state", "idle"); set => SessionState.SetString(K + "state", value); }
        static string Cmds { get => SessionState.GetString(K + "cmds", ""); set => SessionState.SetString(K + "cmds", value); }

        static void Finish(string how)
        {
            foreach (var b in _bad) _log.Add("GAME ERROR x" + b.Value + ": " + b.Key); _bad.Clear();
            _log.Insert(0, how + "  " + DateTime.Now.ToString("HH:mm:ss"));
            File.WriteAllText(Dir + "/done.txt", string.Join("\n", _log) + "\n"); _log.Clear(); _it = null; State = "idle";
        }

        static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            try
            {
                switch (State)
                {
                    case "idle":
                        if (!File.Exists(Dir + "/request.txt")) { System.Threading.Thread.Sleep(EditorApplication.isPlaying ? 60 : 120); return; }
                        string text; try { text = File.ReadAllText(Dir + "/request.txt"); } catch (IOException) { return; }
                        File.Delete(Dir + "/request.txt"); File.Delete(Dir + "/done.txt");
                        SessionState.SetString(K + "err", ""); Cmds = text;
                        if (text.TrimStart().StartsWith("quit")) { SessionState.SetBool(K + "on", false); File.WriteAllText(Dir + "/done.txt", "bye\n"); EditorApplication.Exit(0); return; }
                        State = text.Contains("refresh") ? "refresh" : text.Contains("restart") ? "restart" : "go";
                        break;
                    case "restart":
                        if (EditorApplication.isPlaying) { EditorApplication.ExitPlaymode(); return; }
                        State = "go"; break;
                    case "refresh":
                        if (EditorApplication.isPlaying) { EditorApplication.ExitPlaymode(); return; }
                        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                        State = "compiled"; _refreshAt = EditorApplication.timeSinceStartup + 1.5; AssetDatabase.Refresh();
                        break;
                    case "compiled":
                        if (EditorApplication.timeSinceStartup < _refreshAt) return;
                        if (EditorUtility.scriptCompilationFailed) { _log.Add(SessionState.GetString(K + "err", "")); Finish("COMPILE FAILED"); return; }
                        State = "go"; break;
                    case "go":
                        if (!EditorApplication.isPlaying) { if (!EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.EnterPlaymode(); return; }
                        State = "run"; _it = Play(Cmds); _lastFrame = Time.frameCount;
                        break;
                    case "run":
                        if (_it == null) { Finish("INTERRUPTED"); return; }
                        if (Time.frameCount == _lastFrame) return;
                        _lastFrame = Time.frameCount;
                        EveryFrame(); Follow();
                        if (!_it.MoveNext()) Finish("OK");
                        break;
                }
            }
            catch (Exception e) { _log.Add(e.ToString()); Debug.LogException(e); Finish("FAILED"); }
        }

        // ------------------------------------------------------------------ the running game

        static int _w = 1604, _h = 720; static RenderTexture _rt; static bool _ui = true, _god = true, _auto = true, _pilot, _clumsy; static float _fps = 30;
        static RunController _run; static CameraRig _rig; static UIDocument _doc; static MethodInfo _renderPanels, _repaintPanels;
        static readonly List<Texture2D> _snaps = new List<Texture2D>(); static readonly List<string> _snapNames = new List<string>();
        static (float yaw, float pitch, float dist)? _cam; static Vector3? _camAt;
        static double _cpu; static int _cpuN; static readonly System.Diagnostics.Stopwatch _sw = new System.Diagnostics.Stopwatch();
        static Unity.Profiling.ProfilerRecorder _draws, _tris, _pass;

        static readonly Dictionary<string, int> _bad = new Dictionary<string, int>(); static bool _listening;
        static void Hear(string text, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            var at = ""; foreach (var l in stack.Split('\n')) if (l.Contains("OMX.") && !l.Contains("LookCheck")) { at = " @ " + l.Trim(); break; }
            var key = (text + at).Replace('\n', ' '); if (key.Length > 330) key = key.Substring(0, 330); _bad.TryGetValue(key, out int n); if (n > 0 || _bad.Count < 14) _bad[key] = n + 1;
        }

        static void Setup()
        {
            if (!_listening) { _listening = true; Application.logMessageReceived += Hear; }
            Time.captureFramerate = (int)_fps;
            _run = UnityEngine.Object.FindFirstObjectByType<RunController>(); _rig = _run != null ? _run.Rig : null;
            if (_rig == null) return;
            if (_rt == null || _rt.width != _w || _rt.height != _h)
            {
                _rt = new RenderTexture(_w, _h, GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormat.D24_UNorm_S8_UInt) { name = "look" }; _rt.Create();
            }
            _rig.Cam.targetTexture = _rt;
            _doc = UnityEngine.Object.FindFirstObjectByType<UIDocument>();
            if (_doc != null) { _doc.panelSettings.targetTexture = _rt; _doc.panelSettings.clearColor = false; _doc.panelSettings.clearDepthStencil = true; }
            var ut = typeof(VisualElement).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility");
            const BindingFlags any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            _renderPanels = ut?.GetMethod("RenderOffscreenPanels", any); _repaintPanels = ut?.GetMethod("RepaintPanels", any);
            if (_renderPanels == null) foreach (var m in ut.GetMethods(any)) _log.Add("ui util: " + m.Name + "(" + m.GetParameters().Length + ")");
            if (!_draws.Valid)
            {
                _draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
                _tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
                _pass = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count");
            }
        }

        static readonly FieldInfo Invuln = typeof(PlayerCreature).GetField("_invuln", BindingFlags.Instance | BindingFlags.NonPublic), Offer = typeof(RunController).GetField("_offer", BindingFlags.Instance | BindingFlags.NonPublic);

        static void EveryFrame()
        {
            if (_run == null || _rig == null) return;
            if (_sw.IsRunning) { _cpu += _sw.Elapsed.TotalMilliseconds; _cpuN++; }
            _sw.Restart();
            if (_god && _run.Player != null) Invuln.SetValue(_run.Player, 5f);
            if (_auto && _run.State == RunState.Evolving && Offer.GetValue(_run) is List<MutationDef> o && o.Count > 0) _run.Choose(o[0]);
            if (_speed != 1 && Time.timeScale == 1 && (_run.State == RunState.Playing || _run.State == RunState.BossIntro)) Time.timeScale = _speed;   // an Evolve screen sets the clock back to normal
            if (_pilot) Steer(); else if (InputRouter.I != null) InputRouter.I.Autopilot = null;
            if (_cam.HasValue)
            {
                var c = _cam.Value; _rig.Yaw = c.yaw; _rig.Cinematic(_camAt ?? _run.Player.transform.position, c.dist, 1, c.pitch);
            }
            _rig.Cam.Render();
        }

        static float _speed = 1;

        /// <summary>A simple player: chase the best nearby bite, keep away from bigger hunters, circle and bite bosses.</summary>
        static void Steer()
        {
            var p = _run.Player; if (p == null || InputRouter.I == null) return;
            var at = p.transform.position; Vector3 go = Vector3.zero; float best = 0;
            foreach (var c in _run.Eco.Live)
            {
                if (!c.Alive || c.Digest >= 0 || c.Kind.Brain == Brain.Ally) continue;
                var d = c.Pos - at; d.y = 0; float m = Mathf.Max(0.5f, d.magnitude);
                bool food = c.Kind.Brain == Brain.Morsel || c.Radius < p.Radius * c.Kind.EatRatio;
                if (food) { if (c.Kind.Altitude > 0 && p.Radius < c.Kind.Altitude * 0.35f) continue; float s = Mathf.Max(0.2f, c.Radius) / (m + p.Radius); if (s > best) { best = s; go = d / m; } }
                else if (c.Hostile && m < p.Radius * 3 + c.Radius * 3 && !(_clumsy && Mathf.PerlinNoise(Time.time * 0.45f, c.Radius * 7) < 0.55f)) { go -= d / m * 2.2f; best = 9; }
            }
            var boss = _run.ActiveBoss;
            if (boss.Active) { var d = boss.Position - at; d.y = 0; if (boss.Exposed || Mathf.Repeat(Time.time, 6) < 3.2f) { go = d.normalized; if (d.magnitude < boss.Radius * 2.5f + p.Radius * 2) p.Dash(); } else go = (go.normalized - d.normalized * 0.8f + Vector3.Cross(Vector3.up, d.normalized) * 0.8f); }
            else if (best <= 0) go = -at.normalized + new Vector3(Mathf.Sin(Time.time * 0.4f), 0, Mathf.Cos(Time.time * 0.3f));
            var v = new Vector2(go.x, go.z); InputRouter.I.Autopilot = v.sqrMagnitude > 0.001f ? v.normalized : Vector2.zero;
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        static IEnumerator Play(string text)
        {
            _cam = null; _camAt = null; _snaps.Clear(); _snapNames.Clear(); _bad.Clear();
            for (int i = 0; i < 3; i++) { Setup(); yield return null; }
            var prof = Application.persistentDataPath;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim(); if (line.Length == 0 || line[0] == '#') continue;
                var a = line.Split(' '); int stop;
                switch (a[0])
                {
                    case "refresh": case "restart": break;
                    case "size": _w = int.Parse(a[1]); _h = int.Parse(a[2]); DeviceInfo.Override = new Vector2Int(_w, _h); DeviceInfo.OverrideCss = a.Length > 3 ? F(a[3]) : 0.5f; Setup(); yield return null; break;
                    case "mobile": Bootstrap.ForceMobile(a[1] == "on"); break;
                    case "quality": Bootstrap.ApplyQuality(int.Parse(a[1])); Setup(); break;
                    case "ui": _ui = a[1] == "on"; break;
                    case "god": _god = a[1] == "on"; break;
                    case "auto": _auto = a[1] == "on"; break;
                    case "pilot": _pilot = a[1] != "off"; _clumsy = a[1] == "clumsy"; break;   // clumsy = a beginner who sees danger only about half of the time
                    case "consent": _run.Services.SetAge(AgeBand.Adult); _run.Services.SetConsent(false); break;
                    case "hatch": _run.StartRun(a.Length > 1 ? int.Parse(a[1]) : 1, false); yield return null; break;
                    case "lair": _run.EnterLair(); yield return null; break;
                    case "stage": while (_run.Stage < int.Parse(a[1])) { _run.DevJumpToStage2(); yield return null; yield return null; } break;
                    case "grow": for (int i = 0, n = a.Length > 1 ? int.Parse(a[1]) : 1; i < n; i++) { _run.DevGrowTier(); for (int k = 0; k < 6; k++) yield return null; } break;
                    case "mutate": foreach (var id in a[1].Split(',')) { var parts = id.Split(':'); for (int k = 0; k < (parts.Length > 1 ? int.Parse(parts[1]) : 1); k++) { _run.Player.Genome.GrantEvolution(); _run.Player.Genome.Apply(parts[0]); } } _run.Player.Mutated(); break;
                    case "boss": _run.DevBastion(); break;
                    case "boss1": typeof(RunController).GetMethod("SpawnBoss", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_run, null); break;
                    case "heal": _run.Player.Heal(1); break;
                    case "power": for (int i = 0, n = a.Length > 1 ? int.Parse(a[1]) : 1; i < n; i++) _run.Player.Genome.GrantEvolution(); _run.EvolveNow(); yield return null; break;   // opens the Evolve cards
                    case "at": _run.Player.PlaceAt(new Vector3(F(a[1]), 0, F(a[2]))); _rig.SnapToTarget(); break;
                    case "zone": Zone(a); break;
                    case "wait": stop = Time.frameCount + Mathf.CeilToInt(F(a[1]) * _fps); while (Time.frameCount < stop) yield return null; break;
                    case "speed": _speed = F(a[1]); Time.timeScale = _speed; break;
                    case "cam": if (a[1] == "off") { _cam = null; _camAt = null; _rig.Cinematic(_run.Player.transform.position, 20, 0); } else { _cam = (F(a[1]), F(a[2]), F(a[3])); _camAt = a.Length > 6 ? new Vector3(F(a[4]), F(a[5]), F(a[6])) : (Vector3?)null; } break;
                    case "gallery": Gallery(a[1].Split(','), a.Length > 2 ? int.Parse(a[2]) : 6, a.Length > 3 ? F(a[3]) : 200); break;
                    case "say": _log.Add(line.Substring(4)); break;
                    case "where": Where(); break;
                    case "dev": _run.UI.SetDevHint(a[1] == "on" ? "DEV" : ""); break;   // off for store pictures
                    case "until":
                    {
                        // until <state> <most seconds> [report every so many seconds]: play on until the run gets there
                        int end = Time.frameCount + Mathf.CeilToInt(F(a[2]) * _fps), every = Mathf.CeilToInt((a.Length > 3 ? F(a[3]) : 1e4f) * _fps), next = Time.frameCount + every;
                        while (Time.frameCount < end && _run.State.ToString() != a[1]) { if (Time.frameCount >= next) { next += every; Where(); } yield return null; }
                        Where(); break;
                    }
                    case "perf": _log.Add($"cpu+render {_cpu / Math.Max(1, _cpuN):0.0} ms/frame over {_cpuN}; draws {_draws.LastValue} setpass {_pass.LastValue} tris {_tris.LastValue}"); _cpu = 0; _cpuN = 0; break;
                    case "cost": Cost(a.Length > 1 ? int.Parse(a[1]) : 14); break;
                    case "call":
                    {
                        // call Type Method [args...]  (strings, numbers and booleans)
                        Component target = null; foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (mb.GetType().Name == a[1]) { target = mb; break; }
                        if (target == null) { _log.Add("no " + a[1]); break; }
                        MethodInfo mi = null; int n = a.Length - 3; foreach (var m in target.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) if (m.Name == a[2] && m.GetParameters().Length >= n && (mi == null || m.GetParameters().Length < mi.GetParameters().Length)) mi = m;
                        if (mi == null) { _log.Add("no method " + a[2]); break; }
                        var ps = mi.GetParameters(); var args = new object[ps.Length];
                        for (int i = 0; i < ps.Length; i++) args[i] = i < n && ps[i].ParameterType.IsEnum ? Enum.Parse(ps[i].ParameterType, a[3 + i]) : i < n ? Convert.ChangeType(a[3 + i].Replace('_', ' '), ps[i].ParameterType, CultureInfo.InvariantCulture) : ps[i].HasDefaultValue ? ps[i].DefaultValue : ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null;
                        var ret = mi.Invoke(target, args); if (ret != null) _log.Add(a[2] + " -> " + ret);
                        break;
                    }
                    case "click":
                    {
                        // click PLAY   /   click ui_close     (the first visible button with that word or picture on it)
                        string want = line.Substring(6).Trim(); UnityEngine.UIElements.Button hit = null;
                        foreach (var d in UnityEngine.Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) hit ??= Find(d.rootVisualElement, want);
                        if (hit == null) { _log.Add("no button " + want); break; }
                        using (var e = UnityEngine.UIElements.NavigationSubmitEvent.GetPooled()) { e.target = hit; hit.SendEvent(e); } break;
                    }
                    case "skin": _run.Player.Body.ApplySkin(Skins.Get(a[1])); break;
                    case "hat": _run.Player.Body.SetHat(a[1] == "off" ? null : "hat_" + a[1]); break;
                    case "wardrobe": { var s = _run.Services.Save; foreach (var h in Hats.All) if (!s.hats.Contains(h.Id)) s.hats.Add(h.Id); foreach (var k in Skins.All) if (!s.skins.Contains(k.Id)) s.skins.Add(k.Id); break; }   // every hat and skin, for pictures
                    case "mood":
                    {
                        // mood Field value ...   (numbers, RRGGBB colours, or x,y,z)
                        object m = Look.I.Now;
                        for (int i = 1; i + 1 < a.Length; i += 2)
                        {
                            var f = typeof(Mood).GetField(a[i]); if (f == null) { _log.Add("no mood " + a[i]); continue; }
                            if (f.FieldType == typeof(float)) f.SetValue(m, F(a[i + 1]));
                            else if (f.FieldType == typeof(Color)) { ColorUtility.TryParseHtmlString("#" + a[i + 1], out var col); f.SetValue(m, col); }
                            else { var v = a[i + 1].Split(','); f.SetValue(m, new Vector3(F(v[0]), F(v[1]), F(v[2]))); }
                        }
                        Look.I.Set((Mood)m, 0); break;
                    }
                    case "mat":
                    {
                        // mat name-part _Prop value     (every live material whose name contains the text)
                        int hits = 0;
                        foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                        {
                            if (!m.name.Contains(a[1]) || !m.HasProperty(a[2])) continue; hits++;
                            if (a[3].Length == 6 && ColorUtility.TryParseHtmlString("#" + a[3], out var col)) m.SetColor(a[2], col); else m.SetFloat(a[2], F(a[3]));
                        }
                        _log.Add($"{a[1]} {a[2]} = {a[3]} on {hits}"); break;
                    }
                    case "rig": _log.Add($"cam {_rig.Cam.transform.position} focus {_rig.Focus} dist {_rig.Distance:0.0}"); break;
                    case "save": { var f = typeof(SaveData).GetField(a[1]); f.SetValue(_run.Services.Save, Convert.ChangeType(a[2], f.FieldType, CultureInfo.InvariantCulture)); break; }
                    case "shot": case "snap":
                    {
                        yield return null;
                        var t = Capture(); if (a[0] == "shot") Write(t, a[1]);
                        _snaps.Add(t); _snapNames.Add(a.Length > 1 ? a[1] : ""); break;
                    }
                    case "sheet": Sheet(a[1], a.Length > 2 ? int.Parse(a[2]) : 2, a.Length > 3 ? int.Parse(a[3]) : 800); break;
                    default: _log.Add("unknown: " + line); break;
                }
                yield return null;
            }
        }

        /// <summary>"zone Park 0 -23": into the first district with that word in its name (underscores are spaces), this far from its middle. Default: the street in front of it.</summary>
        static void Zone(string[] a)
        {
            var world = _run.Stage == 1 ? (WorldBase)_run.Arena : _run.Town; string want = a[1].Replace('_', ' '); float step = _run.Stage == 1 ? 8 : 46; Vector2 sum = default; int n = 0; Vector2? hit = null;
            for (int r = 0; r <= 3 && hit == null; r++)
                for (int i = -r; i <= r; i++) for (int j = -r; j <= r; j++)
                    if (hit == null && Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) == r && world.ZoneAt(new Vector3(i * step, 0, j * step)).Name.IndexOf(want, StringComparison.OrdinalIgnoreCase) >= 0) { hit = new Vector2(i * step, j * step); break; }
            if (_run.Stage == 1) { for (int i = -9; i <= 9; i++) for (int j = -9; j <= 9; j++) if (world.ZoneAt(new Vector3(i * step, 0, j * step)).Name.IndexOf(want, StringComparison.OrdinalIgnoreCase) >= 0) { sum += new Vector2(i, j) * step; n++; } if (n > 0) hit = sum / n; }
            if (hit == null) { _log.Add("no such zone: " + want); return; }
            float dx = a.Length > 2 ? F(a[2]) : 0, dz = a.Length > 3 ? F(a[3]) : _run.Stage == 1 ? 0 : -23; _run.Player.PlaceAt(new Vector3(hit.Value.x + dx, 0, hit.Value.y + dz)); _rig.SnapToTarget(); _log.Add($"zone {want}: {hit.Value}");
        }

        static Texture2D Capture()
        {
            _rig.Cam.Render();
            if (_ui && _doc != null)
            {
                try
                {
                    if (_repaintPanels != null) _repaintPanels.Invoke(null, _repaintPanels.GetParameters().Length == 0 ? null : new object[] { true });
                    _renderPanels?.Invoke(null, null);
                }
                catch (Exception e) { _log.Add("ui render: " + (e.InnerException ?? e).Message); }
            }
            var old = RenderTexture.active; RenderTexture.active = _rt;
            var t = new Texture2D(_w, _h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, _w, _h), 0, 0); t.Apply(false); RenderTexture.active = old;
            return t;
        }

        static void Write(Texture2D t, string name) => File.WriteAllBytes(Dir + "/" + name + ".jpg", t.EncodeToJPG(90));

        static void Sheet(string name, int cols, int w)
        {
            if (_snaps.Count == 0) return;
            int n = _snaps.Count, rows = (n + cols - 1) / cols, h = Mathf.RoundToInt(w * (float)_snaps[0].height / _snaps[0].width);
            var rt = new RenderTexture(cols * w, rows * h, 0, GraphicsFormat.R8G8B8A8_SRGB); var old = RenderTexture.active; RenderTexture.active = rt; GL.Clear(true, true, Color.black);
            GL.PushMatrix(); GL.LoadPixelMatrix(0, rt.width, rt.height, 0);
            for (int i = 0; i < n; i++) { _snaps[i].filterMode = FilterMode.Bilinear; Graphics.DrawTexture(new Rect(i % cols * w + 1, i / cols * h + 1, w - 2, h - 2), _snaps[i]); }
            GL.PopMatrix();
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(false); RenderTexture.active = old;
            Write(t, name); UnityEngine.Object.Destroy(t); rt.Release();
            foreach (var s in _snaps) UnityEngine.Object.Destroy(s); _snaps.Clear(); _snapNames.Clear();
        }

        static UnityEngine.UIElements.Button Find(UnityEngine.UIElements.VisualElement v, string want)
        {
            if (v.resolvedStyle.display == UnityEngine.UIElements.DisplayStyle.None) return null;
            if (v is UnityEngine.UIElements.Button b && Words(b).IndexOf(want, StringComparison.OrdinalIgnoreCase) >= 0) return b;
            foreach (var c in v.Children()) { var hit = Find(c, want); if (hit != null) return hit; }
            return null;
        }

        static string Words(UnityEngine.UIElements.VisualElement v)
        {
            string s = v is Big g ? g.Say : v is UnityEngine.UIElements.TextElement t ? t.text : ""; var p = v.resolvedStyle.backgroundImage.sprite; if (p != null) s += " " + p.name;
            foreach (var c in v.Children()) s += " " + Words(c); return s;
        }

        /// <summary>How far from the middle of the picture the creature has been since the last look: parts of the picture, left to right and bottom to top.</summary>
        static Rect _been; static bool _seen;
        static void Follow()
        {
            if (_run == null || _rig == null || _run.State != RunState.Playing || _rig.FrameAlso.HasValue || (_rig.Framed && _run.RunTime > 2)) return;
            Vector2 v = _rig.Cam.WorldToViewportPoint(_run.Player.transform.position); if (!_seen) { _been = new Rect(v, Vector2.zero); _seen = true; return; }
            _been.min = Vector2.Min(_been.min, v); _been.max = Vector2.Max(_been.max, v);
        }

        /// <summary>How the run is going, in one line.</summary>
        static void Where()
        {
            if (_seen) _log.Add($"in the picture: {_been.xMin:0.00} to {_been.xMax:0.00} across, {_been.yMin:0.00} to {_been.yMax:0.00} up"); _seen = false;
            var p = _run.Player; var g = p.Genome; var b = _run.ActiveBoss;
            _log.Add($"t {_run.RunTime:0} stage {_run.Stage} {_run.State} biomass {g.BiomassTotal:0} ({100 * GrowthPace.Progress(_run.Stage, g.BiomassTotal):0}% of the way) r {p.Radius:0.00} appetite {p.Pace.Appetite(_run.Stage):0.0} powers {g.Evolutions}+{g.PendingEvolutions} eaten {p.Kills} chain {Feel.I.Meter.Combo}/{Feel.I.Meter.Best} feasts {Feel.I.Meter.Feasts} hp {p.Health:0}/{p.MaxHealth:0} hits {p.Hits} for {p.Hurts:0} armour {100 * p.Genome.Current.Armor:0}% stars {_run.Military.Stars}{(b.Active ? $" BOSS {b.Hp:0}/{b.MaxHp:0}" : "")} pos {p.transform.position} live {_run.Eco.Live.Count}");
        }

        /// <summary>What the picture is made of: triangles inside the camera's view by mesh, dearest first (and how many of them are drawn again for shadows).</summary>
        static void Cost(int rows)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(_rig.Cam); var sum = new Dictionary<string, (int n, long tris, long shadow)>(); long all = 0, dark = 0;
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!r.enabled || !GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue; var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) continue;
                long t = 0; for (int s = 0; s < f.sharedMesh.subMeshCount; s++) t += (long)f.sharedMesh.GetIndexCount(s) / 3; long d = r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off ? 0 : t;
                sum.TryGetValue(f.sharedMesh.name, out var o); sum[f.sharedMesh.name] = (o.n + 1, o.tris + t, o.shadow + d); all += t; dark += d;
            }
            var list = new List<KeyValuePair<string, (int n, long tris, long shadow)>>(sum); list.Sort((x, y) => y.Value.tris.CompareTo(x.Value.tris));
            _log.Add($"in view {all:N0} triangles, {dark:N0} of them with shadows:"); for (int i = 0; i < Mathf.Min(rows, list.Count); i++) _log.Add($"   {list[i].Key} x{list[i].Value.n}: {list[i].Value.tris:N0} (shadow {list[i].Value.shadow:N0})");
        }

        /// <summary>Lays models out on a floor far from the world, lit exactly like the game.</summary>
        static void Gallery(string[] names, int cols, float yaw)
        {
            var old = GameObject.Find("Gallery"); if (old != null) UnityEngine.Object.Destroy(old);
            var root = new GameObject("Gallery").transform; root.position = new Vector3(3000, 0, 0);
            string[] hue = { "FF6A5A", "FFC53A", "7ACB52", "4AB8FF", "A06AFF", "FF7AC8" };
            for (int i = 0; i < names.Length; i++)
            {
                ColorUtility.TryParseHtmlString("#" + hue[i % hue.Length], out var ca); ColorUtility.TryParseHtmlString("#" + hue[(i + 2) % hue.Length], out var cb);
                var p = new LifePart(root, names[i], ca, cb, names[i].Contains("kelp") || names[i].Contains("weed") || names[i].Contains("grass") ? Mats.Plant(0.05f) : null);
                var b = p.F.sharedMesh.bounds; float s = 1.6f / Mathf.Max(b.size.x, b.size.y, b.size.z);
                p.T.localScale = Vector3.one * s; p.T.localEulerAngles = new Vector3(0, yaw, 0); p.T.localPosition = new Vector3((i % cols - (cols - 1) * 0.5f) * 2f, -b.min.y * s, -(i / cols) * 2f);
            }
            var floor = GameObject.CreatePrimitive(PrimitiveType.Quad); floor.transform.SetParent(root, false); floor.transform.localEulerAngles = new Vector3(90, 0, 0); floor.transform.localScale = Vector3.one * 60; floor.GetComponent<MeshRenderer>().sharedMaterial = Mats.Ground("gallery", 1);
            int rows = (names.Length + cols - 1) / cols;
            _cam = (0, 40, Mathf.Max(cols * 2f * 0.62f, rows * 2.4f) * 1.25f + 1); _camAt = root.position + new Vector3(0, 0.5f, -(rows - 1));
            var m = Look.I.Now; m.FogA = 0; m.EdgeA = 0; Look.I.Set(m, 0);   // out here everything would drown in the haze at the edge of the world
        }
    }
}
