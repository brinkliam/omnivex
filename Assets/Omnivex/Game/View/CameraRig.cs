using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// Follow camera that zooms with the creature's size, so growth reads as the world shrinking around you.
    /// Trauma-based shake, zoom punches, and a cinematic override for evolutions, the boss and stage transitions.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public Transform Target;
        public Vector3 TargetVelocity;
        public float SubjectRadius = 0.5f;
        public float SightBonus;
        public bool ShakeEnabled = true;
        public float Pitch = 58f;
        public float Yaw = 0f;
        /// <summary>What the camera is looking at right now, and from how far away.</summary>
        public Vector3 Focus { get; private set; }
        public float Distance { get; private set; } = 12f;

        Vector3 _focus, _focusVel;
        float _dist, _distVel, _trauma, _punch;
        Vector3 _lead;

        /// <summary>Where the subject stands in a framed shot: -1..1 from left to right and bottom to top (menus sit beside it).</summary>
        public Vector2 Shift;
        Vector2 _shift;

        // cinematic override
        Vector3 _cinFocus; float _cinDist, _cinWeight, _cinTarget, _cinPitch;

        public void Init()
        {
            Cam = gameObject.AddComponent<Camera>();
            Cam.fieldOfView = 42; Cam.nearClipPlane = 0.2f; Cam.farClipPlane = 600;
            Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = Palette.Abyss;
            gameObject.tag = "MainCamera";
            gameObject.AddComponent<AudioListener>();
            _dist = DesiredDistance();
        }

        /// <summary>Stage zoom (the town is framed wider) times a portrait correction so tablets held upright see as much as wide screens.</summary>
        public float ZoomScale = 1f;
        /// <summary>A one-off pullback (e.g. outgrowing the micro world) that eases back to normal over a few seconds.</summary>
        public float Pull;
        /// <summary>A second subject to keep in frame (the boss during its fight). The camera eases toward the pair and pulls back to fit both.</summary>
        public Vector3? FrameAlso;
        public float FrameAlsoRadius;
        float _frameW, _frameFit = 1, _frameDist, _frameDistVel;
        Vector3 _frameFocus;
        float AspectFactor => Cam == null ? 1f : Mathf.Clamp(1.35f / Mathf.Max(0.3f, Cam.aspect), 1f, 1.8f);
        /// <summary>Close enough to read the face: the creature fills about a seventh of the picture as a hatchling and a little more once it is big.</summary>
        float DesiredDistance() => (4.9f + SubjectRadius * 9.4f + SightBonus * 4f) * ZoomScale * AspectFactor * (1 + Pull);

        /// <summary>How big (world units) something has to be to cover this many pixels from top to bottom, seen from a distance.</summary>
        public static float UnitsFor(float pixels, float distance) => pixels / Mathf.Max(400, Screen.height) * distance * 0.7677f;
        public float UnitsFor(float pixels) => UnitsFor(pixels, Distance);

        public void Shake(float amount) { if (ShakeEnabled) _trauma = Mathf.Min(1, _trauma + amount); }
        public void Punch(float amount) => _punch = Mathf.Clamp(_punch + amount, -0.4f, 0.4f);

        /// <summary>Blend toward a framed shot. weight 1 = fully cinematic; 0 releases back to follow.</summary>
        public void Cinematic(Vector3 focus, float distance, float weight, float pitch = 58f)
        {
            _cinFocus = focus; _cinDist = distance; _cinTarget = weight; _cinPitch = pitch; Posing = null;
        }

        /// <summary>Ends a framed shot where it stands: the camera glides from there back to the creature.</summary>
        public void Release() { _cinTarget = 0; Posing = null; }
        /// <summary>A framed shot is on, or still fading out.</summary>
        public bool Framed => _cinWeight > 0;

        /// <summary>A portrait: all of something, from its feet to the top of its head, standing a little low so that its name fits above it.</summary>
        public void Portrait(Bounds b, float pitch)
        {
            float tall = Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad), wide = tall * Cam.aspect, a = pitch * Mathf.Deg2Rad, high = b.size.y * Mathf.Cos(a) + b.size.z * Mathf.Sin(a) * 0.6f;
            float dist = Mathf.Max(high / (2 * tall * 0.62f), b.size.x / (2 * wide * 0.86f)) + b.extents.z * 0.6f;
            Cinematic(b.center + Vector3.up * (0.24f * tall * dist / Mathf.Cos(a)), dist, 1, pitch); Posing = b;
        }
        /// <summary>Who stands for a portrait right now, so that whatever is in front of it can get out of the way.</summary>
        public Bounds? Posing { get; private set; }

        /// <summary>The room something takes up with all its parts, measured from its own place.</summary>
        public static Bounds Measure(Transform root)
        {
            var b = new Bounds(root.position, Vector3.zero); bool any = false;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) { if (any) b.Encapsulate(r.bounds); else b = r.bounds; any = true; }
            b.center -= root.position; return b;
        }

        public void SnapToTarget()
        {
            if (Target == null) return;
            _focus = Target.position; _dist = DesiredDistance();
            LateUpdate();
        }

        /// <summary>How far from the middle the creature may get, in parts of half the picture: sideways, and up or down (where the bars are).</summary>
        const float Sideways = 0.36f, UpDown = 0.26f;

        /// <summary>
        /// However hard it dashes, the creature stays in the middle part of the picture. Otherwise it runs ahead of the camera: off the side of
        /// an upright phone, where there is nothing to see in front of it any more, or under the bars at the top.
        /// </summary>
        void KeepInTheMiddle()
        {
            float half = Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * _dist, x = half * Cam.aspect * Sideways, z = half / Mathf.Sin(Mathf.Max(20, Pitch) * Mathf.Deg2Rad) * UpDown;
            var turn = Quaternion.Euler(0, Yaw, 0); var off = Quaternion.Inverse(turn) * (Target.position - _focus);
            _focus += turn * new Vector3(off.x - Mathf.Clamp(off.x, -x, x), 0, off.z - Mathf.Clamp(off.z, -z, z));
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Pull = Mathf.MoveTowards(Pull, 0, dt * 0.1f);
            if (Target != null)
            {
                _lead = Vector3.Lerp(_lead, Vector3.ClampMagnitude(TargetVelocity * 0.28f, 3f + SubjectRadius), dt * 2.5f);
                _focus = Vector3.SmoothDamp(_focus, Target.position + _lead, ref _focusVel, 0.18f, Mathf.Infinity, dt);
                KeepInTheMiddle();
            }
            _dist = Mathf.SmoothDamp(_dist, DesiredDistance(), ref _distVel, 0.6f, Mathf.Infinity, dt);
            _cinWeight = Mathf.MoveTowards(_cinWeight, _cinTarget, dt * 1.4f);
            float cw = Mathf.SmoothStep(0, 1, _cinWeight);

            // frame the player and the boss together
            _frameW = Mathf.MoveTowards(_frameW, FrameAlso.HasValue ? 1 : 0, dt * 0.8f);
            var baseFocus = _focus; float baseDist = _dist;
            if (FrameAlso.HasValue)
            {
                var sep = FrameAlso.Value - _focus; sep.y = 0;
                float halfV = Cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
                // wide pictures have more room sideways than up and down; and however far the boss is, the fight stays big on the screen
                float tall2 = Mathf.Tan(halfV), wide = tall2 * Cam.aspect;
                float need = Mathf.Max((Mathf.Abs(sep.z) * 0.52f + FrameAlsoRadius * 1.15f) / tall2, (Mathf.Abs(sep.x) * 0.60f + FrameAlsoRadius * 1.15f) / wide), most = _dist * 1.5f;
                // too far away to fit: then the picture belongs to the creature again (an arrow points to the boss), instead of pushing it against the edge for nothing
                _frameFit = Mathf.MoveTowards(_frameFit, need < most * 1.3f ? 1 : 0, dt * 0.9f); float fit = Mathf.SmoothStep(0, 1, _frameFit);
                _frameFocus = _focus + Vector3.ClampMagnitude(sep * 0.42f, most * tall2 * 0.5f) * fit;
                _frameDist = Mathf.SmoothDamp(_frameDist < 1 ? _dist : _frameDist, Mathf.Lerp(_dist, Mathf.Clamp(need, _dist, most), fit), ref _frameDistVel, 0.5f, Mathf.Infinity, dt);
            }
            if (_frameW > 0)
            {
                float fw = Mathf.SmoothStep(0, 1, _frameW);
                baseFocus = Vector3.Lerp(_focus, _frameFocus, fw);
                baseDist = Mathf.Lerp(_dist, Mathf.Max(_dist, _frameDist), fw);
            }
            var focus = Vector3.Lerp(baseFocus, _cinFocus, cw);
            float dist = Mathf.Lerp(baseDist, _cinDist, cw) * (1 - _punch);
            float pitch = Mathf.Lerp(Pitch, _cinPitch, cw);
            _punch = Mathf.MoveTowards(_punch, 0, dt * 0.9f);

            Focus = focus; Distance = dist;
            var rot = Quaternion.Euler(pitch, Yaw, 0);
            var pos = focus - rot * Vector3.forward * dist;
            _shift = Vector2.Lerp(_shift, Shift, 1 - Mathf.Exp(-dt * 6)); float tall = dist * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            pos -= rot * new Vector3(_shift.x * tall * Cam.aspect, _shift.y * tall, 0) * cw;

            _trauma = Mathf.Max(0, _trauma - dt * 1.6f);
            float s = _trauma * _trauma;
            if (s > 0)
            {
                float t = Time.unscaledTime * 24;
                pos += (rot * new Vector3(Mathf.PerlinNoise(t, 1) - 0.5f, Mathf.PerlinNoise(2, t) - 0.5f, 0)) * s * (0.8f + dist * 0.04f);
                rot *= Quaternion.Euler(0, 0, (Mathf.PerlinNoise(t, 7) - 0.5f) * 6 * s);
            }
            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
