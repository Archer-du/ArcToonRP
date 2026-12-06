#ifndef ARCTOON_ADDITIONAL_LIGHT_INCLUDED
#define ARCTOON_ADDITIONAL_LIGHT_INCLUDED

// Forward+ (cluster light loop) additional light access channel.
// Self-contained: depends only on URP Core and RealtimeLights so fullscreen deferred passes,
// forward transparent passes, and DebugView can include it without Surface or GI dependencies.
// Requires _CLUSTER_LIGHT_LOOP (and optionally _ADDITIONAL_LIGHT_SHADOWS, _SHADOWS_SOFT*, _LIGHT_LAYERS).

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"

bool IsAdditionalLightLayerMatching(uint lightLayerMask, uint meshRenderingLayers)
{
    #ifdef _LIGHT_LAYERS
        return IsMatchingLightLayer(lightLayerMask, meshRenderingLayers);
    #else
        return true;
    #endif
}

// Evaluates a single URP additional light by absolute buffer index with realtime shadow attenuation.
Light GetClusterAdditionalLight(uint lightIndex, float3 positionWS, half4 shadowMask)
{
    return GetAdditionalLight(lightIndex, positionWS, shadowMask);
}

// Evaluates a single URP additional light by absolute buffer index without sampling shadow maps.
Light GetClusterAdditionalLightUnshadowed(uint lightIndex, float3 positionWS)
{
    return GetAdditionalLight(lightIndex, positionWS);
}

#if USE_CLUSTER_LIGHT_LOOP
    // Iterates all Forward+ additional directional lights, then clustered punctual lights.
    // normalizedScreenSpaceUV must come from GetNormalizedScreenSpaceUV(positionCS).
    // Exposes `uint lightIndex` (absolute index into URP additional light buffers) inside the loop body.
    #define FOR_EACH_CLUSTER_ADDITIONAL_LIGHT_BEGIN(normalizedScreenSpaceUV, positionWS) \
    { \
        uint _fpDirLightLimit = min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); \
        ClusterIterator _fpClusterIt = ClusterInit((normalizedScreenSpaceUV), (positionWS), 0); \
        uint _fpDirIdx = 0u; \
        uint lightIndex = 0u; \
        [loop] while (true) \
        { \
            if (_fpDirIdx < _fpDirLightLimit) \
            { \
                lightIndex = _fpDirIdx++; \
            } \
            else \
            { \
                uint _fpClusterIdx; \
                if (!ClusterNext(_fpClusterIt, _fpClusterIdx)) \
                { \
                    break; \
                } \
                lightIndex = _fpClusterIdx + URP_FP_DIRECTIONAL_LIGHTS_COUNT; \
            } \
            CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK

    #define FOR_EACH_CLUSTER_ADDITIONAL_LIGHT_END \
        } \
    }
#else
    #define FOR_EACH_CLUSTER_ADDITIONAL_LIGHT_BEGIN(normalizedScreenSpaceUV, positionWS) \
    { \
        uint lightIndex = 0u; \
        if (false) \
        {

    #define FOR_EACH_CLUSTER_ADDITIONAL_LIGHT_END \
        } \
    }
#endif

#endif
