#ifndef ARCTOON_FACE_PROXY_INTERFACE_INCLUDED
#define ARCTOON_FACE_PROXY_INTERFACE_INCLUDED

// Interface tier: procedural face ellipsoid proxy normal mask and blending.
// Included only by ToonFace after UnityPerMaterial CBUFFER and HeadSpaceInterface.hlsl.
// Requires: SurfaceSampling.hlsl (INPUT_PROP), RegionID.hlsl (REGION_PROP_*),
// Common.hlsl (SelectChannel, SafeNormalize, sampler_linear_clamp), HeadSpaceInterface.hlsl.

TEXTURE2D(_FaceProxyMask);

REGION_PROP_DEFINE_GETTER(float, _FaceProxyRegionEnabled)

bool GetFaceProxyRegionEnabled(int regionIndex)
{
    return REGION_PROP_GET(float, _FaceProxyRegionEnabled, regionIndex) > 0.5;
}

float GetFaceProxyWeight(Surface surface)
{
    #if defined(_FACE_PROXY_ELLIPSOID)
    if (!GetFaceProxyRegionEnabled(surface.regionIndex))
    {
        return 0.0;
    }

    float weight = saturate(INPUT_PROP(_FaceProxyStrength));
    #if defined(_FACE_PROXY_MASK)
    float2 maskUV = surface.GetUV(INPUT_PROP(_FaceProxyMaskUV));
    float4 maskSample = SAMPLE_TEXTURE2D(_FaceProxyMask, sampler_linear_clamp, maskUV);
    weight *= SelectChannel(maskSample, INPUT_PROP(_FaceProxyMaskChannel));
    #endif
    return saturate(weight);
    #else
    return 0.0;
    #endif
}

void ApplyFaceProxyNormal(inout Surface surface)
{
    #if defined(_FACE_PROXY_ELLIPSOID)
    float weight = GetFaceProxyWeight(surface);
    surface.faceProxyWeight = weight;
    if (weight > 0.0)
    {
        float3 proxyNormalWS = ComputeHeadEllipsoidNormalWS(surface.positionWS);
        surface.normalWS = SafeNormalize(lerp(surface.normalWS, proxyNormalWS, weight));
        surface.normalVS = SafeNormalize(TransformWorldToViewNormal(surface.normalWS));
    }
    #endif
}

#endif
