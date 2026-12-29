using UnityEngine;

namespace OMX.Game
{
    /// <summary>The one mesh that isn't sculpted: a flat square for everything painted on the ground.</summary>
    public static class MeshKit
    {
        static Mesh _quad;

        /// <summary>Flat quad on XZ with 0..1 UVs (glow decals, telegraphs, shockwave rings).</summary>
        public static Mesh QuadXZ()
        {
            if (_quad != null) return _quad;
            var m = _quad = new Mesh { name = "quadxz" };
            m.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            return m;
        }
    }
}
