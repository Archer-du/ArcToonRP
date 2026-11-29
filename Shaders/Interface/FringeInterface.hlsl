#ifndef ARCTOON_FRINGE_INTERFACE_INCLUDED
#define ARCTOON_FRINGE_INTERFACE_INCLUDED

// Interface tier: fringe (hair-over-eye) transparency + shadow-bias getters.
// Reads the per-material CBUFFER; include after the shader's CBUFFER.
// Requires: SurfaceSampling.hlsl (INPUT_PROP).

float GetFringeTransparentScale()
{
    return INPUT_PROP(_FringeTransparentScale);
}

float2 GetFringeShadowBiasScale()
{
    return INPUT_PROP(_FringeShadowBiasScale).xy * 0.02;
}

#endif
