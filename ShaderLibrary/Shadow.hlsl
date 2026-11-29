#ifndef ARCTOON_SHADOW_INCLUDED
#define ARCTOON_SHADOW_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

#define MAX_PER_OBJECT_SHADOW_CASTERS 16

TEXTURE2D_SHADOW(_SceneOnlyMainLightShadowmap);
TEXTURE2D_SHADOW(_PerObjectShadowAtlas);

int _PerObjectShadowCasterCount;
float4 _PerObjectAtlasSize;
float4x4 _PerObjectShadowMatrices[MAX_PER_OBJECT_SHADOW_CASTERS];
float4 _PerObjectShadowTileBounds[MAX_PER_OBJECT_SHADOW_CASTERS];

bool FindPerObjectShadowCaster(float casterID, out int casterIndex)
{
    casterIndex = -1;
    if (casterID <= 0.0 || _PerObjectShadowCasterCount <= 0)
    {
        return false;
    }

    int count = min(_PerObjectShadowCasterCount, MAX_PER_OBJECT_SHADOW_CASTERS);
    for (int i = 0; i < count; i++)
    {
        if (abs(_PerObjectShadowTileBounds[i].w - casterID) <= 0.01)
        {
            casterIndex = i;
            return true;
        }
    }

    return false;
}

half SampleSceneOnlyMainLightRealtimeShadow(float3 positionWS)
{
    #if !defined(MAIN_LIGHT_CALCULATE_SHADOWS)
        return half(1.0);
    #endif

    #ifdef _MAIN_LIGHT_SHADOWS_CASCADE
        half cascadeIndex = ComputeCascadeIndex(positionWS);
    #else
        half cascadeIndex = half(0.0);
    #endif

    float4 shadowCoord = float4(mul(_MainLightWorldToShadow[cascadeIndex], float4(positionWS, 1.0)).xyz, 0.0);
    return SampleShadowmap(
        TEXTURE2D_ARGS(_SceneOnlyMainLightShadowmap, sampler_LinearClampCompare),
        shadowCoord,
        GetMainLightShadowSamplingData(),
        GetMainLightShadowParams(),
        false);
}

half SamplePerObjectShadowClamped(float3 positionSTS, float3 bounds)
{
    positionSTS.xy = clamp(positionSTS.xy, bounds.xy, bounds.xy + bounds.z);
    return SAMPLE_TEXTURE2D_SHADOW(_PerObjectShadowAtlas, sampler_LinearClampCompare, positionSTS);
}

half FilterPerObjectShadowTent3x3(float3 positionSTS, float3 bounds)
{
    real fetchesWeights[4];
    real2 fetchesUV[4];
    SampleShadow_ComputeSamples_Tent_3x3(_PerObjectAtlasSize, positionSTS.xy, fetchesWeights, fetchesUV);
    half attenuation = half(0.0);
    UNITY_UNROLL
    for (int i = 0; i < 4; i++)
    {
        attenuation += half(fetchesWeights[i]) * SamplePerObjectShadowClamped(float3(fetchesUV[i].xy, positionSTS.z), bounds);
    }
    return attenuation;
}

half FilterPerObjectShadowTent5x5(float3 positionSTS, float3 bounds)
{
    float fetchesWeights[9];
    float2 fetchesUV[9];
    SampleShadow_ComputeSamples_Tent_Filter_5x5(float, _PerObjectAtlasSize, positionSTS.xy, fetchesWeights, fetchesUV);
    half attenuation = half(0.0);
    UNITY_UNROLL
    for (int i = 0; i < 9; i++)
    {
        attenuation += half(fetchesWeights[i]) * SamplePerObjectShadowClamped(float3(fetchesUV[i].xy, positionSTS.z), bounds);
    }
    return attenuation;
}

half FilterPerObjectShadowTent7x7(float3 positionSTS, float3 bounds)
{
    float fetchesWeights[16];
    float2 fetchesUV[16];
    SampleShadow_ComputeSamples_Tent_Filter_7x7(float, _PerObjectAtlasSize, positionSTS.xy, fetchesWeights, fetchesUV);
    half attenuation = half(0.0);
    UNITY_UNROLL
    for (int i = 0; i < 16; i++)
    {
        attenuation += half(fetchesWeights[i]) * SamplePerObjectShadowClamped(float3(fetchesUV[i].xy, positionSTS.z), bounds);
    }
    return attenuation;
}

half FilterPerObjectShadow(float3 positionSTS, float3 bounds, half4 shadowParams)
{
    half attenuation;

    #if defined(_SHADOWS_SOFT_HIGH)
        attenuation = FilterPerObjectShadowTent7x7(positionSTS, bounds);
    #elif defined(_SHADOWS_SOFT_MEDIUM)
        attenuation = FilterPerObjectShadowTent5x5(positionSTS, bounds);
    #elif defined(_SHADOWS_SOFT_LOW)
        attenuation = FilterPerObjectShadowTent3x3(positionSTS, bounds);
    #elif defined(_SHADOWS_SOFT)
        if (shadowParams.y > SOFT_SHADOW_QUALITY_OFF)
        {
            if (shadowParams.y == SOFT_SHADOW_QUALITY_LOW)
            {
                attenuation = FilterPerObjectShadowTent3x3(positionSTS, bounds);
            }
            else if (shadowParams.y == SOFT_SHADOW_QUALITY_MEDIUM)
            {
                attenuation = FilterPerObjectShadowTent5x5(positionSTS, bounds);
            }
            else
            {
                attenuation = FilterPerObjectShadowTent7x7(positionSTS, bounds);
            }
        }
        else
        {
            attenuation = SamplePerObjectShadowClamped(positionSTS, bounds);
        }
    #else
        attenuation = SamplePerObjectShadowClamped(positionSTS, bounds);
    #endif

    return LerpWhiteTo(attenuation, shadowParams.x);
}

#endif
