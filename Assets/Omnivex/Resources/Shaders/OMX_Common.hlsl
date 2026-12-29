// Omnivex — shared lighting for the glossy-toy look. One soft key light with a wide wrap, coloured sky / ground
// ambient, baked ambient occlusion, a tight and a broad highlight, a sky-coloured rim, and up to four cheap local
// lights (lures, blasts, boss cores) that every surface receives without URP's per-object light lists.
#ifndef OMX_COMMON_INCLUDED
#define OMX_COMMON_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

half4 _OMX_AmbSky;      // rgb
half4 _OMX_AmbGround;   // rgb
half4 _OMX_ShadeTint;   // rgb multiplied into shadow; a = shadow strength
half4 _OMX_RimCol;      // rgb, linear, intensity included
half4 _OMX_FogCol;      // rgb, a = most fog there can be
float4 _OMX_Focus;      // xyz = what the camera looks at, w = radius of the clear area
half4 _OMX_Under;       // coloured street glow near the ground (neon city): rgb, a = height
float4 _OMX_LightPos[4];// xyz, w = 1 / range
half4 _OMX_LightCol[4]; // rgb linear
half4 _OMX_Caustic;     // rgb linear, a = 1 while under water
half4 _OMX_Edge;        // what the picture is multiplied by away from the middle: rgb, a = how much
half4 _OMX_Style;       // x = dark contour on solid things (bright worlds), y = drifting cloud shade on the ground
TEXTURE2D(_OMX_Detail); SAMPLER(sampler_OMX_Detail);   // r caustic web, g soft clouds, b fine grain, a clumps

half3 OmxLin(half3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float OmxHash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }

