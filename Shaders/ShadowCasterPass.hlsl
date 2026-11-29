#ifndef ARCTOON_SHADOW_CASTER_PASS_INCLUDED
#define ARCTOON_SHADOW_CASTER_PASS_INCLUDED

#include "Packages/com.arctoon.rendering.universal/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

float3 _LightDirection;
float3 _LightPosition;

struct AttributesSC
{
    float3 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 baseUV : TEXCOORD0;
    float4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct VaryingsSC
{
    float4 positionCS_SS : SV_POSITION;
    float2 baseUV : VAR_BASE_UV;
    float4 vertexColor : VAR_COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

float4 GetShadowPositionHClip(AttributesSC input)
{
    float3 positionWS = TransformObjectToWorld(input.positionOS);
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

    #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
    #else
    float3 lightDirectionWS = _LightDirection;
    #endif

    float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
    positionCS = ApplyShadowClamping(positionCS);
    return positionCS;
}

VaryingsSC ShadowCasterPassVertex(AttributesSC input)
{
    VaryingsSC output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    output.positionCS_SS = GetShadowPositionHClip(input);
    output.baseUV = TransformBaseUV(input.baseUV);
    output.vertexColor = input.color;
    return output;
}

void ShadowCasterPassFragment(VaryingsSC input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    InputConfig config = GET_SURFACE_INPUT_CONFIG_WITH_REGION(input.positionCS_SS, input.baseUV, input.vertexColor);
    float4 base = GetAlbedo(config);
    #if defined(_CLIPPING)
    clip(base.a - GetAlphaClip(config));
    #endif
    #if defined(_SHADOWS_DITHER)
    float dither = InterleavedGradientNoise(config.fragment.positionSS, 0);
    clip(base.a - dither);
    #endif
}

#endif
