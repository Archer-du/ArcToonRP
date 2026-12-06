#ifndef ARCTOON_LIGHT_TYPE_INCLUDED
#define ARCTOON_LIGHT_TYPE_INCLUDED

struct ToonLight
{
    float3 color;
    float3 directionWS;
    float shadowAttenuation;
    float sceneShadowAttenuation;
    float distanceAttenuation;
    uint renderingLayerMask;
};

#endif
