// Omnivex — everything solid: creatures, people, cars, plants, buildings, planets. Vertex colour = albedo (sRGB),
// alpha = paint mask B; uv0 = paint mask A, glow, gloss, baked occlusion; uv1 = animation weights (tail sway, leg swing
// with its sign as phase, flap, jaw). Tints, animation and hit effects are per instance, so crowds draw in a few batches. 
Shader "Omnivex/Life"
{
    Properties
    {
        _BaseColor ("Paint A", Color) = (1,1,1,1)
        _Color2 ("Paint B", Color) = (1,1,1,1)
        _Anim ("Phase, tail, leg phase, legs", Vector) = (0,0,0,0)
        _Anim2 ("Jaw angle, pivot y, pivot z, flap", Vector) = (0,0,0,0)
        _Fx ("Flash, dissolve, damage, glow boost", Vector) = (0,0,0,0)
        _Misc ("Gloss, rim, wind, wobble", Vector) = (1,1,0,0)
        _Skin ("Pattern, scale, glow, strength", Vector) = (0,1,0,1)
        _SkinCol ("Pattern colour", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "OMX_Common.hlsl"
        UNITY_INSTANCING_BUFFER_START(UnityPerMaterial)
            UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
            UNITY_DEFINE_INSTANCED_PROP(half4, _Color2)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Anim)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Anim2)
            UNITY_DEFINE_INSTANCED_PROP(half4, _Fx)
            UNITY_DEFINE_INSTANCED_PROP(half4, _Misc)
            UNITY_DEFINE_INSTANCED_PROP(half4, _Skin)
            UNITY_DEFINE_INSTANCED_PROP(half4, _SkinCol)
        UNITY_INSTANCING_BUFFER_END(UnityPerMaterial)
        #define PROP(x) UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, x)

        void OmxAnimate(inout float3 p, inout float3 n, half4 w)
        {
            float4 a = PROP(_Anim), b = PROP(_Anim2); half4 misc = PROP(_Misc);
            // jaw first: it turns about a hinge inside the head
            float ang = b.x * w.w;
            if (abs(ang) > 0.0005)
            {
                float s, c; sincos(ang, s, c); float2 q = float2(p.y - b.y, p.z - b.z);
                p.y = b.y + q.x * c - q.y * s; p.z = b.z + q.x * s + q.y * c;
                n = float3(n.x, n.y * c - n.z * s, n.y * s + n.z * c);
            }
            float tail = max(0, w.x);
            p.x += sin(a.x + (1 - tail) * 1.6) * tail * tail * a.y;
            float leg = w.y; float ls = sin(a.z);
            p.z += ls * leg * a.w; p.y += max(0, cos(a.z) * leg) * a.w * 0.45;
            p.y += sin(a.x) * w.z * b.w;
            if (misc.w > 0) p += n * (sin(p.x * 7.1 + a.x) * sin(p.y * 6.3 + a.x * 1.3) + sin(p.z * 8.7 - a.x * 0.8) * 0.6) * misc.w;
        }

        float3 OmxWind(float3 ws, half sway)
        {
            half k = PROP(_Misc).z;
            if (k > 0)
            {
                float t = _Time.y;
                float2 o = float2(sin(t * 1.25 + ws.x * 0.31 + ws.z * 0.23), cos(t * 0.95 + ws.x * 0.27 - ws.z * 0.33)) + 0.35 * float2(sin(t * 2.9 + ws.z * 1.1), cos(t * 2.5 + ws.x * 1.3));
                ws.xz += o * sway * k;
            }
            return ws;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            // one fixed batch size. Left to itself, a computer's browser builds a new program for every 32 more things that look alike, and the picture stops for it
            #pragma instancing_options forcemaxcount:64
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_local _ _PATTERN
            #define OMX_LIFE_REV 4

            /// The player's skins: painted in object space, so they stretch and squash with the body.
            half3 OmxSkin(float3 q, half3 n, half3 v, half4 sk, half3 a, half3 b, inout half glow, inout half gloss)
            {
                int id = (int)(sk.x + 0.5); float k = sk.y; half m = 0;
                if (id == 1) m = smoothstep(0.30, 0.48, sin(q.z * 17 * k + (OmxNoise3(q * 6) - 0.5) * 5 + abs(q.x) * 7) * smoothstep(-0.14, 0.10, q.y));
                else if (id == 2) m = smoothstep(0.60, 0.65, OmxNoise3(q * 7.5 * k));
                else if (id == 3) m = 1 - smoothstep(0.02, 0.07, abs(OmxNoise3(q * 5.2 * k) - 0.5) + abs(OmxNoise3(q * 12 * k + 3) - 0.5) * 0.3);
                else if (id == 4)
                {
                    float t = _Time.y * 0.06; m = saturate(OmxNoise3(q * 4.4 * k + t) * 1.6 - 0.4 + (OmxNoise3(q * 9 * k - t) - 0.5) * 0.8);
                    float3 c = q * 24, i0 = floor(c), f = frac(c) - 0.5; half st = step(0.93, OmxHash(i0 + 0.5)) * saturate(1 - dot(f, f) * 9) * (0.6 + 0.4 * sin(_Time.y * 3 + i0.x * 7));
                    a = lerp(a, half3(1, 1, 1), st); b = lerp(b, half3(1, 1, 1), st); glow += st * 1.6;
                }
                else if (id == 5)
                {
                    half h = reflect(-v, n).y * 0.5 + 0.5; half band = smoothstep(0.30, 0.52, h) * (1 - 0.35 * smoothstep(0.60, 0.74, h) + 0.5 * smoothstep(0.80, 0.92, h));
                    a = lerp(a * a * 0.55, lerp(a, b, 0.6), band); gloss = max(gloss, 1.3);
                }
                else if (id == 6)
                {
                    half t = dot(n, v) * 1.3 + q.y * 1.1 + q.x * 0.6 + _Time.y * 0.08; a = lerp(a, 0.55 + 0.45 * cos(6.2831 * (t + half3(0, 0.33, 0.67))), 0.6); gloss = max(gloss, 1.3);
                }
                else if (id == 7) m = smoothstep(0.0, 0.25, sin(q.z * 24 * k));
                else if (id == 8)
                {
                    float3 c = q * 8 * k, i0 = floor(c), f = frac(c) - 0.5; float h = OmxHash(i0 + 0.5);
                    m = step(0.66, h) * (1 - smoothstep(0.20, 0.27, length(f) + abs(f.x * f.z) * 1.6));
                }
                else if (id == 9)
                {
                    float2 uv = float2(atan2(q.x, q.y + 0.12) * 3.4, q.z * 11) * k; uv.x += 0.5 * fmod(abs(floor(uv.y)), 2);
                    float2 f = float2(frac(uv.x) - 0.5, frac(uv.y)); m = smoothstep(0.40, 0.56, length(f)) * 0.85;
                }
                else if (id == 10)
                {
                    float3 c = q * 5.5 * k, g = abs(frac(c) - 0.5); float h = OmxHash(floor(c) + 0.5);
                    m = max(step(0.46, max(g.x, g.z)), step(0.7, h) * step(length(frac(c) - 0.5), 0.2)); glow += m * sk.z * (0.4 + 0.6 * sin(_Time.y * 4 - q.z * 9));
                    return lerp(a, b, m * sk.w);
                }
                glow += m * sk.z;
                return lerp(a, b, m * sk.w);
            }

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; half4 a : TEXCOORD0; half4 w : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 color : COLOR; half4 a : TEXCOORD2; float3 os : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };

            V vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 p = v.positionOS.xyz, n = v.normalOS;
                o.os = p;
                OmxAnimate(p, n, v.w);
                o.ws = OmxWind(TransformObjectToWorld(p), max(0, v.w.x));
                o.positionCS = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(n);
                half3 c = v.color.rgb * v.color.rgb * (0.305306011 * v.color.rgb + 0.682171111) + 0.012522878 * v.color.rgb;
                c *= lerp(half3(1, 1, 1), PROP(_Color2).rgb, v.color.a);
                #ifndef _PATTERN
                c *= lerp(half3(1, 1, 1), PROP(_BaseColor).rgb, v.a.x);
                #endif
                o.color = half4(c, 1);
                o.a = v.a;
                return o;
            }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 fx = PROP(_Fx); half4 misc = PROP(_Misc);
                if (fx.y > 0.001) clip(OmxNoise3(i.os * 9) - fx.y);
                half3 n = normalize(i.n) * (front ? 1 : -1);
                half3 v = normalize(GetWorldSpaceViewDir(i.ws));
                half3 alb = i.color.rgb; half glow = i.a.y, gloss = i.a.z * misc.x;
                #ifdef _PATTERN
                half pg = 0, ps = gloss; half3 paint = OmxSkin(i.os, n, v, PROP(_Skin), PROP(_BaseColor).rgb, PROP(_SkinCol).rgb, pg, ps);
                alb *= lerp(half3(1, 1, 1), paint, i.a.x); glow += pg * i.a.x; gloss = lerp(gloss, ps, i.a.x);
                #endif
                if (fx.z > 0.01)
                {
                    // damage: soot, cracks and dying lights
                    // a crack runs where a smooth noise crosses its middle: long winding lines that spread and widen with the damage
                    float3 q = i.ws * 0.55; half cl = OmxNoise3(q * 1.3), wob = OmxNoise3(q * 4.6) - 0.5, cr = abs(OmxNoise3(q * 1.5 + 7 + wob * 0.7) - 0.5);
                    half crack = (1 - smoothstep(0.008 + fx.z * 0.014, 0.026 + fx.z * 0.034, cr)) * smoothstep(0.62, 0.36, cl - fx.z * 0.55) * saturate(fx.z * 6);
                    alb *= lerp(1, 0.34 + 0.5 * cl, fx.z * 0.8); alb = lerp(alb, alb * 0.08, crack);
                    glow *= step(fx.z * 0.9, frac(cl * 7.7 + 0.2)); glow += crack * fx.z * 0.22;
                }
                #ifdef _PATTERN
                OmxOwn = 0.72;
                #endif
                half3 col = OmxShade(alb, n, v, i.a.w, gloss, glow * (1 + fx.w), i.ws, misc.y);
                if (_OMX_Caustic.a > 0) col += _OMX_Caustic.rgb * alb * OmxCaustic(i.ws.xz - i.ws.y * 0.4) * saturate(n.y * 0.8 + 0.2) * 0.9;
                if (fx.y > 0.001) col += half3(1.6, 1.3, 0.6) * smoothstep(0.12, 0, OmxNoise3(i.os * 9) - fx.y);
                col = lerp(col, fx.x >= 0 ? half3(2.4, 2.4, 2.4) : half3(2.2, 0.10, 0.08), abs(fx.x));   // white = hit, red = about to strike
                return half4(OmxFog(col, i.ws), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_instancing
            #pragma instancing_options forcemaxcount:64
            float3 _LightDirection;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 w : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; };
            V vs(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v);
                float3 p = v.positionOS.xyz, n = v.normalOS; OmxAnimate(p, n, v.w);
                float3 ws = OmxWind(TransformObjectToWorld(p), max(0, v.w.x));
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(n), _LightDirection));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = cs; return o;
            }
            half4 fs(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
