#ifndef ARCTOON_TOON_LIGHTING_INCLUDED
#define ARCTOON_TOON_LIGHTING_INCLUDED

// Library tier: CBUFFER-free lighting math. The CBUFFER-derived toon assembly
// (ToonSpecularStrength / GF2FaceSpecularStrength / toon IncomingLight / ToonDirectBRDF /
// GetLighting) lives in Shaders/Assembly/ToonLightingAssembly.hlsl.
// Global constant buffers (light data, camera textures) are not per-material CBUFFER and
// are allowed here.

#include "Packages/com.arctoon.rendering.universal/ShaderLibrary/SigmoidRamp.hlsl"
#include "Packages/com.arctoon.rendering.universal/ShaderLibrary/LinearPartition.hlsl"
#include "Packages/com.arctoon.rendering.universal/ShaderLibrary/BRDF.hlsl"
#include "Packages/com.arctoon.rendering.universal/ShaderLibrary/Light/DirectionalLight.hlsl"
#include "Packages/com.arctoon.rendering.universal/ShaderLibrary/GI.hlsl"

float3 GetMainLightDirection()
{
    if (_DirectionalLightCount <= 0) return 1.0;
    return normalize(_DirectionalLightDirections[0].xyz);
}

bool RenderingLayersOverlap(Surface surface, Light light)
{
    return light.renderingLayerMask == 0 ||
        (surface.renderingLayerMask & light.renderingLayerMask) != 0;
}

float MinimalCookTorranceSpecularTerm(Surface surface, BRDF brdf, Light light)
{
    float3 h = SafeNormalize(light.directionWS + surface.viewDirectionWS);
    float nh2 = Square(saturate(dot(surface.normalWS, h)));
    float lh2 = Square(saturate(dot(light.directionWS, h)));
    float r2 = Square(brdf.roughness);
    float d2 = Square(nh2 * (r2 - 1.0) + 1.00001);
    float normalization = brdf.roughness * 4.0 + 2.0;
    return r2 / (d2 * max(0.1, lh2) * normalization);
}

float3 IndirectBRDF(Surface surface, BRDF brdf, float3 diffuse, float3 specular)
{
    float fresnelStrength = surface.fresnelStrength *
        Pow4(1.0 - saturate(dot(surface.normalWS, surface.viewDirectionWS)));
    float3 reflection = specular * lerp(brdf.specular, brdf.fresnel, fresnelStrength);
    reflection /= brdf.roughness * brdf.roughness + 1.0;
    return (diffuse * brdf.diffuse + reflection) * surface.occlusion;
}

#endif
