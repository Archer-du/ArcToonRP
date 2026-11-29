Shader "Hidden/ArcToon/Blitter"
{
    SubShader
    {
        Cull Off
        ZTest Always
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.arctoon.rendering.universal/ShaderLibrary/Common.hlsl"
        #include "Packages/com.arctoon.rendering.universal/Shaders/Blit/CompositePass.hlsl"
        ENDHLSL

        Pass
        {
            Name "Composite Weighted Average"
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex DefaultPassVertex
            #pragma fragment WeightedAverageCompositePassFragment
            ENDHLSL
        }

        Pass
        {
            Name "Composite Depth Peeling"

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex DefaultPassVertex
            #pragma fragment DepthPeelingCompositePassFragment
            ENDHLSL
        }
    }
}
