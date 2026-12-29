// Omnivex — big rocks. The model gives the shape and the base colour (vertex colour, sRGB; uv0.w = baked occlusion). Layers, cracks,
// grain and moss are painted here per pixel in world space, so a boulder stays crisp however close the camera comes: colours that sit
// on the corners of a model turn into blurry triangles as soon as one rock fills half the screen.
Shader "Omnivex/Stone"
{
    Properties
    {
        _Moss ("Moss, low", Color) = (0.10,0.42,0.33,1)
        _MossSun ("Moss, high", Color) = (0.50,0.80,0.30,1)
        _Cover ("How much moss", Range(0,1)) = 0.5
        _Scale ("Detail scale", Float) = 1
        _Bump ("Relief", Range(0,3)) = 1
        _Layers ("Layers in the stone", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "OMX_Common.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Moss; half4 _MossSun; half _Cover; float _Scale; half _Bump; half _Layers;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; half4 a : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 color : COLOR; half4 a : TEXCOORD2; };

            V vert(A v)
            {
                V o; o.ws = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(v.normalOS); o.color = v.color; o.a = v.a; return o;
            }

            half4 T(float2 p) { return SAMPLE_TEXTURE2D(_OMX_Detail, sampler_OMX_Detail, p); }
            /// the tiling detail seen from three sides, blended by which way the surface looks
            half4 T3(float3 p, half3 w, float f, float o) { p *= f; return T(p.zy + o) * w.x + T(p.xz + o * 1.7) * w.y + T(p.xy - o) * w.z; }

            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n), v = normalize(GetWorldSpaceViewDir(i.ws)); half3 alb = OmxLin(i.color.rgb);
                half3 w = n * n; w *= w; w /= w.x + w.y + w.z; float3 p = i.ws * _Scale;
                half4 wide = T3(p, w, 0.047, 0.13), near = T3(p, w, 0.19, 0.41);
                half side = saturate(1.15 - n.y * n.y * 1.3);

                // layers: every bed of stone a little lighter or darker than the next, with a groove between them
                float s = p.y * 1.25 + (wide.g - 0.5) * 4.6 + (near.g - 0.5) * 0.5, sf = frac(s); half tone = frac(sin(floor(s) * 12.9898) * 43758.5453);
                half groove = (1 - smoothstep(0.03, 0.17, sf)) * side * _Layers;
                // cracks: where the web of the detail texture is brightest
                half crack = smoothstep(0.50, 0.86, wide.r) * (0.35 + 0.65 * side);
                half grain = near.b - 0.5, soft = near.g - 0.5;
                alb *= 1 + (tone - 0.5) * 0.30 * side * _Layers + soft * 0.34 + grain * 0.16 + (wide.g - 0.5) * 0.30;
                alb = lerp(alb, alb * half3(0.42, 0.44, 0.56), saturate(max(groove * 0.75, crack * 0.8)));
                half h = soft * 0.55 + grain * 0.10 - groove * 0.42 - crack * 0.5 + (tone - 0.5) * 0.12 * side;

                // moss: a cushion with an edge you can see, thickest on top, and a little shade where it hangs over the stone
                half up = n.y + (wide.g - 0.5) * 1.15 + soft * 0.55, edge = lerp(1.25, 0.28, _Cover), fw = max(0.012, fwidth(up));
                half moss = smoothstep(edge - fw, edge + fw, up) * step(0.001, _Cover), lip = saturate(1 - abs(up - edge - 0.05) * 9) * moss;
                alb *= 1 - 0.42 * smoothstep(edge - 0.20, edge, up) * (1 - moss) * step(0.001, _Cover);
                half tuft = near.a; half3 cM = lerp(_Moss.rgb, _MossSun.rgb, saturate(tuft * 0.75 + (up - edge) * 0.45 + soft * 0.4)) * (0.80 + 0.34 * tuft) + lip * 0.10;
                alb = lerp(alb, cM, moss); h = lerp(h, 0.30 + tuft * 0.42, moss);

                {
                    float3 dx = ddx(i.ws), dy = ddy(i.ws); float hx = ddx(h), hy = ddy(h);
                    float3 r1 = cross(dy, n), r2 = cross(n, dx); float det = dot(dx, r1);
                    n = normalize(abs(det) * n - sign(det) * (hx * r1 + hy * r2) * _Bump * (0.34 / max(0.05, _Scale)));
                }
                half3 col = OmxShade(alb, n, v, i.a.w, lerp(0.20, 0.05, moss), i.a.y, i.ws, 0.8);
                if (_OMX_Caustic.a > 0) col += _OMX_Caustic.rgb * alb * OmxCaustic(i.ws.xz - i.ws.y * 0.4) * saturate(n.y * 0.8 + 0.2) * 0.9;
                return half4(OmxFog(col, i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            float3 _LightDirection;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; };
            V vs(A v)
            {
                V o; float4 cs = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS), _LightDirection));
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
