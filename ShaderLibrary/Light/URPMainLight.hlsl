#ifndef ARCTOON_URP_MAIN_LIGHT_INCLUDED
#define ARCTOON_URP_MAIN_LIGHT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
#include "Packages/com.arctoon.rendering.universal/ShaderLibrary/Surface.hlsl"
#include "Packages/com.arctoon.rendering.universal/ShaderLibrary/Light/LightType.hlsl"

Light GetToonMainLight(Surface surface)
{
    Light light;
    light.isMainLight = true;
    light.color = _MainLightColor.rgb;
    light.directionWS = normalize(_MainLightPosition.xyz);
    light.distanceAttenuation = 1.0;
    light.renderingLayerMask = _MainLightLayerMask;
    light.shadowAttenuation = 1.0;
    light.sceneShadowAttenuation = 1.0;

    #if defined(_RECEIVE_SHADOWS) && (defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE) || defined(_MAIN_LIGHT_SHADOWS_SCREEN))
    float4 shadowCoord = TransformWorldToShadowCoord(surface.positionWS);
    light.shadowAttenuation = MainLightRealtimeShadow(shadowCoord);
    light.sceneShadowAttenuation = light.shadowAttenuation;
    #endif

    return light;
}

#endif
