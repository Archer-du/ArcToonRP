#ifndef ARCTOON_SURFACE_ASSEMBLY_INCLUDED
#define ARCTOON_SURFACE_ASSEMBLY_INCLUDED

// Shared vertex input/output structs, vertex shader, and surface reconstruction used by
// ForwardCorePass, DebugViewPass, and downstream geometry passes so surface normals and
// material channels stay bit-exact across passes.

struct Attributes
{
    float3 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 tangentOS : TANGENT;
    float2 baseUV : TEXCOORD0;
    float2 UV1 : TEXCOORD1;
    float4 vertexColor : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    GI_ATTRIBUTES_DATA
};

struct Varyings
{
    float4 positionCS_SS : SV_POSITION;
    float3 positionWS : VAR_POSITION;
    float3 normalWS : VAR_NORMAL_WS;
    float3 normalVS : VAR_NORMAL_VS;
    float4 tangentWS : VAR_TANGENT;
    float2 baseUV : VAR_BASE_UV;
    float2 UV1 : VAR_UV1;
    float4 vertexColor : VAR_VERTEX_COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    GI_VARYINGS_DATA
};

Varyings ForwardCoreVertex(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    TRANSFER_GI_DATA(input, output);
    output.positionWS = TransformObjectToWorld(input.positionOS);
    output.positionCS_SS = TransformWorldToHClip(output.positionWS);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.normalVS = TransformWorldToViewNormal(output.normalWS);
    output.tangentWS = TransformObjectToWorldTangent(input.tangentOS);
    output.baseUV = TransformBaseUV(input.baseUV);
    output.UV1 = input.UV1;
    output.vertexColor = input.vertexColor;
    return output;
}

Surface BuildSurface(Varyings input, bool isFrontFace, InputConfig config)
{
    Surface surface;
    ZERO_INITIALIZE(Surface, surface)
    surface.regionIndex = config.regionIndex;
    surface.positionWS = input.positionWS;
    surface.UV = float4(input.baseUV.xy, input.UV1.xy);

    float faceSign = isFrontFace ? 1.0 : -1.0;
    float3 geometryNormalWS = SafeNormalize(input.normalWS) * faceSign;
    surface.interpolatedNormalWS = geometryNormalWS;

    #if defined(_NORMAL_MAP) || defined(_EYE_REFRACTION)
    float3x3 tangentToWorld = CreateTangentToWorld(input.normalWS, input.tangentWS.xyz, input.tangentWS.w);
    #endif

    #if defined(_NORMAL_MAP)
    surface.normalWS = SafeNormalize(mul(GetNormalTS(config), tangentToWorld)) * faceSign;
    surface.normalVS = SafeNormalize(TransformWorldToViewNormal(surface.normalWS));
    #else
    surface.normalWS = geometryNormalWS;
    surface.normalVS = SafeNormalize(input.normalVS) * faceSign;
    #endif

    #if defined(_TANGENT_SHIFT_MAP)
        #if defined(_NORMAL_MAP)
        surface.bitangentWS = tangentToWorld[2];
        #else
        float bitangentSign = input.tangentWS.w * GetOddNegativeScale();
        surface.bitangentWS = cross(input.normalWS, input.tangentWS.xyz) * bitangentSign;
        #endif
    #endif

    #if defined(_FACE_PROXY_ELLIPSOID)
    ApplyFaceProxyNormal(surface);
    #endif

    surface.linearDepth = -TransformWorldToView(input.positionWS).z;
    surface.viewDirectionWS = SafeNormalize(_WorldSpaceCameraPos - input.positionWS);

    surface.metallic = GetMetallic(config);
    surface.roughness = GetRoughness(config);
    surface.occlusion = GetOcclusion(config);
    surface.fresnelStrength = GetFresnel(config);
    surface.dither = InterleavedGradientNoise(config.fragment.positionSS, 0);
    surface.renderingLayerMask = asuint(unity_RenderingLayer.x);
    surface.perObjectCasterID = GetPerObjectShadowCasterID();
    surface.receiveShadows = GetReceiveShadows();

    #if defined(_EYE_REFRACTION)
    float4 albedo = GetAlbedo(GetParallaxRefractionUV(config.baseUV, surface.viewDirectionWS, tangentToWorld));
    #else
    float4 albedo = GetAlbedo(config);
    #endif
    #if defined(_CLIPPING)
    clip(albedo.a - GetAlphaClip(config));
    #endif
    surface.color = albedo.rgb;
    surface.alpha = albedo.a;

    return surface;
}

#endif
