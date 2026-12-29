// Omnivex — every floor in the game. Vertex colour = albedo (sRGB), alpha = glow; uv0 = grass, water, hard surface,
// wet (puddles on hard ground, shore closeness on water). What is left over is sand / soil. Detail comes from one
// small tiling texture; the pond adds caustics.
Shader "Omnivex/Ground"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Scale ("Detail scale", Float) = 1
        _Bump ("Relief", Range(0,2)) = 0.6
        _Contrast ("Detail contrast", Range(0,2)) = 1
        [HDR] _Sheen ("Wet reflection A", Color) = (0,0,0,1)
        [HDR] _Sheen2 ("Wet reflection B", Color) = (0,0,0,1)
        _Swell ("Water swell", Range(0,2)) = 1
        _Gravel ("Pebble beds in the sand", Range(0,1)) = 0
        _Coast ("uv0.y is a coast field (0.5 = shoreline)", Float) = 0
        _Beach ("Beach", Color) = (1,0.92,0.7,1)
        _Shallow ("Shallow water", Color) = (0.4,0.9,0.88,1)
        _Deep ("Deep water", Color) = (0.1,0.45,0.85,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+20" }
        HLSLINCLUDE
        #include "OMX_Common.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor; float _Scale; half _Bump; half _Contrast; half4 _Sheen; half4 _Sheen2; half _Swell; half _Gravel; half _Coast; half4 _Beach; half4 _Shallow; half4 _Deep;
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

            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n), v = normalize(GetWorldSpaceViewDir(i.ws));
                half3 alb = OmxLin(i.color.rgb) * _BaseColor.rgb;
                half grass = i.a.x, water = i.a.y, hard = i.a.z, wet = i.a.w, sand = saturate(1 - grass - water - hard);
                float2 xz = i.ws.xz * _Scale;
                // each layer is turned its own way, or the clumps line up in rows and grass looks like roof tiles
                float2 x1 = float2(xz.x * 0.866 - xz.y * 0.5, xz.x * 0.5 + xz.y * 0.866), x2 = float2(xz.x * 0.755 + xz.y * 0.656, xz.y * 0.755 - xz.x * 0.656);
                half4 dA = T(xz * 0.0125), dB = T(x1 * 0.057 + 0.31), dC = T(x2 * 0.23 + 0.17);
                half big = dA.g * 0.62 + dB.g * 0.38, surf = 0;
                // whole planets: the vertices only carry a soft height, the exact shoreline is cut here, so it stays crisp at any zoom
                if (_Coast > 0.5)
                {
                    float f = i.a.y + (dB.g - 0.5) * 0.13 + (dC.g - 0.5) * 0.05; float fw = max(0.003, fwidth(f));
                    water = smoothstep(0.5 - fw, 0.5 + fw, f);
                    half beach = smoothstep(0.43 - fw, 0.43 + fw, f);
                    alb = lerp(alb, _Beach.rgb, beach * grass); grass *= 1 - beach;
                    half deep = smoothstep(0.50, 0.76, f + (dA.g - 0.5) * 0.12);
                    alb = lerp(alb, lerp(_Shallow.rgb, _Deep.rgb, deep), water);
                    // two lines of surf rolling in, and a wet edge on the sand
                    surf = smoothstep(0.55, 0.9, sin((f - 0.5) * 95 + _Time.y * 1.1 + (dB.g - 0.5) * 7) * 0.5 + 0.5) * saturate(1 - (f - 0.5) * 16) + smoothstep(0.512, 0.502, f);
                    alb *= 1 - 0.22 * (1 - water) * smoothstep(0.475, 0.5, f);
                    hard = 0; wet = 0; sand = saturate(1 - grass - water);
                }

                // loose ground: soft dunes, ripples, speckle, and beds of small round pebbles
                half rip = sin(dot(xz, float2(1.1, 2.6)) + dA.g * 13 + dB.g * 5) * 0.5 + 0.5;
                half bed = smoothstep(0.58, 0.70, dA.g * 0.55 + dB.g * 0.45) * _Gravel, dome = bed > 0.01 ? T(xz * 0.094 + 0.6).a : 0, peb = smoothstep(0.50, 0.58, dome) * smoothstep(0.2, 0.7, bed);
                half cl0 = dB.a;
                half hS = big * 0.75 + rip * 0.16 * (1 - peb) + dC.b * 0.10 + saturate(dome - 0.42) * peb * 1.5;
                half3 cS = alb * (1 + (big * 0.75 + rip * 0.16 + dC.b * 0.10 - 0.5) * 0.46 * _Contrast) + alb * step(0.93, dC.b) * 0.10;
                if (_Coast > 0.5)
                {
                    // snow: white on the drifts, blue in the hollows between them. Plain white would burn out to a flat grey sheet in the sun
                    half snow = smoothstep(0.60, 0.85, alb.b);
                    cS = lerp(cS, lerp(half3(0.36, 0.55, 0.88), half3(0.80, 0.90, 1.0), smoothstep(0.26, 0.64, hS + (cl0 - 0.5) * 0.22)), snow);
                }
                cS = lerp(cS * (1 - 0.20 * bed), lerp(half3(0.40, 0.36, 0.37), half3(1.05, 0.98, 0.90), saturate((dome - 0.5) * 2.4)) * (alb * 0.75 + 0.14), peb);
                // grass: overlapping clumps, warmer on the crests
                half cl = dB.a * 0.55 + dC.a * 0.45;
                half3 cG = lerp(alb * half3(0.62, 0.76, 0.66), alb * half3(1.30, 1.16, 0.82), saturate(cl * 0.95 + (big - 0.5) * 0.55 * _Contrast));
                // hard ground: fine grain, faint stains
                half hH = 0.5 + (dC.b - 0.5) * 0.35 + (big - 0.5) * 0.3;
                half3 cH = alb * (1 + (hH - 0.5) * 0.55 * _Contrast);

                half3 base = cS * sand + cG * grass + cH * hard;
                half h = hS * sand + cl * 1.1 * grass + hH * 0.5 * hard;
                {
                    float3 dx = ddx(i.ws), dy = ddy(i.ws); float hx = ddx(h), hy = ddy(h);
                    float3 r1 = cross(dy, n), r2 = cross(n, dx); float det = dot(dx, r1);
                    float3 g = sign(det) * (hx * r1 + hy * r2) * _Bump * (0.35 / max(0.05, _Scale));
                    n = normalize(abs(det) * n - g * saturate(1 - water));
                }
                half gloss = 0.08 * sand + 0.05 * grass + 0.10 * hard;
                half3 extra = 0;

                // puddles and wet streets mirror the sky and the neon
                half pud = hard * wet * smoothstep(0.40, 0.74, dA.g * 0.6 + dB.g * 0.4 + wet * 0.08);   // soft edges: streets are damp, not flooded
                if (pud > 0.001)
                {
                    half hue = T(i.ws.xz * 0.0061 + v.xz * 0.05).g;
                    half3 mir = lerp(_Sheen.rgb, _Sheen2.rgb, smoothstep(0.32, 0.68, hue)) * (0.45 + 0.9 * T(float2(i.ws.x * 0.09, i.ws.z * 0.012 + dC.g * 0.02)).g);
                    base *= lerp(1, 0.55, pud); extra += mir * pud; gloss = lerp(gloss, 1, pud);
                }
                if (water > 0.001)
                {
                    float t = _Time.y; float2 w = i.ws.xz * _Scale;
                    half a = T(w * 0.043 + float2(t * 0.011, t * 0.007)).g, b = T(w * 0.071 - float2(t * 0.009, -t * 0.012) + 0.4).g, c = T(w * 0.19 + float2(-t * 0.02, t * 0.017)).g;
                    half3 wn = normalize(half3((a - 0.5) * 0.9 + (c - 0.5) * 0.35, 1.6 / max(0.05, _Swell), (b - 0.5) * 0.9 - (c - 0.5) * 0.35));
                    n = normalize(lerp(n, wn, water));
                    half crest = a * b * 2.2;
                    half3 cW = alb * (0.86 + crest * 0.34) + half3(0.5, 0.9, 1) * T(w * 0.052 + float2(t * 0.006, 0)).r * T(w * 0.047 - float2(0, t * 0.007) + 0.5).r * 0.5;
                    half foam = wet > 0.02 ? smoothstep(0.62, 0.78, wet * 0.86 + sin(wet * 17 - t * 1.6) * 0.07 + (dB.g - 0.5) * 0.36) : saturate(surf);
                    base = lerp(base, lerp(cW, half3(1, 1, 1), foam * 0.85), water);
                    Light L = GetMainLight(); half3 hv = normalize(L.direction + v);
                    extra += L.color * pow(saturate(dot(wn, hv)), 180) * 1.3 * water * (1 - foam);
                    gloss = lerp(gloss, 0.35, water);
                }
                half3 col = OmxShade(base, n, v, 1, gloss, i.color.a, i.ws, 0.25) + extra;
                // big soft shadows drift over the ground: clouds, or whatever floats up there
                if (_OMX_Style.y > 0) { half cs = T(i.ws.xz * 0.0072 + _Time.y * float2(0.0042, 0.0027)).g; col *= 1 - _OMX_Style.y * smoothstep(0.46, 0.68, cs) * half3(1, 0.82, 0.66); }
                // light woven by the waves: brighter lines, slightly darker water between them
                if (_OMX_Caustic.a > 0) col *= 1 + _OMX_Caustic.rgb * (OmxCaustic(i.ws.xz) - 0.10) * (0.25 + 0.75 * OmxShadow(i.ws));
                return half4(OmxFogSea(col, i.ws), 1);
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
            V vs(A v) { V o; o.positionCS = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS), _LightDirection)); return o; }
            half4 fs(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
