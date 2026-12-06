#ifndef ARCTOON_HEAD_SPACE_INTERFACE_INCLUDED
#define ARCTOON_HEAD_SPACE_INTERFACE_INCLUDED

// Interface tier: per-character head coordinate basis getters and procedural ellipsoid normal.
// Driven by CharacterRenderContext via MaterialPropertyBlock; include after UnityPerMaterial CBUFFER.
// Requires: SurfaceSampling.hlsl (INPUT_PROP), Common.hlsl (SafeNormalize).

float3 GetHeadCenterWS()
{
    return INPUT_PROP(_HeadCenterWS).xyz;
}

bool HasValidHeadFrame()
{
    return INPUT_PROP(_HeadCenterWS).w > 0.5;
}

float3 GetHeadRightWS()
{
    return INPUT_PROP(_HeadRightWS).xyz;
}

float3 GetHeadUpWS()
{
    return INPUT_PROP(_HeadUpWS).xyz;
}

float3 GetHeadForwardWS()
{
    return INPUT_PROP(_HeadForwardWS).xyz;
}

float3 GetHeadEllipsoidInvRadiiSq()
{
    return float3(
        INPUT_PROP(_HeadRightWS).w,
        INPUT_PROP(_HeadUpWS).w,
        INPUT_PROP(_HeadForwardWS).w);
}

// Evaluates the outward surface normal of the character's head proxy ellipsoid at positionWS.
// Returns zero vector when no valid CharacterRenderContext head frame is bound.
float3 ComputeHeadEllipsoidNormalWS(float3 positionWS)
{
    float3 rightWS = GetHeadRightWS();
    float3 upWS = GetHeadUpWS();
    float3 forwardWS = GetHeadForwardWS();
    float3 rel = positionWS - GetHeadCenterWS();
    float3 localPos = float3(
        dot(rel, rightWS),
        dot(rel, upWS),
        dot(rel, forwardWS));
    float3 localGrad = localPos * GetHeadEllipsoidInvRadiiSq();
    return SafeNormalize(
        localGrad.x * rightWS +
        localGrad.y * upWS +
        localGrad.z * forwardWS);
}

#endif
