#ifndef HJH_CAVE_COMMON_INCLUDED
#define HJH_CAVE_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float CaveHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float CaveNoise(float3 p)
{
    float3 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(CaveHash(i), CaveHash(i + float3(1, 0, 0)), f.x),
                     lerp(CaveHash(i + float3(0, 1, 0)), CaveHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(CaveHash(i + float3(0, 0, 1)), CaveHash(i + float3(1, 0, 1)), f.x),
                     lerp(CaveHash(i + float3(0, 1, 1)), CaveHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

void CaveShade(Light light, float3 n, float3 view, float wrapAmount, float specPower, inout float3 diffuse, inout float3 spec)
{
    float atten = light.distanceAttenuation * light.shadowAttenuation;
    float wrap = saturate((dot(n, light.direction) + wrapAmount) / (1.0 + wrapAmount));
    diffuse += light.color * atten * wrap;
    float3 h = normalize(light.direction + view);
    spec += light.color * atten * pow(saturate(dot(n, h)), specPower);
}

void CaveLights(float3 positionWS, float4 positionCS, float3 n, float3 view, float wrapAmount, float specPower, out float3 diffuse, out float3 spec)
{
    diffuse = SampleSH(n);
    spec = 0;
    CaveShade(GetMainLight(TransformWorldToShadowCoord(positionWS)), n, view, wrapAmount, specPower, diffuse, spec);
    #if defined(_ADDITIONAL_LIGHTS)
        InputData inputData = (InputData)0;
        inputData.positionWS = positionWS;
        inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
        #if USE_CLUSTER_LIGHT_LOOP
        [loop] for (uint d = 0; d < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); d++)
            CaveShade(GetAdditionalLight(d, positionWS), n, view, wrapAmount, specPower, diffuse, spec);
        #endif
        uint count = GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(count)
            CaveShade(GetAdditionalLight(lightIndex, positionWS), n, view, wrapAmount, specPower, diffuse, spec);
        LIGHT_LOOP_END
    #endif
}

#endif
