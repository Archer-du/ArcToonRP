#ifndef ARCTOON_FRAGMENT_INCLUDED
#define ARCTOON_FRAGMENT_INCLUDED

TEXTURE2D(_CameraDepthTexture);
TEXTURE2D(_FringeShadowDepthTexture);

struct Fragment
{
    float2 positionSS;
    float2 screenUV;
    float depth;
    float linearDepth;
    float bufferDepth;
    float bufferLinearDepth;
};

struct InputConfig
{
    Fragment fragment;
    float2 baseUV;
    int regionIndex;
};

bool IsOrthographicCamera()
{
    return unity_OrthoParams.w;
}

float OrthographicDepthBufferToLinear(float rawDepth)
{
    #if UNITY_REVERSED_Z
    rawDepth = 1.0 - rawDepth;
    #endif
    return (_ProjectionParams.z - _ProjectionParams.y) * rawDepth + _ProjectionParams.y;
}

float2 GetScreenUV(float4 positionSS)
{
    return positionSS.xy / _ScaledScreenParams.xy;
}

float GetLinearDepth(float4 positionSS)
{
    return IsOrthographicCamera() ? OrthographicDepthBufferToLinear(positionSS.z) : positionSS.w;
}

Fragment GetSurfaceFragment(float4 positionSS)
{
    Fragment fragment;
    fragment.positionSS = positionSS.xy;
    fragment.screenUV = GetScreenUV(positionSS);
    fragment.depth = positionSS.z;
    fragment.linearDepth = GetLinearDepth(positionSS);
    fragment.bufferDepth = 0.0;
    fragment.bufferLinearDepth = 0.0;
    return fragment;
}

Fragment GetFragment(float4 positionSS)
{
    Fragment fragment = GetSurfaceFragment(positionSS);
    fragment.bufferDepth = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sampler_point_clamp, fragment.screenUV);
    fragment.bufferLinearDepth = IsOrthographicCamera()
        ? OrthographicDepthBufferToLinear(fragment.bufferDepth)
        : LinearEyeDepth(fragment.bufferDepth, _ZBufferParams);
    return fragment;
}

float SampleFringeShadow(Fragment fragment)
{
    float rawDepth = SAMPLE_DEPTH_TEXTURE(_FringeShadowDepthTexture, sampler_point_clamp, fragment.screenUV);
    #if UNITY_REVERSED_Z
    if (rawDepth <= 0.0)
        return 0.0;
    #else
    if (rawDepth >= 1.0)
        return 0.0;
    #endif
    float fringeLinearDepth = IsOrthographicCamera()
        ? OrthographicDepthBufferToLinear(rawDepth)
        : LinearEyeDepth(rawDepth, _ZBufferParams);
    return fragment.linearDepth > fringeLinearDepth ? 1.0 : 0.0;
}

#endif
