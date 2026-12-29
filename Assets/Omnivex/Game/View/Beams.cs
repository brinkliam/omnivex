using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// Slanted beams of sunlight falling through the water (or, warm and faint, through the evening haze of a town).
    /// Five soft strips that hang in front of the camera and slowly breathe; nothing in the world has to know about them.
    /// </summary>
    public sealed class Beams : MonoBehaviour
    {
        const int N = 5;
        CameraRig _rig; readonly MeshRenderer[] _r = new MeshRenderer[N]; MaterialPropertyBlock _mpb;
        float _level, _want; Color _color = Color.white;
        static readonly int IdColor = Shader.PropertyToID("_Color");

        public void Init(CameraRig rig)
        {
            _rig = rig; _mpb = new MaterialPropertyBlock(); transform.SetParent(rig.transform, false);
            // a strip that is brightest a little below its top and has faded out at the bottom and at both sides
            const int rows = 5; var v = new Vector3[(rows + 1) * 3]; var c = new Color[v.Length]; var t = new int[rows * 12]; int q = 0;
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x < 3; x++)
                {
                    float d = y / (float)rows; v[y * 3 + x] = new Vector3((x - 1) * (0.55f + d * 0.45f), -d, 0);
                    c[y * 3 + x] = new Color(1, 1, 1, x == 1 ? Mathf.Pow(1 - d, 1.1f) : 0);
                    if (y == rows || x == 2) continue;
                    int a = y * 3 + x, b = a + 3; t[q++] = a; t[q++] = b; t[q++] = b + 1; t[q++] = a; t[q++] = b + 1; t[q++] = a + 1;
                }
            var m = new Mesh { name = "beam" }; m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f); m.UploadMeshData(true);
            for (int i = 0; i < N; i++)
            {
                var go = new GameObject("beam"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m;
                var r = _r[i] = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Mats.Glow(Color.white, 3); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.enabled = false;
            }
        }

        /// <param name="strength">0 = no beams</param>
        public void Set(Color c, float strength) { _color = c; _want = strength; }

        void LateUpdate()
        {
            if (_rig == null) return;
            _level = Mathf.MoveTowards(_level, Fx.I != null && Fx.I.Quality > 0.5f ? _want : 0, Time.unscaledDeltaTime * 0.5f);
            bool on = _level > 0.003f; float z = _rig.Distance * 0.42f, half = Mathf.Tan(_rig.Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * z, wide = half * _rig.Cam.aspect, t = Time.time;
            for (int i = 0; i < N; i++)
            {
                if (_r[i].enabled != on) _r[i].enabled = on;
                if (!on) continue;
                // they drift against the camera, so they seem to stand in the world and not on the glass
                float slot = Mathf.Repeat(i / (float)N + Mathf.Sin(t * 0.05f + i * 2.1f) * 0.05f - _rig.Focus.x * 0.012f / Mathf.Max(0.4f, _rig.Distance / 14f), 1f), x = Mathf.Lerp(-1.25f, 1.45f, slot) * wide;
                float edge = Mathf.Clamp01(Mathf.Min(slot, 1 - slot) * 7), breath = 0.55f + 0.45f * Mathf.Sin(t * (0.35f + i * 0.07f) + i * 1.9f), w = half * (0.20f + 0.16f * Mathf.Sin(i * 3.7f + 1));
                var tr = _r[i].transform; tr.localPosition = new Vector3(x, half * 1.12f, z); tr.localRotation = Quaternion.Euler(0, 0, -22 - 3 * Mathf.Sin(i * 1.3f)); tr.localScale = new Vector3(w, half * (1.7f + 0.35f * Mathf.Sin(i * 2.3f)), 1);
                _mpb.SetColor(IdColor, _color.linear * (_level * edge * breath)); _r[i].SetPropertyBlock(_mpb);
            }
        }
    }
}
