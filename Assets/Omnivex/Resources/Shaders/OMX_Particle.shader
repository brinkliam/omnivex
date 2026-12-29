// Omnivex — every particle, drawn from maths instead of textures. Glows add light; droplets, puffs, chips and bubbles
// are little solid things that take the light of the world they are in, so they read on bright sand as well as at night.
Shader "Omnivex/Particle"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1,1,1,1)
        _Softness ("Softness", Range(0.01, 1)) = 0.6
        _Shape ("0 disc, 1 line, 2 blob, 3 droplet, 4 bubble, 5 glint, 6 chip, 7 puff, 8 star", Range(0,8)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 10
        _FogAmount ("Fog", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color; half _Softness; half _Shape; half _SrcBlend; half _DstBlend; half _FogAmount;
            CBUFFER_END
            half4 _OMX_AmbSky, _OMX_FogCol; float4 _OMX_Focus;

            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; half fog : TEXCOORD1; };

            V vert(A v)
            {
                V o; float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws); o.uv = v.uv; o.color = v.color;
                float d = length(ws.xz - _OMX_Focus.xz) / max(1.0, _OMX_Focus.w); half f = saturate(d - 0.85);
                o.fog = f * f * (3 - 2 * f) * _OMX_FogCol.a * _FogAmount;
                return o;
            }

            half Star5(float2 p)
            {
                // distance to a plump five-pointed star, radius about 0.9
                const float2 k1 = float2(0.809016994, -0.587785252), k2 = float2(-0.809016994, -0.587785252);
                p.x = abs(p.x); p -= 2.0 * max(dot(k1, p), 0.0) * k1; p -= 2.0 * max(dot(k2, p), 0.0) * k2; p.x = abs(p.x); p.y -= 0.86;
                float2 ba = 0.50 * float2(-k1.y, k1.x) - float2(0, 1); float h = clamp(dot(p, ba) / dot(ba, ba), 0.0, 0.86);
                return length(p - ba * h) * sign(p.y * ba.x - p.x * ba.y);
            }

            half4 frag(V i) : SV_Target
            {
                float2 p = i.uv * 2 - 1; float r = length(p);
                half4 c = i.color * _Color; half a;
                if (_Shape > 2.5)
                {
                    half3 lit = _MainLightColor.rgb * 0.62 + _OMX_AmbSky.rgb * 0.9 + 0.10;
                    if (_Shape > 7.5) { half d = Star5(p); a = smoothstep(0.02, -0.05, d); c.rgb *= 0.72 + 0.5 * saturate(p.y * 0.5 + 0.55) + 0.35 * smoothstep(-0.10, -0.24, d); }
                    else if (_Shape > 6.5)
                    {
                        // a cartoon puff: lumpy outline, lit from above, soft but not foggy
                        float ang = atan2(p.y, p.x); float rr = r * (1.10 + 0.09 * sin(ang * 5 + i.color.r * 40) + 0.05 * sin(ang * 9 + 1.7));
                        a = smoothstep(1.0, 1.0 - max(0.05, _Softness), rr);
                        half3 n = normalize(half3(p * 0.95, sqrt(saturate(1 - r * r)) + 0.15)); half d = smoothstep(0.05, 0.85, dot(n, half3(-0.36, 0.76, 0.54)));
                        c.rgb *= lit * lerp(half3(0.62, 0.62, 0.74), half3(1.12, 1.10, 1.04), d);
                    }
                    else if (_Shape > 5.5) { float2 q = abs(p) - float2(0.62, 0.42); half d = length(max(q, 0)) + min(max(q.x, q.y), 0) - 0.22; a = smoothstep(0.03, -0.03, d); c.rgb *= lit * (0.85 + 0.35 * p.y); }
                    else if (_Shape > 4.5) { float2 q = abs(p); half s = saturate(1 - r - q.x * q.y * 26); a = s * s * 1.6 + saturate(1 - r * 3.2); }
                    else if (_Shape > 3.5)
                    {
                        half ring = smoothstep(0.74, 0.92, r) * smoothstep(1.0, 0.95, r), hi = smoothstep(0.26, 0.14, length(p - float2(-0.36, 0.42))) + 0.5 * smoothstep(0.16, 0.06, length(p - float2(0.40, -0.44)));
                        a = saturate(ring * 0.75 + hi + 0.10 * step(r, 0.95)); c.rgb = lerp(c.rgb * lit, half3(1.3, 1.3, 1.3), saturate(hi));
                    }
                    else
                    {
                        // a wet droplet: round, darker at the rim, one hard highlight
                        half z = sqrt(saturate(1 - r * r)); half3 n = half3(p, z); half d = dot(n, half3(-0.36, 0.74, 0.57)) * 0.5 + 0.5;
                        a = smoothstep(1.0, 0.90, r); c.rgb *= lit * (0.42 + 0.95 * d * d); c.rgb += _MainLightColor.rgb * pow(saturate(dot(n, half3(-0.30, 0.52, 0.80))), 26) * 0.9;
                    }
                }
                else
                {
                    // a line (beams, lightning): soft across its width, even along its length, rounded off at the very ends
                    half tip = 1;
                    if (_Shape > 1.5) r += sin(atan2(p.y, p.x) * 5 + i.color.a * 8) * 0.08;
                    else if (_Shape > 0.5) { r = abs(p.y); tip = smoothstep(1.0, 0.94, abs(p.x)); }
                    a = saturate((1 - r) / max(0.01, _Softness)) * tip;
                }
                c.a *= a;
                c.rgb = lerp(c.rgb, _DstBlend < 1.5 ? half3(0, 0, 0) : _OMX_FogCol.rgb, i.fog);
                if (_DstBlend < 1.5) c.rgb *= c.a;   // additive blends want premultiplied colour
                return c;
            }
            ENDHLSL
        }
    }
}
