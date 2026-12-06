#ifndef ARCTOON_RIM_LIGHT_INTERFACE_INCLUDED
#define ARCTOON_RIM_LIGHT_INTERFACE_INCLUDED

// Interface tier: screen-space rim light. Splits the light-invariant depth offset sample
// (SampleScreenSpaceRim) from the directional evaluation (EvaluateScreenSpaceRim) so
// _CameraDepthTexture is sampled at most once per pixel regardless of light count.
// Reads the per-material CBUFFER; include after the shader's CBUFFER.
// Requires: SurfaceSampling.hlsl (INPUT_PROP), Common.hlsl (SafeNormalize,
// TransformWorldToViewDir, GetTexelSizeWorldSpace, sampler_point_clamp, depth helpers).

struct ScreenSpaceRim
{
    float3 normalHVS;
    float factor;
};

float GetRimLightScale()
{
    return INPUT_PROP(_RimScale) * 12.5;
}

float GetRimLightWidth()
{
    return INPUT_PROP(_RimWidth) * 0.005;
}

float GetRimLightDepthBias()
{
    return INPUT_PROP(_RimDepthBias) * 0.1;
}

ScreenSpaceRim SampleScreenSpaceRim(Fragment fragment, Surface surface)
{
    ScreenSpaceRim rim;
    rim.normalHVS = float3(0.0, 0.0, 0.0);
    rim.factor = 0.0;
    if (GetRimLightScale() <= 0.0)
    {
        return rim;
    }

    rim.normalHVS = SafeNormalize(float3(surface.normalVS.x, surface.normalVS.y, 0.0));
    float width = GetRimLightWidth();
    float texelNum = width / GetTexelSizeWorldSpace(fragment.linearDepth);
    float2 offsetUV = fragment.screenUV + rim.normalHVS.xy * texelNum * rcp(_ScaledScreenParams.xy);
    float offsetBufferDepth = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sampler_point_clamp, offsetUV);
    float offsetBufferLinearDepth = IsOrthographicCamera()
                                        ? OrthographicDepthBufferToLinear(offsetBufferDepth)
                                        : LinearEyeDepth(offsetBufferDepth, _ZBufferParams);
    float bias = offsetBufferLinearDepth - fragment.linearDepth;
    rim.factor = step(GetRimLightDepthBias(), bias);
    return rim;
}

float3 EvaluateScreenSpaceRim(ScreenSpaceRim rim, Surface surface, float3 lightDirectionWS)
{
    if (rim.factor <= 0.0)
    {
        return 0.0;
    }

    float3 lightDirVS = SafeNormalize(TransformWorldToViewDir(lightDirectionWS));
    float3 lightDirHVS = SafeNormalize(float3(lightDirVS.x, lightDirVS.y, 0.0));
    float NdotLFactor = dot(rim.normalHVS, lightDirHVS) * 0.5 + 0.5;
    return GetRimLightScale() * rim.factor * NdotLFactor * surface.color;
}

#endif
