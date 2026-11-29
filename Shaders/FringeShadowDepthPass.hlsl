#ifndef ARCTOON_FRINGE_SHADOW_DEPTH_PASS_INCLUDED
#define ARCTOON_FRINGE_SHADOW_DEPTH_PASS_INCLUDED

#include "Packages/com.arctoon.rendering.universal/ShaderLibrary/Common.hlsl"

struct AttributesFSD
{
    float3 positionOS : POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct VaryingsFSD
{
    float4 positionCS_SS : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

VaryingsFSD FringeShadowDepthPassVertex(AttributesFSD input)
{
    VaryingsFSD output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    float3 mainLightDirectionWS = normalize(GetMainLightDirection());
    float3 mainLightDirectionVS = normalize(TransformWorldToViewDir(mainLightDirectionWS));

    float3 positionVS = TransformWorldToView(TransformObjectToWorld(input.positionOS));
    float2 biasScale = GetFringeShadowBiasScale();
    positionVS.x -= mainLightDirectionVS.x * biasScale.x;
    positionVS.y -= mainLightDirectionVS.y * biasScale.y;
    output.positionCS_SS = TransformWViewToHClip(positionVS);

    return output;
}

void FringeShadowDepthPassFragment(VaryingsFSD input)
{
}

#endif
