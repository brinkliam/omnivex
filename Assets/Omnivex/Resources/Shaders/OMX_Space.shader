// Omnivex — the Hungering Dark's sky. Pass 0 paints a rich tiling nebula into a texture once; pass 1 shows it behind
// everything with two parallax layers, so the most colourful place in the game costs two texture reads a pixel.
Shader "Omnivex/Space"
{
    Properties { _MainTex ("Baked nebula", 2D) = "black" {} _Shift ("Parallax", Vector) = (0,0,0,1) _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Background" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; float4 _Shift; half4 _Tint;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Bake"
            Tags { "LightMode"="OmxBake" }
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A v) { V o; o.cs = TransformObjectToHClip(v.p.xyz); o.uv = v.uv; return o; }
            float H(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.13 + p.y); }
            float N(float2 p, float w)
            {
                float2 i = floor(p), f = frac(p); f = f * f * f * (f * (f * 6 - 15) + 10); float2 a = fmod(i + w * 8, w), b = fmod(i + 1 + w * 8, w);
                return lerp(lerp(H(a), H(float2(b.x, a.y)), f.x), lerp(H(float2(a.x, b.y)), H(b), f.x), f.y);
            }
            float F(float2 p, float w, int oct) { float s = 0, a = 0.5; for (int k = 0; k < oct; k++) { s += a * N(p, w); p = p * 2 + 11; w *= 2; a *= 0.5; } return s; }
            half4 frag(V i) : SV_Target
            {
                const float W = 4; float2 p = i.uv * W;
                float2 q = float2(F(p, W, 5), F(p + 5, W, 5));
                float2 r = float2(F(p + 4 * q + 1.7, W, 5), F(p + 4 * q + 8.3, W, 5));
                float n = F(p + 3 * r, W, 7);
                float ridge = 1 - abs(F(p * 2 + 2 * q + 3, W * 2, 6) * 2 - 1);
                half3 deep = half3(0.012, 0.010, 0.050);
                half3 a = half3(0.95, 0.10, 0.55), b = half3(0.05, 0.55, 0.95), c = half3(0.42, 0.14, 0.95), d = half3(1.00, 0.46, 0.10);
                half3 hue = lerp(lerp(a, b, smoothstep(0.34, 0.62, q.x)), lerp(c, d, smoothstep(0.50, 0.70, q.y)), smoothstep(0.36, 0.62, r.x));
                float dens = smoothstep(0.36, 0.86, n + (r.y - 0.5) * 0.35);
                half3 col = deep + hue * (dens * dens * 1.15 + dens * 0.10) + hue * pow(saturate(ridge), 9) * dens * 0.9;
                col += lerp(hue, half3(1, 0.95, 0.9), 0.55) * pow(saturate(n * 1.5 - 0.62), 4) * 2.4;     // hot cores
                col *= 1 - 0.75 * smoothstep(0.55, 0.78, F(p * 1.0 + 3 * q + 6, W, 6)) * (1 - dens * 0.5);      // dust lanes
                float2 g = i.uv * 180; float2 ce = floor(g); float hh = H(ce + 3);
                if (hh > 0.93) { float2 o = 0.5 + 0.3 * (float2(H(ce + 17), H(ce + 29)) - 0.5); col += pow(saturate(1 - length(frac(g) - o) * 2.4), 3) * (hh - 0.93) * 9 * lerp(half3(0.6, 0.8, 1.2), half3(1.2, 0.9, 0.7), H(ce + 41)); }
                return half4(col, dens);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Sky"
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A v)
            {
                V o; o.cs = float4(v.uv * 2 - 1, UNITY_RAW_FAR_CLIP_VALUE, 1);
                o.uv = (v.uv - 0.5) * float2(_ScreenParams.x / _ScreenParams.y, 1) * _Shift.w; 
                #if UNITY_UV_STARTS_AT_TOP
                if (_ProjectionParams.x < 0) o.uv.y = -o.uv.y;
                #endif
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + _Shift.xy);
                half4 b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv * 1.7 + _Shift.xy * 2.1 + 0.37);
                half3 col = a.rgb * 1.05 + b.rgb * 0.45 * (0.35 + 0.65 * a.a);
                return half4(col * _Tint.rgb, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
