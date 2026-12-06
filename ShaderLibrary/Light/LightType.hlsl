#ifndef ARCTOON_LIGHT_TYPE_INCLUDED
#define ARCTOON_LIGHT_TYPE_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonLighting.hlsl"

struct ToonLight
{
    float3 color;
    float3 directionWS;
    float shadowAttenuation;
    float sceneShadowAttenuation;
    float distanceAttenuation;
    uint renderingLayerMask;

    bool IsValid()
    {
        return any(color > 0.0);
    }
};

bool IsLightLayerMatching(uint lightLayerMask, uint meshRenderingLayers)
{
    #ifdef _LIGHT_LAYERS
        return IsMatchingLightLayer(lightLayerMask, meshRenderingLayers);
    #else
        return true;
    #endif
}

#endif
