// Omnivex — the Hungering Dark's sky: drifting multi-coloured nebula clouds and a dusting of stars.
// World-space procedural fBm (no textures), opaque, drawn on a huge quad below the play plane.
Shader "Omnivex/Nebula"
{
    Properties
    {
        [HDR] _ColA ("Cloud A", Color) = (1.24, 0.12, 0.88, 1)
        [HDR] _ColB ("Cloud B", Color) = (0.0, 1.13, 1.24, 1)
        [HDR] _ColC ("Cloud C", Color) = (0.7, 0.26, 1.43, 1)
        [HDR] _ColD ("Cloud D", Color) = (1.43, 0.79, 0.17, 1)
        _Deep ("Deep space", Color) = (0.028, 0.021, 0.052, 1)
        _Scale ("Cloud scale", Float) = 0.03
        _Strength ("Cloud strength", Range(0, 2)) = 1.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _ColA; half4 _ColB; half4 _ColC; half4 _ColD; half4 _Deep; float _Scale; half _Strength;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float2 w : TEXCOORD0; };

            float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), u.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), u.x), u.y);
            }
            float fbm(float2 p)
            {
                float s = 0, a = 0.5;
                for (int k = 0; k < 5; k++) { s += a * noise(p); p = p * 2.03 + float2(17.1, 9.3); a *= 0.5; }
                return s;
            }

            V vert(A v)
            {
                V o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.w = ws.xz;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float t = _Time.y * 0.01;
                float2 p = i.w * _Scale;
                // domain warp gives the clouds their swirled, filamentary look
                float2 q = float2(fbm(p + t), fbm(p + float2(5.2, 1.3) - t));
                float n = fbm(p + 2.2 * q);
                float hueA = fbm(p * 0.5 + float2(3.1, 7.7));
                float hueB = fbm(p * 0.5 + float2(8.4, 2.6));
                half3 cloud = lerp(lerp(_ColA.rgb, _ColB.rgb, smoothstep(0.3, 0.7, hueA)), lerp(_ColC.rgb, _ColD.rgb, smoothstep(0.35, 0.75, hueB)), smoothstep(0.35, 0.65, q.x));
                float dens = smoothstep(0.34, 0.95, n) * _Strength;
                half3 col = _Deep.rgb + cloud * dens * dens;
                // bright knots inside the densest clouds
                col += cloud * pow(saturate(n - 0.62) * 2.6, 3) * 1.4;
                // stars: sparse hashed points, a few of them tinted
                float2 sp = i.w * 0.9;
                float2 cell = floor(sp);
                float h = hash(cell);
                if (h > 0.985)
                {
                    float2 c = cell + 0.5 + (float2(hash(cell + 3.1), hash(cell + 7.7)) - 0.5) * 0.6;
                    float d = length(sp - c);
                    float tw = 0.7 + 0.3 * sin(_Time.y * (1.5 + h * 4) + h * 50);
                    half3 sc = lerp(half3(1, 1, 1), lerp(half3(0.6, 0.75, 1.3), half3(1.3, 0.85, 0.6), hash(cell + 1.7)), 0.5);
                    col += sc * saturate(1 - d * 6) * 2.2 * tw;
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
