using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// STAGE 5 - THE HUNGERING DARK. Nothing here was built by anyone: planets, moons, suns, galaxies, black holes, comets
    /// and star dust in front of a painted nebula. Three layers at different depths slide past each other as you move.
    /// </summary>
    public sealed partial class Town
    {
        RenderTexture _nebula; Material _sky;
        readonly List<Vector2> _spots = new List<Vector2>();
        static readonly int IdShift = Shader.PropertyToID("_Shift"), IdMain = Shader.PropertyToID("_MainTex");

        void BuildSpace()
        {
            foreach (var kv in _blocks)
            {
                var o = V(kv.Key.Item1, kv.Key.Item2) * Pitch;
                switch (kv.Value)
                {
                    case BlockType.Suburb: KuiperDrift(o); break;
                    case BlockType.Midtown: ShatteredBelt(o); break;
                    case BlockType.Downtown: WorldField(o); break;
                    case BlockType.Plaza: Corona(o); break;
                    case BlockType.Park: NebulaShroud(o); break;
                    case BlockType.Industrial: SpiralReach(o); break;
                    default: DevourersWell(o); break;
                }
            }
            Sky(); StarDust(); BeltAtTheEdge();
            Debug.Log("[OMX] Space: " + Buildings.Count + " things to eat");
        }

        // ---------------------------------------------------------------- the bodies

        static readonly string[] Small = { "pl_moon", "pl_ice", "pl_mars", "pl_lava" }, Lush = { "pl_earth", "pl_ocean", "pl_pink", "pl_toxic", "pl_candy" }, Giants = { "pl_gas", "pl_blue", "pl_candy" }, Spirals = { "galaxy_a", "galaxy_b", "galaxy_c" };
        static readonly uint[] SunPaint = { 0xFFC83A, 0xFF9A3A, 0x8AD8FF, 0xFFE88A }, RingPaint = { 0xFFD8A0, 0x9AE8FF, 0xFFA8E0, 0xC8B0FF };

        /// <summary>A free spot in a district for something this big.</summary>
        Vector2 Room(Vector2 o, float r, float reach = 18)
        {
            var best = o; float far = -1e9f;
            for (int k = 0; k < 40; k++)
            {
                var c = o + V(_rng.Range(-reach, reach), _rng.Range(-reach, reach)); float d = Bound - 3 - c.magnitude - r;
                foreach (var b in _solid) { float gap = (b.C - c).magnitude - b.H * 0.5f - r - 0.8f; if (gap < d) d = gap; }
                if (d > 1.2f) return c;
                if (d > far) { far = d; best = c; }
            }
            return best;
        }

        Building Orb(string kind, string model, Vector2 c, float r, float req, float value, Dna dna, uint a = 0xFFFFFF) => AddOrb(kind, model, c, r, a, 0xFFFFFF, req, value, dna, _rng.Range(5f, 16f) * (_rng.Chance(0.8f) ? 1 : -1));

        void Girdle(Building b)
        {
            b.Ring = new LifePart(b.T, "pl_ring", Palette.Hex(Pick(RingPaint)), Color.white); b.Ring.T.localRotation = Quaternion.Euler(_rng.Range(-14f, 14f), 0, _rng.Range(-14f, 14f)); b.Ring.T.localScale = Vector3.one * _rng.Range(0.96f, 1.1f);
        }

        /// <summary>Small worlds circling a big one. They keep going round, so there is always something to snap at.</summary>
        void Moons(Building host, int n, float r0)
        {
            for (int k = 0; k < n; k++)
            {
                float r = _rng.Range(0.6f, 1.15f), a = _rng.Range(0f, 6.28f), R = r0 + k * 2.6f; var m = Orb("moon", Pick(Small), host.C + V(Mathf.Cos(a), Mathf.Sin(a)) * R, r, 1.2f, 6, Dna.Mineral);
                m.Host = host; m.OrbitR = R; m.OrbitA = a; m.OrbitW = (0.55f - k * 0.09f) * (_rng.Chance(0.85f) ? 1 : -1);
            }
        }

        void KuiperDrift(Vector2 o)
        {
            var p = Orb("ringed planet", Pick(new[] { "pl_gas", "pl_ice", "pl_mars", "pl_blue" }), Room(o, 6.5f, 11), 4.6f, 2.4f, 150, Dna.Mineral); Girdle(p);
            for (int k = 0; k < 6; k++) { float r = _rng.Range(1.2f, 2.6f); Orb("ice world", _rng.Chance(0.6f) ? "pl_ice" : "pl_moon", Room(o, r), r, 1.4f, 7, Dna.Mineral); }
        }

        void ShatteredBelt(Vector2 o)
        {
            for (int k = 0; k < 7; k++) { float r = _rng.Range(1f, 3.0f); Orb("dwarf planet", Pick(Small), Room(o, r), r, 1.3f, 8, Dna.Mineral); }
            for (int k = 0; k < 6; k++) { float r = _rng.Range(0.7f, 1.4f); Orb("asteroid", _rng.Chance(0.5f) ? "asteroid_a" : "asteroid_b", Room(o, r, 21), r, 1.1f, 5, Dna.Mineral); }
        }

        void WorldField(Vector2 o)
        {
            for (int k = 0; k < 2; k++)
            {
                float r = _rng.Range(5.6f, 7.4f); var c = o + V(k == 0 ? -10.5f : 10.5f, k == 0 ? -9.5f : 9.5f); bool big = _rng.Chance(0.35f);
                var p = Orb(big ? "gas giant" : "planet", big ? Pick(Giants) : Pick(Lush), c, r, 3.6f, 260, big ? Dna.Volt : Dna.Mineral); if (_rng.Chance(big ? 0.8f : 0.2f)) Girdle(p); else Moons(p, _rng.Range(1, 3), r + 2.2f);
            }
            for (int k = 0; k < 5; k++) Seedling(o);
        }

        void Seedling(Vector2 o) { float r = _rng.Range(0.6f, 1.15f); var s = Orb("newborn star", "starseed", Room(o, r, 21), r, 0.6f, 8, Dna.Void, Pick(new uint[] { 0xFFE05A, 0xFF9AE0, 0x7AF0FF, 0xB9FF7A })); s.Rot = Quaternion.Euler(_rng.Range(-10f, 10f), 0, 0); s.Turned = 0; s.Spin = 0.01f; }

        Building Sun(Vector2 c, float r, string kind, uint paint, float req, float value, Dna dna)
        {
            var s = AddOrb(kind, "star", c, r, paint, 0xFFFFFF, req, value, dna, 7); s.Lamp = Palette.Hex(paint); s.LampR = r * 4.5f; s.LampI = 1.7f;
            Halo(s, Palette.Hex(paint), 2.5f, 0.85f); return s;
        }

        /// <summary>A glow that always faces the camera, so suns and wells burn into the space around them.</summary>
        void Halo(Building b, Color c, float size, float strength)
        {
            var t = GlowDisc(b.T, c, size * 0.5f, strength); t.gameObject.AddComponent<FaceCamera>();
        }

        void Corona(Vector2 o)
        {
            var sun = Sun(o, 6.2f, "sun", 0xFFC83A, 2.8f, 240, Dna.Volt); Moons(sun, 5, 9.4f);
            for (int k = 0; k < 6; k++) Seedling(o);
        }

        Building Spiral(Vector2 c, float r)
        {
            string m = Pick(Spirals); var b = AddOrb("galaxy", m, c, r, 0xFFFFFF, 0xFFFFFF, 2.8f, 200, Dna.Void, 9, 2.1f); b.P.R.sharedMaterial = Mats.Glow(Palette.Hdr(Color.white, 1.7f), 3); b.P.R.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            b.Airy = true; b.Base.y = 0.7f; b.H = 2.4f; b.Rot = Quaternion.Euler(_rng.Range(-14f, 4f), 0, _rng.Range(-12f, 12f)); Halo(b, Palette.Hex(m == "galaxy_a" ? 0xFFB0E8u : m == "galaxy_b" ? 0x8AF0FFu : 0xFFC88Au), 0.62f, 1.1f); Pose(b); return b;
        }

        void SpiralReach(Vector2 o)
        {
            Spiral(o + V(-8.5f, 7.5f), 7.5f); var g = Orb("gas giant", Pick(Giants), o + V(9.5f, -8f), 6.4f, 3.2f, 320, Dna.Volt); Girdle(g);
            for (int k = 0; k < 4; k++) { float r = _rng.Range(0.9f, 1.8f); Orb("dwarf planet", Pick(Small), Room(o, r, 21), r, 1.3f, 8, Dna.Mineral); }
            if (_rng.Chance(0.5f)) Spiral(o + V(12, 13), 4.6f);
        }

        void NebulaShroud(Vector2 o)
        {
            for (int k = 0; k < 14; k++) Seedling(o);
            Sun(Room(o, 3.2f, 10), 3.0f, "blue star", 0x8AD8FF, 2.4f, 160, Dna.Volt); for (int k = 0; k < 3; k++) { float r = _rng.Range(0.9f, 1.6f); Orb("moon", Pick(Small), Room(o, r), r, 1.3f, 7, Dna.Mineral); }
        }

        /// <summary>The bosses' home: a black hole with the last few worlds circling the drain.</summary>
        void DevourersWell(Vector2 o)
        {
            var b = AddOrb("black hole", "bh_core", o, 4.4f, 0xFFFFFF, 0xFFFFFF, 3.4f, 360, Dna.Void, 40); b.Rot = Quaternion.Euler(-12, 0, 8); b.Ring = new LifePart(b.T, "blackhole_disc", Color.white, Color.white, Mats.Glow(Palette.Hdr(Color.white, 2.2f), 3), false); b.Ring.T.localScale = Vector3.one * 3.1f;
            Halo(b, Palette.Hex(0xFF7AB0), 2.0f, 0.5f); b.Lamp = Palette.Hex(0xFF8AC0); b.LampR = 20; b.LampI = 1.2f; Moons(b, 3, 9.8f);
            Orb("lava world", "pl_lava", o + V(-14, 12), 2.7f, 2.2f, 160, Dna.Volt); Orb("lost moon", "pl_moon", o + V(14.5f, 11), 2.6f, 2.2f, 160, Dna.Void);
        }

        // ---------------------------------------------------------------- the backdrop

        void Sky()
        {
            ClearSky(); _sky = Mats.Space(); PaintNebula();
            var m = new Mesh { name = "sky" }; m.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) }; m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.bounds = new Bounds(Vector3.zero, Vector3.one * 5000);
            var go = new GameObject("sky"); go.transform.SetParent(_decor, false); go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<OwnedMesh>(); var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = _sky; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        /// <summary>The nebula is computed once into a texture; phones can lose it while the game is in the background, so it can be painted again.</summary>
        void PaintNebula()
        {
            if (_nebula == null) { int s = Bootstrap.CurrentQuality == 0 ? 512 : 1024; _nebula = new RenderTexture(s, s, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "nebula", useMipMap = true, autoGenerateMips = true, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear }; }
            if (!_nebula.IsCreated()) _nebula.Create();
            var was = RenderTexture.active; Graphics.Blit(Texture2D.blackTexture, _nebula, _sky, 0); RenderTexture.active = was; _sky.SetTexture(IdMain, _nebula);
        }

        /// <summary>Thousands of little stars and a few glowing clouds, some near, some far below.</summary>
        void StarDust()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            void Dot(Vector3 p, float r, Color col)
            {
                int f = v.Count; v.Add(p + new Vector3(-r, 0, -r)); v.Add(p + new Vector3(-r, 0, r)); v.Add(p + new Vector3(r, 0, r)); v.Add(p + new Vector3(r, 0, -r)); uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                for (int k = 0; k < 4; k++) c.Add(col); t.Add(f); t.Add(f + 1); t.Add(f + 2); t.Add(f); t.Add(f + 2); t.Add(f + 3);
            }
            uint[] hue = { 0xFFFFFF, 0xCFE4FF, 0xFFE6C0, 0xFFB8E8, 0x9AF0FF }; uint[] gas = { 0xFF3AA8, 0x3A8AFF, 0x8A3AFF, 0x2AE0C8, 0xFF8A3A };
            for (int k = 0; k < 1500; k++) { float deep = _rng.Range(0f, 1f); deep *= deep; var p = RandomPoint(0, Bound + 90); Dot(new Vector3(p.x, -4 - deep * 70, p.y), _rng.Range(0.10f, 0.30f) * (1 + deep * 1.6f) * (_rng.Chance(0.05f) ? 2.6f : 1), Palette.Hdr(Palette.Hex(hue[_rng.Range(0, hue.Length)]), _rng.Range(0.5f, 1.6f))); }
            if (Bootstrap.CurrentQuality > 0) for (int k = 0; k < 34; k++) { var p = RandomPoint(0, Bound + 60); Dot(new Vector3(p.x, _rng.Range(-46f, -16f), p.y), _rng.Range(20f, 44f), Palette.Hdr(Palette.Hex(gas[k % gas.Length]), _rng.Range(0.10f, 0.22f))); }
            var m = new Mesh { name = "stardust" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); m.UploadMeshData(true);
            var go = new GameObject("stardust"); go.transform.SetParent(_decor, false); go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<OwnedMesh>(); var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Mats.Glow(Color.white); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        /// <summary>A ring of tumbling rock marks the end of the map.</summary>
        void BeltAtTheEdge()
        {
            var sc = new Scenery(_decor, "belt", 80) { Rough = true }; var mat = Mats.Static();
            for (int k = 0; k < 420; k++) { float a = k * Mathf.PI * 2 / 420 + _rng.Range(-0.01f, 0.01f), r = Rim + 1.5f + Mathf.Abs(_rng.Range(-1f, 1f) + _rng.Range(-1f, 1f)) * 9; sc.Add(_rng.Chance(0.5f) ? "asteroid_a" : "asteroid_b", new Vector3(Mathf.Cos(a) * r, _rng.Range(-3f, 2f), Mathf.Sin(a) * r), Quaternion.Euler(_rng.Range(0f, 360f), _rng.Range(0f, 360f), 0), _rng.Range(0.9f, 3.4f) * (r < Rim + 5 ? 0.8f : 1.2f), mat, false); }
            for (int k = 0; k < 90; k++) { float a = k * Mathf.PI * 2 / 90; sc.Pool(new Vector3(Mathf.Cos(a) * (Rim + 8), -3, Mathf.Sin(a) * (Rim + 8)), 13, Palette.Hex(k % 3 == 0 ? 0xFF8AD0u : k % 3 == 1 ? 0x8A9AFFu : 0xFFC08Au), 0.10f); }
            sc.Flush();
        }

        void UpdateSky(float dt, Vector3 pp, float pr)
        {
            if (Layout == 4) { DriftClouds(dt); return; }
            if (Layout != 5 || _sky == null) return;
            if (_nebula == null || !_nebula.IsCreated()) PaintNebula();
            var f = Rig != null ? Rig.Focus : pp; float zoom = Rig != null ? Mathf.Clamp(0.42f + Rig.Distance * 0.0016f, 0.42f, 0.7f) : 0.5f;
            _sky.SetVector(IdShift, new Vector4(f.x * 0.0011f + Time.time * 0.0006f, f.z * 0.0011f, 0, zoom));
        }

        void ClearSky()
        {
            if (_sky != null) { Destroy(_sky); _sky = null; }
            if (_nebula != null) { _nebula.Release(); Destroy(_nebula); _nebula = null; }
            _clouds.Clear(); _dry.Clear(); _wet.Clear();
        }
    }

    /// <summary>Turns a flat glow (a quad lying on the ground plane) towards the camera every frame.</summary>
    public sealed class FaceCamera : MonoBehaviour
    {
        void LateUpdate() { var c = Camera.main; if (c != null) transform.rotation = c.transform.rotation * Quaternion.Euler(-90, 0, 0); }
    }
}