half OmxNoise3(float3 x)
{
    float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(OmxHash(i), OmxHash(i + float3(1, 0, 0)), f.x), lerp(OmxHash(i + float3(0, 1, 0)), OmxHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(OmxHash(i + float3(0, 0, 1)), OmxHash(i + float3(1, 0, 1)), f.x), lerp(OmxHash(i + float3(0, 1, 1)), OmxHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

half OmxCaustic(float2 xz)
{
    float t = _Time.y * 0.045;
    float2 w = SAMPLE_TEXTURE2D(_OMX_Detail, sampler_OMX_Detail, xz * 0.021 + t * 0.35).gg - 0.5;
    half a = SAMPLE_TEXTURE2D(_OMX_Detail, sampler_OMX_Detail, xz * 0.074 + w * 0.10 + float2(t, t * 0.6)).r;
    half b = SAMPLE_TEXTURE2D(_OMX_Detail, sampler_OMX_Detail, xz * 0.061 - w * 0.12 + float2(-t * 0.7, t * 0.9) + 0.37).r;
    half c = min(a, b);
    // light gathers in patches: strong in some places, hardly there in others
    return c * c * (0.55 + 2.4 * saturate(w.x * 2.2 + 0.35));
}

half3 OmxLocalLights(float3 ws, half3 n)
{
    half3 sum = 0;
    UNITY_UNROLL for (int k = 0; k < 4; k++)
    {
        float3 d = _OMX_LightPos[k].xyz - ws; float q = dot(d, d) * _OMX_LightPos[k].w * _OMX_LightPos[k].w;
        half at = saturate(1 - q); at *= at;
        sum += _OMX_LightCol[k].rgb * at * saturate(dot(n, (half3)(d * rsqrt(max(1e-4, dot(d, d))))) * 0.6 + 0.4);
    }
    return sum;
}

/// The haze at the end of the view. A little of what is far away stays visible as a shape, and very far away there is only haze.
half3 OmxHaze(half3 col, float d)
{
    half f = saturate(d - 0.85); f = saturate(f * f * (3 - 2 * f));
    return lerp(col, _OMX_FogCol.rgb, max(f * _OMX_FogCol.a, saturate((d - 1.9) * 0.62) * step(0.01, _OMX_FogCol.a)));
}

half3 OmxFog(half3 col, float3 ws)
{
    float d = length(ws.xz - _OMX_Focus.xz) / max(1.0, _OMX_Focus.w);
    // the player's surroundings are the brightest place in the picture
    col *= lerp(half3(1, 1, 1), _OMX_Edge.rgb, smoothstep(0.22, 0.98, d) * _OMX_Edge.a);
    return OmxHaze(col, d);
}

/// The ground under water: away from the player it takes on the colour of the water. (Multiplying warm sand with blue only made it muddy.)
half3 OmxFogSea(half3 col, float3 ws)
{
    if (_OMX_Caustic.a < 0.5) return OmxFog(col, ws);
    float d = length(ws.xz - _OMX_Focus.xz) / max(1.0, _OMX_Focus.w);
    half lum = dot(col, half3(0.34, 0.52, 0.14));
    col = lerp(col, lerp(col * _OMX_Edge.rgb, lum * _OMX_Edge.rgb * 1.65, 0.72), smoothstep(0.24, 1.0, d) * _OMX_Edge.a);
    return OmxHaze(col, d);
}

half OmxShadow(float3 ws)
{
    Light L = GetMainLight(TransformWorldToShadowCoord(ws));
    return L.shadowAttenuation;
}

/// How far this thing keeps its own colours whatever the light of the world (the player's creature: teal must stay teal in a violet night). 0..1
static half OmxOwn = 0;
half3 OmxPlain(half3 light) { half m = max(light.r, max(light.g, light.b)); return lerp(light, m.xxx, OmxOwn); }

/// albedo linear, n and v unit. Returns lit colour without fog.
half3 OmxShade(half3 albedo, half3 n, half3 v, half ao, half gloss, half glow, float3 ws, half rimK)
{
    Light L = GetMainLight(TransformWorldToShadowCoord(ws)); L.color = OmxPlain(L.color);
    half ndl = dot(n, L.direction);
    half ndv = saturate(dot(n, v));
    // on bright ground a darker, richer edge draws the shape like a pencil line
    half ct = 1 - ndv; ct = saturate(ct * ct * 1.35) * _OMX_Style.x * saturate(rimK);
    albedo *= lerp(half3(1, 1, 1), albedo * 0.55 + 0.16, ct);
    half sh = lerp(1, L.shadowAttenuation, _OMX_ShadeTint.a);
    half wrap = smoothstep(-0.42, 0.85, ndl);
    half lit = wrap * (0.55 + 0.45 * ao);
    half3 key = L.color * lerp(_OMX_ShadeTint.rgb, half3(1, 1, 1), sh) * lit;
    half3 amb = OmxPlain(lerp(_OMX_AmbGround.rgb, _OMX_AmbSky.rgb, n.y * 0.5 + 0.5)) * ao;
    amb += _OMX_Under.rgb * exp2(-max(0, ws.y) * _OMX_Under.a) * (0.65 - 0.35 * n.y) * ao;
    half3 col = albedo * (key + amb + OmxLocalLights(ws, n) * (0.5 + 0.5 * ao));
    // light bleeding through the edge between lit and unlit: keeps colours juicy instead of grey
    half sss = saturate(1 - abs(ndl) * 1.6) * 0.30 * sh;
    col += albedo * sqrt(albedo + 1e-4) * L.color * sss;
    half3 h = normalize(L.direction + v); half ndh = saturate(dot(n, h));
    half spec = (pow(ndh, 90) * 1.25 * gloss + pow(ndh, 14) * 0.15) * gloss * sh * step(-0.1, ndl);
    col += L.color * spec;
    half fr = 1 - ndv; fr = fr * fr * fr;
    col += _OMX_RimCol.rgb * fr * (0.35 + 0.65 * saturate(n.y * 0.5 + 0.6)) * ao * rimK;
    // glossy things mirror a hint of sky
    col += _OMX_AmbSky.rgb * gloss * fr * 0.5 * ao;
    col += albedo * glow * 2.6;
    return col;
}
#endif
