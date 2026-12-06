namespace ArcToon.Rendering.Universal
{
    // Debug visualization modes exposed in Unity Rendering Debugger (ArcToon panel).
    // Numeric values match DEBUG_VIEW_MODE_* constants in DebugViewPass.hlsl.
    public enum DebugViewMode
    {
        None = 0,
        GeometryNormalWS = 1,
        ShadingNormalWS = 2,
        FaceProxyWeight = 3,
        RegionID = 4,
        VertexColorRGB = 5,
        VertexColorR = 6,
        VertexColorG = 7,
        VertexColorB = 8,
        VertexColorA = 9,
        AdditionalLightCount = 10,
        AdditionalLightDiffuse = 11,
    }
}
