#ifndef ARCTOON_DEBUG_VIEW_PASS_INCLUDED
#define ARCTOON_DEBUG_VIEW_PASS_INCLUDED

// Shared surface-level debug visualization pass for Toon shaders.
// Reuses SurfaceAssembly.hlsl so normal maps, face proxy normals, and region IDs match
// ForwardCorePass bit-for-bit without compiling any lighting, shadow, or GI variants.

#include "Packages/com.arctoon.rendering.universal/Shaders/SurfaceAssembly.hlsl"

#define DEBUG_VIEW_MODE_GEOMETRY_NORMAL_WS 1
#define DEBUG_VIEW_MODE_SHADING_NORMAL_WS  2
#define DEBUG_VIEW_MODE_FACE_PROXY_WEIGHT  3
#define DEBUG_VIEW_MODE_REGION_ID          4
#define DEBUG_VIEW_MODE_VERTEX_COLOR_RGB   5
#define DEBUG_VIEW_MODE_VERTEX_COLOR_R     6
#define DEBUG_VIEW_MODE_VERTEX_COLOR_G     7
#define DEBUG_VIEW_MODE_VERTEX_COLOR_B     8
#define DEBUG_VIEW_MODE_VERTEX_COLOR_A     9

int _DebugViewMode;

float4 DebugViewFragment(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
    InputConfig config = GET_SURFACE_INPUT_CONFIG_WITH_REGION(input.positionCS_SS, input.baseUV.xy, input.vertexColor);
    ClipLOD(config.fragment, unity_LODFade.x);

    Surface surface = BuildSurface(input, isFrontFace, config);

    if (_DebugViewMode == DEBUG_VIEW_MODE_GEOMETRY_NORMAL_WS)
    {
        return float4(surface.interpolatedNormalWS * 0.5 + 0.5, 1.0);
    }

    if (_DebugViewMode == DEBUG_VIEW_MODE_SHADING_NORMAL_WS)
    {
        return float4(surface.normalWS * 0.5 + 0.5, 1.0);
    }

    if (_DebugViewMode == DEBUG_VIEW_MODE_FACE_PROXY_WEIGHT)
    {
        #if defined(_FACE_PROXY_ELLIPSOID)
        float w = GetFaceProxyWeight(surface);
        #else
        float w = 0.0;
        #endif
        return float4(w, w, w, 1.0);
    }

    if (_DebugViewMode == DEBUG_VIEW_MODE_REGION_ID)
    {
        #if !defined(_REGION_ID_TEXTURE) && !defined(_REGION_ID_VERTEX_COLOR)
        return float4(0.0, 0.0, 0.0, 1.0);
        #else
        return float4(GetRegionDebugColor(surface.regionIndex), 1.0);
        #endif
    }

    float4 vertexColor = input.vertexColor;
    if (_DebugViewMode == DEBUG_VIEW_MODE_VERTEX_COLOR_R) return float4(vertexColor.rrr, 1.0);
    if (_DebugViewMode == DEBUG_VIEW_MODE_VERTEX_COLOR_G) return float4(vertexColor.ggg, 1.0);
    if (_DebugViewMode == DEBUG_VIEW_MODE_VERTEX_COLOR_B) return float4(vertexColor.bbb, 1.0);
    if (_DebugViewMode == DEBUG_VIEW_MODE_VERTEX_COLOR_A) return float4(vertexColor.aaa, 1.0);

    return float4(vertexColor.rgb, 1.0);
}

#endif
