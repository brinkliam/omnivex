using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// One drawn piece of a living (or drivable, or edible) thing: a shared sculpted mesh plus its own paint, animation
    /// and hit effects. Pieces that share a mesh draw together in one batch, however different they look.
    /// </summary>
    public sealed class LifePart
    {
        public readonly Transform T; public readonly MeshRenderer R; public readonly MeshFilter F;
        public string Model { get; private set; }
        public Color A = Color.white, B = Color.white;
        /// <summary>x phase, y tail sway, z leg phase, w leg swing.</summary>
        public Vector4 Anim;
        /// <summary>x jaw angle (radians), y and z jaw hinge, w flap.</summary>
        public Vector4 Anim2;
        /// <summary>x flash, y dissolve, z damage, w glow boost.</summary>
        public Vector4 Fx;

        static readonly int IdA = Shader.PropertyToID("_BaseColor"), IdB = Shader.PropertyToID("_Color2"), IdAnim = Shader.PropertyToID("_Anim"), IdAnim2 = Shader.PropertyToID("_Anim2"), IdFx = Shader.PropertyToID("_Fx");
        static MaterialPropertyBlock _b;

        public LifePart(Transform parent, string model, Color a, Color b, Material mat = null, bool shadow = true)
        {
            var go = new GameObject(model); T = go.transform; T.SetParent(parent, false);
            F = go.AddComponent<MeshFilter>(); R = go.AddComponent<MeshRenderer>();
            R.sharedMaterial = mat != null ? mat : Mats.Life();
            R.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            _casts = shadow; R.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; R.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            A = a; B = b; SetModel(model); Push();
        }

        public LifePart At(Vector3 p) { T.localPosition = p; return this; }
        public LifePart At(Vector3 p, Vector3 euler, float scale = 1) { T.localPosition = p; T.localEulerAngles = euler; T.localScale = Vector3.one * scale; return this; }

        public void SetModel(string model)
        {
            if (Model == model) return;
            Model = model; F.sharedMesh = Pick(); T.name = model;
        }

        int _detail; readonly bool _casts;
        /// <summary>0 the full model, 1 the light one ("name~") for when it is small on the screen, 2 the lightest ("name~~") for a few dozen pixels. Nobody can tell, and a phone thanks you.</summary>
        public int Detail { get => _detail; set { if (_detail == value) return; _detail = value; F.sharedMesh = Pick(); } }
        Mesh Pick() => ModelPack.Get(_detail == 0 ? Model : _detail == 1 ? ModelPack.Light(Model) : ModelPack.Farthest(Model));
        /// <summary>Whether it throws a shadow right now (specks do without).</summary>
        public bool Shadow { set { var m = value && _casts ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; if (R.shadowCastingMode != m) R.shadowCastingMode = m; } }

        public void Push()
        {
            _b ??= new MaterialPropertyBlock();
            _b.SetColor(IdA, A); _b.SetColor(IdB, B); _b.SetVector(IdAnim, Anim); _b.SetVector(IdAnim2, Anim2); _b.SetVector(IdFx, Fx);
            R.SetPropertyBlock(_b);
        }
    }
}
