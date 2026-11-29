#ifndef ARCTOON_DIRECTIONAL_LIGHT_INCLUDED
#define ARCTOON_DIRECTIONAL_LIGHT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.arctoon.rendering.universal/ShaderLibrary/Shadow.hlsl"
#include "Packages/com.arctoon.rendering.universal/ShaderLibrary/Surface.hlsl"
#include "Packages/com.arctoon.rendering.universal/ShaderLibrary/GI.hlsl"
#include "Packages/com.arctoon.rendering.universal/ShaderLibrary/Light/LightType.hlsl"

#define RECEIVE_SHADOWS_OFF 0
#define RECEIVE_SHADOWS_ALL 1
#define RECEIVE_SHADOWS_SCENE_ONLY 2
#define RECEIVE_SHADOWS_SELF_ONLY 3

int _DirectionalLightCount;

CBUFFER_START(ArcToonDirectionalLights)
    float4 _DirectionalLightDirections[4];
    float4 _DirectionalLightColors[4];
CBUFFER_END

Light GetDirectionalLight(int lightIndex, Surface surface, GI gi)
{
    Light light;
    light.isMainLight = lightIndex == 0;
    light.color = _DirectionalLightColors[lightIndex].rgb;

    float4 direction = _DirectionalLightDirections[lightIndex];
    light.directionWS = normalize(direction.xyz);
    light.renderingLayerMask = asuint(direction.w);

    light.distanceAttenuation = 1.0;
    light.shadowAttenuation = 1.0;
    light.sceneShadowAttenuation = 1.0;

    #if defined(_RECEIVE_SHADOWS) && (defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE) || defined(_MAIN_LIGHT_SHADOWS_SCREEN))
    if (lightIndex == 0 && surface.receiveShadows != RECEIVE_SHADOWS_OFF)
    {
        bool receiveScene = surface.receiveShadows == RECEIVE_SHADOWS_ALL || surface.receiveShadows == RECEIVE_SHADOWS_SCENE_ONLY;
        bool receiveSelf = surface.receiveShadows == RECEIVE_SHADOWS_ALL || surface.receiveShadows == RECEIVE_SHADOWS_SELF_ONLY;

        int perObjectIndex;
        if (FindPerObjectShadowCaster(surface.perObjectCasterID, perObjectIndex))
        {
            half4 shadowParams = GetMainLightShadowParams();
            half shadowFade = GetMainLightShadowFade(surface.positionWS);
            half sceneRealtime = half(1.0);
            if (receiveScene)
            {
                sceneRealtime = SampleSceneOnlyMainLightRealtimeShadow(surface.positionWS);
            }

            half selfRealtime = half(1.0);
            // Skip per-object filter taps when self shadow is disabled or already occluded by scene shadow.
            if (receiveSelf && (!receiveScene || sceneRealtime > (half(1.0) - shadowParams.x) + half(0.001)))
            {
                float4 tileBounds = _PerObjectShadowTileBounds[perObjectIndex];
                float3 positionSTS = mul(_PerObjectShadowMatrices[perObjectIndex], float4(surface.positionWS, 1.0)).xyz;
                selfRealtime = FilterPerObjectShadow(positionSTS, tileBounds.xyz, shadowParams);
            }

            if (receiveScene)
            {
                #ifdef CALCULATE_BAKED_SHADOWS
                    half bakedShadow = BakedShadow(gi.shadowMask.shadows, _MainLightOcclusionProbes, shadowParams);
                #else
                    half bakedShadow = half(1.0);
                #endif

                half combinedRealtime = min(sceneRealtime, selfRealtime);
                light.sceneShadowAttenuation = MixRealtimeAndBakedShadows(sceneRealtime, bakedShadow, shadowFade);
                light.shadowAttenuation = MixRealtimeAndBakedShadows(combinedRealtime, bakedShadow, shadowFade);
            }
            else
            {
                light.sceneShadowAttenuation = 1.0;
                light.shadowAttenuation = lerp(selfRealtime, half(1.0), shadowFade);
            }
        }
        else if (receiveScene)
        {
            float4 shadowCoord = TransformWorldToShadowCoord(surface.positionWS);
            half unifiedShadow = MainLightShadow(shadowCoord, surface.positionWS, gi.shadowMask.shadows, _MainLightOcclusionProbes);
            light.sceneShadowAttenuation = unifiedShadow;
            light.shadowAttenuation = unifiedShadow;
        }
    }
    #endif

    return light;
}

#endif
