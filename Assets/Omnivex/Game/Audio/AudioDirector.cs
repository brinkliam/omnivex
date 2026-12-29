using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// The band and the sound effects. Every world has its own song in two takes that play in step: the tune, and a drum-and-bass
    /// take that swells when you are hunted, on a long bite chain, or feasting. Bosses have their own song. Bites are tuned to
    /// whatever song is playing, so a chain of them climbs its scale.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public float MusicVolume = 0.7f, SfxVolume = 0.9f;
        /// <summary>0 calm, 1 hunted, 2 boss.</summary>
        public float Intensity;
        /// <summary>How hot the bite chain is (0-1): brings in the drums.</summary>
        public float Heat;
        public bool Feast, Menu = true;

        // ---------------------------------------------------------------- songs

        /// <summary>Loop length in seconds, the key the bites are tuned to (semitones from C), minor or major.</summary>
        readonly struct Song
        {
            public readonly double Len; public readonly int Root; public readonly bool Minor;
            public Song(double bpm, int root, bool minor) { Len = 64 * 60.0 / bpm; Root = root; Minor = minor; }
        }
        static readonly Dictionary<string, Song> Songs = new Dictionary<string, Song>
        {
            { "pond", new Song(112, -7, false) }, { "reef", new Song(108, 2, false) }, { "town", new Song(126, 0, true) }, { "city", new Song(118, -3, true) },
            { "planet", new Song(124, 2, false) }, { "space", new Song(100, -9, false) }, { "boss", new Song(150, 2, true) },
        };

        /// <summary>
        /// One looping piece of audio, possibly in two takes. The files carry a short baked crossfade tail (tools/audio/loops.py), and the next
        /// lap is scheduled on a second pair of sources, so loops are seamless even where the compressed format pads the ends.
        /// </summary>
        sealed class Deck
        {
            public string Id; public double Len, Next; public int Turn; public float Vol, Drive; public bool Ready;
            public readonly AudioSource[] A = new AudioSource[2], B = new AudioSource[2];
            public AudioClip Ca, Cb; public ResourceRequest Ra, Rb;
            public void Drop()
            {
                for (int i = 0; i < 2; i++) { A[i].Stop(); A[i].clip = null; if (B[i] != null) { B[i].Stop(); B[i].clip = null; } }
                if (Ca != null) Resources.UnloadAsset(Ca); if (Cb != null) Resources.UnloadAsset(Cb);
                Ca = Cb = null; Ra = Rb = null; Id = null; Ready = false; Vol = 0;
            }
        }

        /// <summary>Two decks and a crossfade: what is playing, and what it takes over from.</summary>
        sealed class Channel
        {
            public Deck Now, Old; public float Fade = 1.5f;
            public Channel(GameObject on, bool two)
            {
                Deck Make() { var d = new Deck(); for (int i = 0; i < 2; i++) { d.A[i] = Source(on); if (two) d.B[i] = Source(on); } return d; }
                Now = Make(); Old = Make();
            }
            public void Want(string folder, string id, double len, bool two)
            {
                if (Now.Id == id) return;
                if (Now.Id != null)
                {
                    if (!Now.Ready && Old.Id != null) Now.Drop();   // the last request never got to play: forget it, the older song keeps going until this one is ready
                    else { if (Old.Id != null) Old.Drop(); (Now, Old) = (Old, Now); }
                }
                if (id == null) return;
                Now.Id = id; Now.Len = len; Now.Vol = 0; Now.Turn = 0; Now.Ready = false;
                Now.Ra = Resources.LoadAsync<AudioClip>(folder + id + (two && id != "boss" ? "_a" : "")); Now.Rb = two && id != "boss" ? Resources.LoadAsync<AudioClip>(folder + id + "_b") : null;
            }
            public void Tick(float dt, float volA, float volB)
            {
                Step(Now, dt, 1, volA, volB); if (Old.Id != null) { Step(Old, dt, Now.Ready || Now.Id == null ? 0 : 1, volA, volB); if (Old.Vol <= 0 && (Now.Ready || Now.Id == null)) Old.Drop(); }
            }
            void Step(Deck d, float dt, float target, float volA, float volB)
            {
                if (d.Id == null) return; double t = AudioSettings.dspTime;
                if (!d.Ready)
                {
                    if (d.Ra == null || !d.Ra.isDone || (d.Rb != null && !d.Rb.isDone)) return;
                    if (d.Ca == null) { d.Ca = d.Ra.asset as AudioClip; d.Cb = d.Rb?.asset as AudioClip; if (d.Ca == null) { d.Id = null; return; } d.Ca.LoadAudioData(); if (d.Cb != null) d.Cb.LoadAudioData(); }
                    if (d.Ca.loadState != AudioDataLoadState.Loaded || (d.Cb != null && d.Cb.loadState != AudioDataLoadState.Loaded)) return;
                    d.Ready = true; d.Next = t + 0.12;
                }
                if (d.Next > t + d.Len + 3) Again(d);   // the clock has started over
                if (t > d.Next - 1.5)
                {
                    if (d.Next < t) d.Next = t + 0.06;   // the app slept through the hand-over
                    Lap(d.A[d.Turn], d.Ca, d.Next); if (d.Cb != null) Lap(d.B[d.Turn], d.Cb, d.Next);
                    d.Turn ^= 1; d.Next += d.Len;
                }
                d.Vol = Mathf.MoveTowards(d.Vol, target, dt / Fade); float v = Mathf.Sin(d.Vol * Mathf.PI * 0.5f);
                for (int i = 0; i < 2; i++) { d.A[i].volume = v * volA; if (d.B[i] != null) d.B[i].volume = v * volB; }
            }
            static void Lap(AudioSource s, AudioClip c, double at) { s.Stop(); s.clip = c; s.PlayScheduled(at); }

            /// <summary>Earphones in or out: the phone has stopped everything that played, and its sound clock may have started over.</summary>
            public void Again() { Again(Now); Again(Old); }
            static void Again(Deck d) { if (!d.Ready) return; for (int i = 0; i < 2; i++) { d.A[i].Stop(); if (d.B[i] != null) d.B[i].Stop(); } d.Next = 0; }
        }

        static AudioSource Source(GameObject on) { var s = on.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = false; s.spatialBlend = 0; s.volume = 0; s.priority = 0; return s; }

        Channel _music, _amb;
        string _world = "pond", _song = "pond"; float _drive, _muffle = 1;

        /// <summary>Which world we are in: its song and its background sounds.</summary>
        public void SetWorld(int stage, bool fish)
        {
            _world = stage switch { 2 => "town", 3 => "city", 4 => "planet", 5 => "space", _ => fish ? "reef" : "pond" };
            _amb?.Want("Music/", "amb_" + (_world == "reef" ? "pond" : _world), 10, false);
        }

        // ---------------------------------------------------------------- sound effects

        sealed class Sound { public AudioClip[] Takes; public float Vol = 1, Gap = 0.03f, Next; public int Last; }
        readonly Dictionary<string, Sound> _lib = new Dictionary<string, Sound>();
        readonly List<AudioSource> _pool = new List<AudioSource>();
        int _voice;
        float _crowd, _crowdAt;
        Camera _cam;

        /// <summary>Loudness by ear, and how soon the same sound may repeat (a street full of car horns is one car horn).</summary>
        static readonly Dictionary<string, (float vol, float gap)> Mix = new Dictionary<string, (float, float)>
        {
            { "gun", (0.6f, 0.06f) }, { "clank", (0.75f, 0.06f) }, { "pop", (0.8f, 0.02f) }, { "morsel", (0.55f, 0.045f) }, { "slam", (0.95f, 0.1f) }, { "boom", (1f, 0.12f) },
            { "eek", (0.42f, 0.16f) }, { "honk", (0.5f, 0.2f) }, { "hurt", (0.9f, 0.1f) }, { "crack", (0.75f, 0.08f) }, { "tap", (0.7f, 0.03f) }, { "gulp", (0.85f, 0.05f) }, { "crunch", (0.75f, 0.06f) },
            { "zap", (0.7f, 0.06f) }, { "spit", (0.6f, 0.06f) }, { "bite", (0.85f, 0.06f) }, { "clang", (0.8f, 0.08f) }, { "missile", (0.6f, 0.08f) }, { "coin", (0.7f, 0.04f) }, { "star", (0.8f, 0.05f) },
            { "bleep", (0.35f, 0.2f) }, { "toot", (0.4f, 0.5f) }, { "moo", (0.5f, 0.3f) }, { "baa", (0.45f, 0.3f) }, { "oink", (0.5f, 0.3f) }, { "cluck", (0.5f, 0.2f) }, { "bark", (0.5f, 0.2f) }, { "whale", (0.5f, 1f) },
            { "feast_off", (0.5f, 0.1f) }, { "error", (0.55f, 0.1f) }, { "swish", (0.55f, 0.05f) }, { "leaf", (0.7f, 0.05f) }, { "squeak", (0.55f, 0.12f) },
        };
        static readonly Dictionary<string, string> OldNames = new Dictionary<string, string> { { "squelch", "morsel" }, { "click", "tap" }, { "select", "pick" }, { "reward", "buy" }, { "hover", "" } };

        public void Init()
        {
            var takes = new SortedDictionary<string, List<AudioClip>>();
            foreach (var c in Resources.LoadAll<AudioClip>("Sfx"))
            {
                string n = c.name; int u = n.LastIndexOf('_'); if (u > 0 && u == n.Length - 2 && n[u + 1] >= '0' && n[u + 1] <= '9' && !n.StartsWith("roar")) n = n.Substring(0, u);
                if (!takes.TryGetValue(n, out var l)) takes[n] = l = new List<AudioClip>(); l.Add(c);
            }
            foreach (var kv in takes) { var s = new Sound { Takes = kv.Value.ToArray(), Last = -1 }; if (Mix.TryGetValue(kv.Key, out var m)) { s.Vol = m.vol; s.Gap = m.gap; } _lib[kv.Key] = s; }
            for (int i = 0; i < 20; i++) { var s = Source(gameObject); s.priority = 128; _pool.Add(s); }
            _music = new Channel(gameObject, true); _amb = new Channel(gameObject, false) { Fade = 2.2f };
            SetWorld(1, false);
            AudioSettings.OnAudioConfigurationChanged += SpeakerChanged; Debug.Log($"[OMX] Sound: {AudioSettings.outputSampleRate} Hz, steps of {AudioSettings.GetConfiguration().dspBufferSize}");
        }

        void OnDestroy() => AudioSettings.OnAudioConfigurationChanged -= SpeakerChanged;
        void SpeakerChanged(bool device) { _music?.Again(); _amb?.Again(); }

        AudioSource Voice()
        {
            for (int i = 0; i < _pool.Count; i++) { var s = _pool[(_voice + i) % _pool.Count]; if (!s.isPlaying) { _voice = (_voice + i + 1) % _pool.Count; return s; } }
            _voice = (_voice + 1) % _pool.Count; return _pool[_voice];
        }

        public bool Has(string id) => _lib.ContainsKey(id);

        void Emit(string id, float vol, float pitch, float pan)
        {
            if (OldNames.TryGetValue(id, out var now)) id = now;
            if (SfxVolume <= 0.001f || vol <= 0.01f || !_lib.TryGetValue(id, out var snd)) return;
            float t = Time.unscaledTime; if (t < snd.Next) return; snd.Next = t + snd.Gap;
            int k = snd.Takes.Length == 1 ? 0 : Random.Range(0, snd.Takes.Length); if (k == snd.Last && snd.Takes.Length > 1) k = (k + 1) % snd.Takes.Length; snd.Last = k;
            // twenty sounds at once add up to more than a loudspeaker can play: when it is already loud, the next one steps back a little
            _crowd *= Mathf.Exp((_crowdAt - t) * 7); _crowdAt = t; float loud = Mathf.Clamp01(vol * snd.Vol), room = 1 / Mathf.Sqrt(1 + _crowd * 0.6f); _crowd += loud * loud;
            var s = Voice(); s.pitch = Mathf.Clamp(pitch, 0.3f, 3f); s.volume = loud * room * SfxVolume; s.panStereo = pan; s.clip = snd.Takes[k]; s.Play();
        }

        public void Play(string id, float vol = 1, float pitch = 1) => Emit(id, vol, pitch, 0);

        /// <summary>Somewhere in the world: quieter toward the edges of the screen, silent well beyond them, panned left or right.</summary>
        public void At(string id, Vector3 pos, float vol = 1) => At(id, pos, vol, Random.Range(0.94f, 1.06f));
        public void At(string id, Vector3 pos, float vol, float pitch)
        {
            if (_cam == null) _cam = Camera.main; if (_cam == null) { Emit(id, vol, pitch, 0); return; }
            var v = _cam.WorldToViewportPoint(pos); if (v.z < 0) return;
            float dx = (v.x - 0.5f) * 2, dy = (v.y - 0.5f) * 2, off = Mathf.Sqrt(dx * dx + dy * dy);
            Emit(id, vol * Mathf.Clamp01(1.75f - off * 0.62f), pitch, Mathf.Clamp(dx * 0.6f, -0.7f, 0.7f));
        }

        static readonly int[] Major = { 0, 2, 4, 7, 9 }, MinorScale = { 0, 3, 5, 7, 10 };
        /// <summary>The next note of the bite melody in the key of the song that is playing.</summary>
        public float Note(int step)
        {
            var s = Songs[_song]; if (step > 7) step = 3 + (step - 3) % 5; var sc = s.Minor ? MinorScale : Major;
            return Mathf.Pow(2, (s.Root + sc[step % 5] + 12 * (step / 5)) / 12f);
        }

        /// <summary>One bite: a tuned pop, with a gulp under big mouthfuls and a crunch for hard ones.</summary>
        public void Bite(float ratio, bool small, int chain, bool hard)
        {
            ratio = Mathf.Clamp01(ratio);
            if (small) { Emit("morsel", 0.55f, Note(Mathf.Min(7, chain % 8)) * 0.8f, 0); return; }
            Emit("pop", 0.55f + ratio * 0.35f, Note(Mathf.Max(0, chain - 1)), 0);
            if (ratio > 0.45f) Emit("gulp", 0.35f + ratio * 0.55f, 1.35f - ratio * 0.55f, 0);
            if (hard) Emit("crunch", 0.45f + ratio * 0.4f, 1.2f - ratio * 0.35f, 0);
        }

        /// <summary>Biting into something far too big to swallow (bosses, buildings).</summary>
        public void Gulp(float ratio, bool light) { if (light) Emit("crunch", 0.35f + ratio * 0.3f, Random.Range(0.9f, 1.15f), 0); else { Emit("bite", 0.6f + ratio * 0.4f, Random.Range(0.92f, 1.08f), 0); Emit("gulp", 0.5f, 0.85f, 0); } }

        // ---------------------------------------------------------------- every frame

        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime); if (_music == null) return;
            string song = Intensity > 1.25f ? "boss" : _world;
            if (song != _music.Now.Id) { _music.Fade = song == "boss" ? 0.7f : 1.8f; _music.Want("Music/", song, Songs[song].Len, true); }
            if (_music.Now.Ready) _song = song;
            _muffle = Mathf.MoveTowards(_muffle, Time.timeScale == 0 ? 0.5f : 1f, dt * 1.6f);
            float want = Menu ? 0f : Feast ? 1f : Mathf.Clamp01(0.42f + 0.58f * Mathf.Max(Mathf.Clamp01(Intensity), Heat));
            _drive = Mathf.MoveTowards(_drive, want, dt * (want > _drive ? 1.1f : 0.35f));
            float m = MusicVolume * _muffle; _music.Tick(dt, m * 0.62f, m * 0.62f * _drive);
            _amb.Tick(dt, SfxVolume * _muffle * (Menu ? 0.30f : 0.42f), 0);
        }
    }
}
