// Omnivex — unlit shapes on the ground, no textures: additive light (shockwave rings, halos, auras), painted markings (attack warnings,
// the ring under a hunter) and painted shade. Markings blend by alpha (_Src 5), so they stay readable on bright sand and dark streets.
Shader "Omnivex/Glow"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1,1,1,1)
        _Shape ("0 soft disc, 1 ring, 2 filled telegraph, 3 painted light, 4 painted shade, 5 toothed ring", Range(0,5)) = 0
        _Thickness ("Ring thickness", Range(0.01,1)) = 0.15
        _Fill ("Telegraph fill 0..1", Range(0,1)) = 0
        _Fresnel ("Mesh fresnel (3D auras)", Range(0,1)) = 0
        _Src ("Blend source", Float) = 1
        _Dst ("Blend destination", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; half _Shape; half _Thickness; half _Fill; half _Fresnel; half _Src; half _Dst;
            CBUFFER_END
            half _OMX_Paint;   // takes the brightness of the world's light back out (Look.cs), so a warning has the same colour in every world
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half fres : TEXCOORD1; half4 color : COLOR; };
            V vert(A v)
            {
                V o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                half3 n = TransformObjectToWorldNormal(v.normalOS);
                half3 vd = normalize(GetWorldSpaceViewDir(ws));
                o.fres = pow(1 - saturate(abs(dot(n, vd))), 2);
                o.color = v.color;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                // painted light and painted shade: alpha runs from 1 in the middle to 0 at the edge and is rounded off here
                half soft = i.color.a * i.color.a * (3 - 2 * i.color.a); bool paint = _Src > 4.5;
                if (_Shape > 3.5 && _Shape < 4.5) return half4(lerp(half3(1, 1, 1), i.color.rgb, soft), 1);
                if (_Shape > 2.5 && _Shape < 3.5) return half4(_Color.rgb * i.color.rgb * i.color.rgb * soft, 1);
                if (_Fresnel > 0.5) return half4(_Color.rgb * i.fres * i.color.a, 1);
                float2 p = i.uv * 2 - 1; float r = length(p);
                half a;
                if (_Shape > 4.5)
                {
                    // a ring with teeth pointing outwards
                    half tooth = abs(frac(atan2(p.y, p.x) * 2.546479) - 0.5) * 2, w = max(0.012, fwidth(r)); half outer = 0.83 + 0.15 * saturate(1 - tooth * 1.5);
                    a = saturate((r - 0.71) / w) * saturate((outer - r) / w);
                }
                else if (_Shape > 1.5)
                {
                    half edge = saturate(1 - abs(r - 0.94) / 0.06);
                    if (paint)
                    {
                        // an attack warning: denser towards its rim, and a bright front that grows until it strikes
                        half w = max(0.01, fwidth(r)), grown = saturate((_Fill - r) / w), front = grown * saturate(1 - (_Fill - r) * 6);
                        a = saturate((0.99 - r) / w) * max(saturate((r - 0.90) / w), 0.14 + 0.22 * r * r + 0.30 * grown + 0.30 * front);
                        return half4(lerp(_Color.rgb, half3(1, 0.96, 0.82), front * 0.55) * i.color.rgb * _OMX_Paint, saturate(a * _Color.a * i.color.a));
                    }
                    half fill = r < _Fill ? 0.35 + 0.3 * saturate(1 - (_Fill - r) * 4) : 0.07;
                    a = (r < 1) ? max(edge, fill) : 0;
                }
                else if (_Shape > 0.5) a = saturate(1 - abs(r - (1 - _Thickness)) / _Thickness);
                else { a = saturate(1 - r); a *= a; }
                if (paint) return half4(_Color.rgb * i.color.rgb * _OMX_Paint, saturate(a * _Color.a * i.color.a));
                return half4(_Color.rgb * a * i.color.a * i.color.rgb, 1);
            }
            ENDHLSL
        }
    }
}
