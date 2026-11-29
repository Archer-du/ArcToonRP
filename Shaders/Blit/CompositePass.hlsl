#ifndef ARCTOON_COMPOSITE_INCLUDED
#define ARCTOON_COMPOSITE_INCLUDED

TEXTURE2D(_AccumulateRGBA);
TEXTURE2D(_AccumulateComplexity);

float4 WeightedAverageCompositePassFragment(Varyings_Default input) : SV_TARGET
{
    float4 accumulateRGBA = SAMPLE_TEXTURE2D(_AccumulateRGBA, sampler_point_clamp, input.screenUV);
    float revealage = SAMPLE_TEXTURE2D(_AccumulateComplexity, sampler_point_clamp, input.screenUV).r;

    float3 overlayColor = float3(accumulateRGBA.rgb / max(accumulateRGBA.a, 1e-5));
    float overlayAlpha = 1 - revealage;
    return float4(overlayColor, overlayAlpha);
}

TEXTURE2D(_OpaqueColorBuffer);
TEXTURE2D(_DepthPeelingClip0);
TEXTURE2D(_DepthPeelingClip1);
TEXTURE2D(_DepthPeelingClip2);
TEXTURE2D(_DepthPeelingClip3);

int _PeelingLayerIndex;

float4 SampleDepthPeelingClip(float2 screenUV, int layer)
{
    float4 color = SAMPLE_TEXTURE2D(_DepthPeelingClip0, sampler_point_clamp, screenUV);
    if (layer == 1)
        color = SAMPLE_TEXTURE2D(_DepthPeelingClip1, sampler_point_clamp, screenUV);
    else if (layer == 2)
        color = SAMPLE_TEXTURE2D(_DepthPeelingClip2, sampler_point_clamp, screenUV);
    else if (layer >= 3)
        color = SAMPLE_TEXTURE2D(_DepthPeelingClip3, sampler_point_clamp, screenUV);
    return color;
}

float4 DepthPeelingCompositePassFragment(Varyings_Default input) : SV_TARGET
{
    float4 accumulateColor = SAMPLE_TEXTURE2D(_OpaqueColorBuffer, sampler_point_clamp, input.screenUV);
    for (int k = 0; k < _PeelingLayerIndex + 1; k++)
    {
        // from back to front
        float4 frontColor = SampleDepthPeelingClip(input.screenUV, _PeelingLayerIndex - k);
        accumulateColor = accumulateColor * (1 - frontColor.a) + frontColor * frontColor.a;
        accumulateColor.a = 1;
    }
    return accumulateColor;
}

#endif
