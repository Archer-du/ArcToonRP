#ifndef ARCTOON_FORWARD_CORE_PASS_INCLUDED
#define ARCTOON_FORWARD_CORE_PASS_INCLUDED

// Shared vertex/fragment skeleton for the forward-lit pass of the core Toon shaders.
// Surface reconstruction is delegated to SurfaceAssembly.hlsl so DebugViewPass and downstream
// geometry passes stay bit-exact with ForwardCorePass. This file includes no lighting Impl on
// purpose, so the Impl stays selectable by include order.

#include "Packages/com.arctoon.rendering.universal/Shaders/SurfaceAssembly.hlsl"

float3 ToonComputeLighting(Surface surface, InputConfig config, BRDF brdf, GI gi)
{
    float3 finalColor = IndirectBRDF(surface, brdf, gi.diffuse, gi.specular);
    ToonLight mainLight = GetToonMainLight(surface, gi);
    if (HasMainLight(mainLight) && IsLightLayerMatching(mainLight.renderingLayerMask, surface.renderingLayerMask))
    {
        ScreenSpaceRim rim = SampleScreenSpaceRim(config.fragment, surface);
        finalColor += GetLighting(surface, config.fragment, brdf, mainLight, rim);
    }
    return finalColor;
}

float4 ForwardCoreFragment(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
    InputConfig config = GET_INPUT_CONFIG_WITH_REGION(input.positionCS_SS, input.baseUV.xy, input.vertexColor);
    ClipLOD(config.fragment, unity_LODFade.x);

    Surface surface = BuildSurface(input, isFrontFace, config);

    #if defined(_PREMULTIPLY_ALPHA)
    BRDF brdf = GetBRDF(surface, true);
    #else
    BRDF brdf = GetBRDF(surface);
    #endif
    GI gi = GetGI(GI_FRAGMENT_DATA(input), surface, brdf);

    float3 finalColor = ToonComputeLighting(surface, config, brdf, gi);
    finalColor += GetEmission(config);

    #if defined(_MATCAP)
    float3 matCapColor = GetMatCap(GetMatCapUV(config.baseUV, surface.normalVS));
    finalColor = BlendColor(finalColor, matCapColor, INPUT_PROP(_MatCapScale), INPUT_PROP(_MatCapBlendMode));
    #endif

    float outputAlpha = surface.alpha;
    #if defined(_FRINGE_EYE_PASS) && defined(_FRINGE_TRANSPARENT)
    outputAlpha = GetFringeTransparentScale();
    #endif

    return float4(finalColor, outputAlpha);
}

#endif
